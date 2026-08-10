namespace AsapErpClone.Wpf.Models;

public sealed class StockAdjustmentLine
{
    public string DocumentNo { get; set; } = string.Empty;

    public int LineNo { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string Warehouse { get; set; } = string.Empty;

    public decimal ConversionFactor { get; set; } = 1;

    public decimal PackQuantity { get; set; }

    public decimal LooseQuantity { get; set; }

    public decimal CurrentQuantity { get; set; }

    public decimal AdjustedQuantity { get; set; }

    public decimal Difference { get; set; }

    public string Notes { get; set; } = string.Empty;
}

public sealed class StockTransferLine
{
    public string DocumentNo { get; set; } = string.Empty;

    public int LineNo { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public decimal AvailableQuantity { get; set; }

    public decimal TransferQuantity { get; set; }

    public string Notes { get; set; } = string.Empty;
}
