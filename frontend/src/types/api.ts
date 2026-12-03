export type WorkspaceRole = 1 | 2 | 3 | 4;

export interface UserProfile {
  id: string;
  fullName: string;
  email: string;
  avatarUrl: string | null;
  preferredTheme: string;
  createdAtUtc: string;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: UserProfile;
}

export interface Workspace {
  id: string;
  name: string;
  slug: string;
  description: string | null;
  role: WorkspaceRole;
  createdAtUtc: string;
}

export interface ApiHealth {
  status: string;
  service: string;
  version: string;
  database: string;
  timestampUtc: string;
}

export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}

// Dataset Management Types
export type DatasetStatus = 1 | 2 | 3 | 4; // Uploaded, Validated, Imported, Failed
export type ColumnDataType = 1 | 2 | 3 | 4 | 5 | 6; // Date, Numeric, Categorical, Identifier, Boolean, Text
export type ColumnSemanticRole = 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11;
export type ImportJobStatus = 1 | 2 | 3; // Pending, Completed, Failed

export interface DatasetSummary {
  id: string;
  workspaceId: string;
  name: string;
  originalFileName: string;
  fileExtension: string;
  fileSizeBytes: number;
  status: DatasetStatus;
  rowCount: number;
  columnCount: number;
  duplicateRowCount: number;
  missingValueCount: number;
  qualityScore: number;
  importedAtUtc: string | null;
  createdAtUtc: string;
}

export interface DatasetColumn {
  id: string;
  columnIndex: number;
  name: string;
  normalizedName: string;
  detectedType: ColumnDataType;
  semanticRole: ColumnSemanticRole;
  nullCount: number;
  distinctCount: number;
  sampleValues: string[];
  isExcluded: boolean;
}

export interface DatasetImportJob {
  id: string;
  status: ImportJobStatus;
  rowsProcessed: number;
  rowsImported: number;
  duplicatesSkipped: number;
  errorMessage: string | null;
  startedAtUtc: string;
  completedAtUtc: string | null;
}

export interface DatasetDetail extends DatasetSummary {
  columns: DatasetColumn[];
  importJobs: DatasetImportJob[];
}

export interface DatasetPreviewRow {
  rowIndex: number;
  isDuplicate: boolean;
  hasMissingValues: boolean;
  values: Record<string, string | null>;
}

export interface DatasetPreview {
  datasetId: string;
  page: number;
  pageSize: number;
  totalRows: number;
  totalPages: number;
  columns: DatasetColumn[];
  rows: DatasetPreviewRow[];
}

export interface ColumnQuality {
  name: string;
  detectedType: ColumnDataType;
  semanticRole: ColumnSemanticRole;
  nullCount: number;
  missingPercentage: number;
  distinctCount: number;
}

export interface DatasetQualityReport {
  datasetId: string;
  datasetName: string;
  totalRows: number;
  totalColumns: number;
  totalCells: number;
  missingValueCount: number;
  duplicateRowCount: number;
  completenessPercentage: number;
  uniquenessPercentage: number;
  qualityScore: number;
  columns: ColumnQuality[];
  recommendations: string[];
}

export interface UpdateColumnMappingItem {
  columnId: string;
  detectedType: ColumnDataType;
  semanticRole: ColumnSemanticRole;
  isExcluded: boolean;
}

// Business Analytics Types
export interface KpiMetrics {
  totalRevenue: number;
  totalProfit: number;
  totalCost: number;
  totalOrders: number;
  totalQuantity: number;
  averageOrderValue: number;
  profitMarginPercent: number;
  revenueGrowthPercent: number | null;
  profitGrowthPercent: number | null;
  ordersGrowthPercent: number | null;
}

export interface MonthlyTrendPoint {
  monthKey: string;
  label: string;
  revenue: number;
  profit: number;
  cost: number;
  orders: number;
  profitMarginPercent: number;
}

export interface CategoryPerformance {
  category: string;
  revenue: number;
  profit: number;
  orders: number;
  revenueSharePercent: number;
}

export interface RegionPerformance {
  region: string;
  revenue: number;
  profit: number;
  orders: number;
  profitMarginPercent: number;
}

export interface ProductPerformance {
  product: string;
  category: string;
  revenue: number;
  profit: number;
  quantity: number;
  orders: number;
  profitMarginPercent: number;
}

export interface DatasetCapabilities {
  hasDateColumn: boolean;
  hasRevenueColumn: boolean;
  hasProfitColumn: boolean;
  hasCostColumn: boolean;
  hasCategoryColumn: boolean;
  hasRegionColumn: boolean;
  hasProductColumn: boolean;
  dateMin: string | null;
  dateMax: string | null;
}

export interface AnalyticsDatasetOption {
  id: string;
  name: string;
  rowCount: number;
  importedAtUtc: string | null;
}

