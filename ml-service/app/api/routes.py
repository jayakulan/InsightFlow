from fastapi import APIRouter, HTTPException
from app.schemas.ml_schemas import (
    AnomalyDetectionRequest,
    AnomalyDetectionResponse,
    ForecastRequest,
    ForecastResponse,
)
from app.services.anomaly_service import detect_anomalies
from app.services.forecast_service import generate_forecast

router = APIRouter(prefix="/api/ml", tags=["ML Service"])


@router.post("/anomalies/detect", response_model=AnomalyDetectionResponse)
def detect_anomalies_endpoint(request: AnomalyDetectionRequest) -> AnomalyDetectionResponse:
    return detect_anomalies(request)


@router.post("/forecast/predict", response_model=ForecastResponse)
def forecast_predict_endpoint(request: ForecastRequest) -> ForecastResponse:
    try:
        return generate_forecast(request)
    except ValueError as exc:
        raise HTTPException(status_code=400, detail=str(exc)) from exc
