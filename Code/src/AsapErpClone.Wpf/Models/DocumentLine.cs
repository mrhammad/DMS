using System.Text.Json.Serialization;

namespace AsapErpClone.Wpf.Models;

public sealed class DocumentLine
{
    public string DocumentNo { get; set; } = string.Empty;

    public int LineNo { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal UnitCost { get; set; }

    public decimal ConversionFactor { get; set; } = 1;

    [JsonIgnore]
    public decimal BaseQuantity => Quantity * (ConversionFactor > 0 ? ConversionFactor : 1m);

    public decimal ItemDiscount { get; set; }

    public decimal AdtRate { get; set; }

    public string? HsCode { get; set; }

    public string? UnitName { get; set; }

    public string? BatchNumber { get; set; }

    public string? ExpiryDate { get; set; }

    public decimal GstRate { get; set; }

    public string? Warehouse { get; set; }

    /// <summary>Urdu product name for bilingual bill printing.</summary>
    public string? ProductNameUrdu { get; set; }

    /// <summary>Pack label shown on wholesale invoices (THELA, CARTON, etc.).</summary>
    public string? PackLabel { get; set; }

    /// <summary>Minimum allowed sale rate (owner-only visibility/edit).</summary>
    public decimal RateMin { get; set; }

    /// <summary>Maximum / trade price rate multiplied by pack qty on wholesale invoices.</summary>
    public decimal RateMax { get; set; }

    /// <summary>Quantity in full packs (Tuura, box, carton).</summary>
    public decimal PackQuantity { get; set; }

    /// <summary>Loose quantity in base units (e.g. 0.500 KG).</summary>
    public decimal LooseQuantity { get; set; }

    /// <summary>Line discount percentage applied on gross amount.</summary>
    public decimal ItemDiscountPercent { get; set; }

    [JsonIgnore]
    public decimal AvailableQuantity { get; set; }
}
