import { AlertTriangle } from "lucide-react";
import { ModulePlaceholder } from "@/components/shared/module-placeholder";

export default function AnomaliesPage() {
  return (
    <ModulePlaceholder
      title="Anomaly Detection"
      phase="Planned for Phase 5"
      icon={AlertTriangle}
      description="Detect unusual revenue drops, spikes, and regional shifts using statistical and machine learning models."
      highlights={[
        "Z-score, IQR, and rolling average baseline detection",
        "Isolation Forest & LOF integration via Python FastAPI",
        "Severity classification and baseline explanations",
      ]}
    />
  );
}
