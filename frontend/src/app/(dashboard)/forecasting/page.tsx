import { TrendingUp } from "lucide-react";
import { ModulePlaceholder } from "@/components/shared/module-placeholder";

export default function ForecastingPage() {
  return (
    <ModulePlaceholder
      title="Sales Forecasting"
      phase="Planned for Phase 5"
      icon={TrendingUp}
      description="View historical trends alongside predicted sales horizons, confidence intervals, and chronological validation metrics."
      highlights={[
        "Baseline & ML forecasting models via FastAPI service",
        "Prediction intervals and model accuracy reporting",
        "Chronological train/test split validation",
      ]}
    />
  );
}
