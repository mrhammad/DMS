namespace AsapErpClone.Wpf.Models;

public enum ErpPrintPageSize
{
    A4,
    A5,
    Thermal80
}

public static class ErpDocumentPrintLayouts
{
    public const string Default = "default";

    public const string SalesInvoice = "sales-invoice";

    public const string PurchaseInvoice = "purchase-invoice";

    public const string WholesaleInvoice = "wholesale-invoice";
}
