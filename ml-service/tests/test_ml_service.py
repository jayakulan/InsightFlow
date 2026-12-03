from fastapi.testclient import TestClient
from app.main import app
from app.schemas.ml_schemas import TimeSeriesPoint

client = TestClient(app)


def test_health():
    res = client.get("/health")
    assert res.status_code == 200
    assert res.json()["status"] == "healthy"


def test_anomaly_detection_flags_clear_spike():
    points = [
        {"period": f"2025-{m:02d}", "value": 1000.0 + (m * 15), "secondary_value": 400.0}
        for m in range(1, 12)
    ]
    points.append({"period": "2025-12", "value": 9500.0, "secondary_value": 4000.0})

    res = client.post(
        "/api/ml/anomalies/detect",
        json={"metric_name": "Revenue", "method": "ensemble", "points": points},
    )
    assert res.status_code == 200
    body = res.json()
    assert body["points_analyzed"] == 12
    assert any(a["period"] == "2025-12" for a in body["anomalies"])


def test_forecast_chronological_split_and_bounds():
    points = [
        {"period": f"2025-{m:02d}", "value": 5000.0 + m * 400.0}
        for m in range(1, 13)
    ]
    res = client.post(
        "/api/ml/forecast/predict",
        json={
            "metric_name": "Revenue",
            "horizon_months": 3,
            "model_type": "auto",
            "points": points,
        },
    )
    assert res.status_code == 200
    body = res.json()
    assert len(body["predictions"]) == 3
    assert body["evaluation"]["train_size"] == 9
    assert body["evaluation"]["test_size"] == 3
    for pred in body["predictions"]:
        assert pred["lower_bound"] <= pred["predicted_value"] <= pred["upper_bound"]
