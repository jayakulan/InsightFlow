import math
from datetime import datetime
from typing import List, Optional, Tuple
from app.schemas.ml_schemas import (
    ForecastEvaluationMetrics,
    ForecastPointItem,
    ForecastRequest,
    ForecastResponse,
)

try:
    import numpy as np
    from sklearn.ensemble import RandomForestRegressor
    from sklearn.linear_model import LinearRegression

    HAS_SKLEARN = True
except ImportError:
    HAS_SKLEARN = False


def _next_months(last_period: str, horizon: int) -> List[Tuple[str, str]]:
    try:
        dt = datetime.strptime(last_period, "%Y-%m")
    except ValueError:
        dt = datetime.utcnow().replace(day=1)

    year, month = dt.year, dt.month
    result = []
    for _ in range(horizon):
        month += 1
        if month > 12:
            month = 1
            year += 1
        next_dt = datetime(year, month, 1)
        result.append((next_dt.strftime("%Y-%m"), next_dt.strftime("%b %Y")))
    return result


def _compute_metrics(actuals: List[float], preds: List[float]) -> Tuple[float, float, Optional[float]]:
    if not actuals:
        return 0.0, 0.0, None
    errors = [abs(a - p) for a, p in zip(actuals, preds)]
    sq_errors = [(a - p) ** 2 for a, p in zip(actuals, preds)]
    mae = sum(errors) / len(actuals)
    rmse = math.sqrt(sum(sq_errors) / len(actuals))
    non_zero = [(abs(a - p) / abs(a)) * 100.0 for a, p in zip(actuals, preds) if a != 0]
    mape = round(sum(non_zero) / len(non_zero), 2) if non_zero else None
    return round(mae, 2), round(rmse, 2), mape


def _fit_linear_ols(x: List[float], y: List[float]) -> Tuple[float, float]:
    n = len(x)
    if n < 2:
        return 0.0, (y[0] if y else 0.0)
    mx = sum(x) / n
    my = sum(y) / n
    denom = sum((xi - mx) ** 2 for xi in x)
    if denom == 0:
        return 0.0, my
    slope = sum((xi - mx) * (yi - my) for xi, yi in zip(x, y)) / denom
    intercept = my - slope * mx
    return slope, intercept


def generate_forecast(request: ForecastRequest) -> ForecastResponse:
    points = request.points
    n = len(points)
    if n < 3:
        raise ValueError("At least 3 chronological monthly data points are required for forecasting.")

    values = [p.value for p in points]
    split_idx = max(2, int(n * 0.75))
    if split_idx >= n:
        split_idx = n - 1

    train_y = values[:split_idx]
    test_y = values[split_idx:]
    train_x = list(range(split_idx))
    test_x = list(range(split_idx, n))

    def build_features(indices: List[int]) -> "np.ndarray":
        return np.array(
            [
                [
                    idx,
                    math.sin(2 * math.pi * (idx % 12) / 12.0),
                    math.cos(2 * math.pi * (idx % 12) / 12.0),
                ]
                for idx in indices
            ],
            dtype=float,
        )

    chosen_model_name = "Linear Regression"
    engine_name = "statistical-ols"

    if HAS_SKLEARN and n >= 5:
        x_train_feat = build_features(train_x)
        x_test_feat = build_features(test_x)
        x_all_feat = build_features(list(range(n)))
        future_indices = list(range(n, n + request.horizon_months))
        x_future_feat = build_features(future_indices)

        candidates = []
        if request.model_type in ("auto", "linear_regression"):
            lr = LinearRegression()
            lr.fit(x_train_feat, train_y)
            lr_test_preds = [max(0.0, float(v)) for v in lr.predict(x_test_feat)]
            lr_mae, lr_rmse, lr_mape = _compute_metrics(test_y, lr_test_preds)
            candidates.append(("Linear Regression", LinearRegression(), lr_mae, lr_rmse, lr_mape))

        if request.model_type in ("auto", "random_forest"):
            rf = RandomForestRegressor(n_estimators=100, max_depth=4, random_state=42)
            rf.fit(x_train_feat, train_y)
            rf_test_preds = [max(0.0, float(v)) for v in rf.predict(x_test_feat)]
            rf_mae, rf_rmse, rf_mape = _compute_metrics(test_y, rf_test_preds)
            candidates.append(
                (
                    "Random Forest Regressor",
                    RandomForestRegressor(n_estimators=100, max_depth=4, random_state=42),
                    rf_mae,
                    rf_rmse,
                    rf_mape,
                )
            )

        best = min(candidates, key=lambda c: c[3])  # Lowest RMSE on chronological test split
        chosen_model_name, final_model, mae, rmse, mape = best
        final_model.fit(x_all_feat, values)
        raw_preds = [max(0.0, float(v)) for v in final_model.predict(x_future_feat)]
        in_sample = [float(v) for v in final_model.predict(x_all_feat)]
        residuals = [abs(a - p) for a, p in zip(values, in_sample)]
        residual_std = math.sqrt(sum(r ** 2 for r in residuals) / len(residuals)) if residuals else rmse
        engine_name = "scikit-learn"
    else:
        slope, intercept = _fit_linear_ols([float(i) for i in train_x], train_y)
        test_preds = [max(0.0, slope * i + intercept) for i in test_x]
        mae, rmse, mape = _compute_metrics(test_y, test_preds)

        full_slope, full_intercept = _fit_linear_ols([float(i) for i in range(n)], values)
        raw_preds = [
            max(0.0, full_slope * (n + step) + full_intercept)
            for step in range(request.horizon_months)
        ]
        residual_std = rmse if rmse > 0 else (sum(values) / n) * 0.1

    future_months = _next_months(points[-1].period, request.horizon_months)
    predictions: List[ForecastPointItem] = []

    for step, ((period_key, label), pred_val) in enumerate(zip(future_months, raw_preds)):
        # 95% interval widens modestly with forecast horizon
        margin = 1.96 * max(residual_std, mae, 1.0) * math.sqrt(1.0 + step * 0.15)
        predictions.append(
            ForecastPointItem(
                period=period_key,
                label=label,
                predicted_value=round(pred_val, 2),
                lower_bound=round(max(0.0, pred_val - margin), 2),
                upper_bound=round(pred_val + margin, 2),
            )
        )

    return ForecastResponse(
        model_used=chosen_model_name,
        engine=engine_name,
        evaluation=ForecastEvaluationMetrics(
            train_size=split_idx,
            test_size=len(test_y),
            mae=mae,
            rmse=rmse,
            mape=mape,
        ),
        predictions=predictions,
        disclaimer=(
            "Forecasts are statistical estimates derived from historical trends using a "
            "chronological train/test split and do not guarantee future performance."
        ),
    )
