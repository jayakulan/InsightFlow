export const SAMPLE_DATASET_LABEL = "Sample Retail Sales Dataset (Demo)";

export const SAMPLE_KPIS = {
  totalRevenue: 1_284_950,
  revenueChange: 14.2,
  totalProfit: 412_380,
  profitChange: 11.8,
  totalOrders: 8_492,
  ordersChange: 9.4,
  averageOrderValue: 151.31,
  aovChange: 4.4,
  profitMargin: 32.1,
  marginChange: 1.3,
  revenueGrowth: 14.2,
};

export const SAMPLE_MONTHLY_TREND = [
  { month: "Jan", revenue: 84200, profit: 25900 },
  { month: "Feb", revenue: 88900, profit: 27400 },
  { month: "Mar", revenue: 95400, profit: 30100 },
  { month: "Apr", revenue: 92100, profit: 28900 },
  { month: "May", revenue: 101500, profit: 32600 },
  { month: "Jun", revenue: 108400, profit: 35200 },
  { month: "Jul", revenue: 104800, profit: 33400 },
  { month: "Aug", revenue: 112600, profit: 36800 },
  { month: "Sep", revenue: 118900, profit: 38900 },
  { month: "Oct", revenue: 121400, profit: 39400 },
  { month: "Nov", revenue: 126850, profit: 41180 },
  { month: "Dec", revenue: 129900, profit: 42600 },
];

export const SAMPLE_CATEGORY_SALES = [
  { name: "Electronics", value: 468200 },
  { name: "Home & Office", value: 312400 },
  { name: "Apparel", value: 245100 },
  { name: "Accessories", value: 159250 },
  { name: "Software", value: 100000 },
];

export const SAMPLE_REGION_SALES = [
  { region: "North America", revenue: 512400, profit: 168200 },
  { region: "Europe", revenue: 364800, profit: 119400 },
  { region: "Asia Pacific", revenue: 278300, profit: 88900 },
  { region: "Latin America", revenue: 129450, profit: 35880 },
];

export const SAMPLE_TOP_PRODUCTS = [
  { name: "ProBook Ultra 15", category: "Electronics", revenue: 184200, margin: 34.5 },
  { name: "ErgoChair Studio", category: "Home & Office", revenue: 142800, margin: 38.2 },
  { name: "NoiseCancel ANC-7", category: "Electronics", revenue: 118500, margin: 31.0 },
  { name: "SmartDesk Standing", category: "Home & Office", revenue: 96400, margin: 29.4 },
];

export const SAMPLE_AI_INSIGHTS = [
  {
    id: "ins-1",
    title: "Q4 Electronics Surge",
    summary:
      "Electronics revenue rose 18.4% in Nov–Dec driven by ProBook Ultra 15 in North America.",
    severity: "positive" as const,
  },
  {
    id: "ins-2",
    title: "April Margin Compression",
    summary:
      "Freight and discounting reduced April profit margin by 1.8 pts compared to March.",
    severity: "warning" as const,
  },
];
