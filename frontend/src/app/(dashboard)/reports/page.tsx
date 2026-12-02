import { FileText } from "lucide-react";
import { ModulePlaceholder } from "@/components/shared/module-placeholder";

export default function ReportsPage() {
  return (
    <ModulePlaceholder
      title="AI Business Reports"
      phase="Planned for Phase 5"
      icon={FileText}
      description="Generate executive summaries, KPI breakdowns, anomaly findings, and recommendations with PDF and Excel exports."
      highlights={[
        "Grounded executive summaries from real analytics results",
        "PDF and Excel export pipelines",
        "Workspace-scoped report history",
      ]}
    />
  );
}
