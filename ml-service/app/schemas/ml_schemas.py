from typing import List, Literal, Optional
from pydantic import BaseModel, Field


class TimeSeriesPoint(BaseModel):
    period: str
    value: float
    secondary_value: Optional[float] = None


class AnomalyDetectionRequest(BaseModel):
    metric_name: str = Field(default="Revenue")
    method: Literal["isolation_forest", "lof", "ensemble"] = "ensemble"
    contamination: float = Field(default=0.1, ge=0.01, le=0.4)
    points: List[TimeSeriesPoint]


class DetectedAnomalyItem(BaseModel):
    period: str
    metric: str
    anomaly_type: str
    severity: Literal["Low", "Medium", "High"]
    actual_value: float
    expected_value: float
    deviation_percent: float
    score: float
    detector: str
    explanation: str


class AnomalyDetectionResponse(BaseModel):
    engine: str
    points_analyzed: int
    anomalies: List[DetectedAnomalyItem]


class ForecastRequest(BaseModel):
    metric_name: str = Field(default="Revenue")
    horizon_months: int = Field(default=3, ge=1, le=24)
    model_type: Literal["auto", "linear_regression", "random_forest"] = "auto"
    points: List[TimeSeriesPoint]


class ForecastPointItem(BaseModel):
    period: str
    label: str
    predicted_value: float
    lower_bound: float
    upper_bound: float


class ForecastEvaluationMetrics(BaseModel):
    train_size: int
    test_size: int
    mae: float
    rmse: float
    mape: Optional[float]


class ForecastResponse(BaseModel):
    model_used: str
    engine: str
    evaluation: ForecastEvaluationMetrics
    predictions: List[ForecastPointItem]
    disclaimer: str