export interface AnalyticsOverview {
  hasImportedDatasets: boolean;
  availableDatasets: AnalyticsDatasetOption[];
  datasetId: string | null;
  datasetName: string | null;
  filteredRowCount: number;
  totalDatasetRowCount: number;
  appliedStartDate: string | null;
  appliedEndDate: string | null;
  capabilities: DatasetCapabilities;
  kpis: KpiMetrics;
  monthlyTrends: MonthlyTrendPoint[];
  categories: CategoryPerformance[];
  regions: RegionPerformance[];
  topProducts: ProductPerformance[];
}

export interface PeriodCompareRequest {
  workspaceId: string;
  datasetId?: string;
  periodAStart: string;
  periodAEnd: string;
  periodBStart: string;
  periodBEnd: string;
}

export interface PeriodCompareResult {
  datasetId: string;
  datasetName: string;
  periodALabel: string;
  periodBLabel: string;
  periodA: KpiMetrics;
  periodB: KpiMetrics;
  revenueDeltaPercent: number | null;
  profitDeltaPercent: number | null;
  ordersDeltaPercent: number | null;
  aovDeltaPercent: number | null;
  marginDeltaPoints: number;
}

// AI Data Analyst Types
export interface ToolEvidence {
  toolName: string;
  argumentsJson: string;
  resultJson: string;
}

export interface ChartSeries {
  name: string;
  data: number[];
}

export interface PieSlice {
  name: string;
  value: number;
}

export interface AiChartConfig {
  chartType: "bar" | "line" | "area" | "pie" | "donut" | "scatter";
  title: string;
  subtitle: string | null;
  xAxisLabel: string | null;
  yAxisLabel: string | null;
  categories: string[];
  series: ChartSeries[];
  pieData: PieSlice[];
}

export interface AiStructuredPayload {
  answer: string;
  keyFindings: string[];
  followUpQuestions: string[];
  missingDataNote: string | null;
  chart: AiChartConfig | null;
  evidence: ToolEvidence[];
}

export interface ChatMessage {
  id: string;
  role: "user" | "assistant";
  content: string;
  structured: AiStructuredPayload | null;
  createdAtUtc: string;
}

export interface ChatSessionSummary {
  id: string;
  workspaceId: string;
  datasetId: string;
  datasetName: string;
  title: string;
  createdAtUtc: string;
  updatedAtUtc: string | null;
}

export interface ChatSessionDetail {
  id: string;
  workspaceId: string;
  datasetId: string;
  datasetName: string;
  title: string;
  createdAtUtc: string;
  messages: ChatMessage[];
}

export interface AiChatResponse {
  sessionId: string;
  sessionTitle: string;
  userMessage: ChatMessage;
  assistantMessage: ChatMessage;
}

// Phase 5: Anomaly Detection, Forecasting, Reports & SignalR
export type AnomalySeverity = 1 | 2 | 3; // Low, Medium, High
export type ReportJobStatus = 1 | 2 | 3 | 4; // Pending, Processing, Completed, Failed

export interface AnomalyEvent {
  id: string;
  datasetId: string;
  datasetName: string;
  metric: string;
  anomalyType: string;
  severity: AnomalySeverity;
  period: string;
  actualValue: number;
  expectedValue: number;
  deviationPercent: number;
  detector: string;
  explanation: string;
  createdAtUtc: string;
}

export interface AnalyzeAnomaliesResult {
  datasetId: string;
  datasetName: string;
  engineUsed: string;
  pointsAnalyzed: number;
  anomaliesDetected: number;
  anomalies: AnomalyEvent[];
}

export interface ForecastHistoricalPoint {
  period: string;
  label: string;
  actualValue: number;
}

export interface ForecastPredictedPoint {
  period: string;
  label: string;
  predictedValue: number;
  lowerBound: number;
  upperBound: number;
}

export interface ForecastEvaluation {
  trainSize: number;
  testSize: number;
  mae: number;
  rmse: number;
  mape: number | null;
}

export interface ForecastRun {
  id: string;
  datasetId: string;
  datasetName: string;
  metric: string;
  horizonMonths: number;
  modelUsed: string;
  engine: string;
  evaluation: ForecastEvaluation;
  historical: ForecastHistoricalPoint[];
  predictions: ForecastPredictedPoint[];
  disclaimer: string;
  createdAtUtc: string;
}

export interface ReportJob {
  id: string;
  workspaceId: string;
  datasetId: string;
  datasetName: string;
  title: string;
  status: ReportJobStatus;
  progressPercent: number;
  progressMessage: string | null;
  executiveSummary: string | null;
  recommendations: string[];
  hasPdf: boolean;
  hasExcel: boolean;
  errorMessage: string | null;
  createdAtUtc: string;
  completedAtUtc: string | null;
}

export interface NotificationItem {
  id: string;
  workspaceId: string;
  title: string;
  message: string;
  category: string;
  isRead: boolean;
  relatedEntityId: string | null;
  createdAtUtc: string;
}

export interface JobProgressEvent {
  jobType: string;
  jobId: string;
  workspaceId: string;
  status: string;
  progressPercent: number;
  message: string;
}
