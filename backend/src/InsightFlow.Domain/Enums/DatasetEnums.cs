namespace InsightFlow.Domain.Enums;

public enum DatasetStatus
{
    Uploaded = 1,
    Validated = 2,
    Imported = 3,
    Failed = 4
}

public enum ColumnDataType
{
    Date = 1,
    Numeric = 2,
    Categorical = 3,
    Identifier = 4,
    Boolean = 5,
    Text = 6
}

public enum ColumnSemanticRole
{
    None = 0,
    OrderId = 1,
    OrderDate = 2,
    Product = 3,
    Category = 4,
    Region = 5,
    Customer = 6,
    Quantity = 7,
    UnitPrice = 8,
    Revenue = 9,
    Cost = 10,
    Profit = 11
}

public enum ImportJobStatus
{
    Pending = 1,
    Completed = 2,
    Failed = 3
}
