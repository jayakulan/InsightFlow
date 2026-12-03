import math
from typing import List
from app.schemas.ml_schemas import (
    AnomalyDetectionRequest,
    AnomalyDetectionResponse,
    DetectedAnomalyItem,
)

try:
    import numpy as np
    from sklearn.ensemble import IsolationForest
    from sklearn.neighbors import LocalOutlierFactor

    HAS_SKLEARN = True
except ImportError:
    HAS_SKLEARN = False


def detect_anomalies(request: AnomalyDetectionRequest) -> AnomalyDetectionResponse:
    points = request.points
    if len(points) < 4:
        return AnomalyDetectionResponse(
            engine="insufficient_data",
            points_analyzed=len(points),
            anomalies=[],
        )

    values = [p.value for p in points]
    mean_val = sum(values) / len(values)
    variance = sum((v - mean_val) ** 2 for v in values) / len(values)
    std_val = math.sqrt(variance) if variance > 0 else 1e-6

    sorted_vals = sorted(values)
    n = len(sorted_vals)
    q1 = sorted_vals[n // 4]
    q3 = sorted_vals[(3 * n) // 4]
    iqr = max(q3 - q1, 1e-6)
    median_val = sorted_vals[n // 2]

    anomalies: List[DetectedAnomalyItem] = []

    if HAS_SKLEARN and len(points) >= 6:
        arr = np.array(
            [
                [
                    p.value,
                    p.secondary_value if p.secondary_value is not None else 0.0,
                    (p.value - mean_val) / std_val,
                ]
                for p in points
            ],
            dtype=float,
        )

        iso_preds = None
        iso_scores = None
        lof_preds = None

        if request.method in ("isolation_forest", "ensemble"):
            iso = IsolationForest(
                contamination=request.contamination, random_state=42
            )
            iso_preds = iso.fit_predict(arr)
            iso_scores = -iso.score_samples(arr)

        if request.method in ("lof", "ensemble"):
            n_neighbors = max(2, min(5, len(points) - 1))
            lof = LocalOutlierFactor(
                n_neighbors=n_neighbors, contamination=request.contamination
            )
            lof_preds = lof.fit_predict(arr)

        for idx, pt in enumerate(points):
            is_iso = iso_preds is not None and iso_preds[idx] == -1
            is_lof = lof_preds is not None and lof_preds[idx] == -1
            z_score = (pt.value - mean_val) / std_val

            if is_iso or is_lof or abs(z_score) >= 2.2:
                detector_parts = []
                if is_iso:
                    detector_parts.append("IsolationForest")
                if is_lof:
                    detector_parts.append("LOF")
                if abs(z_score) >= 2.2:
                    detector_parts.append("Z-Score")

                baseline = median_val if median_val != 0 else mean_val
                deviation_pct = (
                    ((pt.value - baseline) / abs(baseline)) * 100.0
                    if baseline != 0
                    else 0.0
                )
                direction = "Spike" if pt.value >= baseline else "Drop"
                severity = (
                    "High"
                    if (is_iso and is_lof) or abs(z_score) >= 2.8
                    else "Medium"
                    if abs(deviation_pct) >= 25.0 or abs(z_score) >= 2.0
                    else "Low"
                )
                score_val = (
                    float(iso_scores[idx]) if iso_scores is not None else abs(z_score)
                )

                anomalies.append(
                    DetectedAnomalyItem(
                        period=pt.period,
                        metric=request.metric_name,
                        anomaly_type=f"Unusual {request.metric_name} {direction}",
                        severity=severity,
                        actual_value=round(pt.value, 2),
                        expected_value=round(baseline, 2),
                        deviation_percent=round(deviation_pct, 1),
                        score=round(score_val, 3),
                        detector=" + ".join(detector_parts),
                        explanation=(
                            f"{request.metric_name} in {pt.period} was {pt.value:,.2f}, "
                            f"deviating {deviation_pct:+.1f}% from the baseline ({baseline:,.2f}) "
                            f"flagged by {' & '.join(detector_parts)}."
                        ),
                    )
                )

        return AnomalyDetectionResponse(
            engine=f"scikit-learn ({request.method})",
            points_analyzed=len(points),
            anomalies=anomalies,
        )

    # Pure-Python statistical fallback (Z-score + IQR) when sklearn isn't installed
    lower_fence = q1 - 1.5 * iqr
    upper_fence = q3 + 1.5 * iqr
    for pt in points:
        z_score = (pt.value - mean_val) / std_val
        is_iqr = pt.value < lower_fence or pt.value > upper_fence
        if abs(z_score) >= 2.0 or is_iqr:
            baseline = median_val if median_val != 0 else mean_val
            deviation_pct = (
                ((pt.value - baseline) / abs(baseline)) * 100.0
                if baseline != 0
                else 0.0
            )
            direction = "Spike" if pt.value >= baseline else "Drop"
            severity = "High" if abs(z_score) >= 2.8 else "Medium" if abs(z_score) >= 2.0 else "Low"
            anomalies.append(
                DetectedAnomalyItem(
                    period=pt.period,
                    metric=request.metric_name,
                    anomaly_type=f"Unusual {request.metric_name} {direction}",
                    severity=severity,
                    actual_value=round(pt.value, 2),
                    expected_value=round(baseline, 2),
                    deviation_percent=round(deviation_pct, 1),
                    score=round(abs(z_score), 3),
                    detector="Z-Score + IQR",
                    explanation=(
                        f"{request.metric_name} in {pt.period} was {pt.value:,.2f}, "
                        f"deviating {deviation_pct:+.1f}% from median baseline ({baseline:,.2f})."
                    ),
                )
            )

    return AnomalyDetectionResponse(
        engine="statistical-fallback",
        points_analyzed=len(points),
        anomalies=anomalies,
    )
