from fastapi import FastAPI
from app.api.routes import router as ml_router

app = FastAPI(
    title="InsightFlow ML Service",
    version="1.0.0",
    description="Machine learning anomaly detection and sales forecasting service for InsightFlow AI.",
)

app.include_router(ml_router)


@app.get("/health")
def health():
    return {"status": "healthy", "service": "insightflow-ml"}
