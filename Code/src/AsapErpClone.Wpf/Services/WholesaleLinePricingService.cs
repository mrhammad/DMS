using AsapErpClone.Wpf.Models;

namespace AsapErpClone.Wpf.Services;

public static class WholesaleLinePricingService
{
    public static bool UsesWholesaleQuantities(DocumentLine line) =>
        line.PackQuantity > 0 || line.LooseQuantity > 0;

    public static decimal GetBaseQuantity(DocumentLine line)
    {
        if (UsesWholesaleQuantities(line))
        {
            var factor = line.ConversionFactor > 0 ? line.ConversionFactor : 1m;
            return (line.PackQuantity * factor) + line.LooseQuantity;
        }

        return DocumentLineQuantityHelper.GetLegacyBaseQuantity(line);
    }

    public static decimal GetLineGrossAmount(DocumentLine line)
    {
        if (UsesWholesaleQuantities(line) || line.RateMax > 0)
        {
            var rateMax = line.RateMax > 0 ? line.RateMax : line.UnitPrice;
            var factor = line.ConversionFactor > 0 ? line.ConversionFactor : 1m;
            var packAmount = line.PackQuantity * rateMax;
            var looseRate = factor > 0 ? rateMax / factor : rateMax;
            return packAmount + (line.LooseQuantity * looseRate);
        }

        return line.Quantity * line.UnitPrice;
    }

    public static decimal GetLineDiscountAmount(DocumentLine line)
    {
        var gross = GetLineGrossAmount(line);
        var percentDiscount = gross * (line.ItemDiscountPercent / 100m);
        return percentDiscount + line.ItemDiscount;
    }

    public static decimal GetLineNetAmount(DocumentLine line)
    {
        var net = GetLineGrossAmount(line) - GetLineDiscountAmount(line);
        return net < 0 ? 0 : net;
    }

    public static decimal ResolveRetailRate(decimal retailPrice, decimal maxPrice, decimal salePrice)
    {
        if (retailPrice > 0)
        {
            return retailPrice;
        }

        if (maxPrice > 0)
        {
            return maxPrice;
        }

        return salePrice;
    }

    public static decimal ResolveMinRate(decimal minPrice, decimal costPrice) =>
        minPrice > 0 ? minPrice : costPrice;

    public static decimal ResolveMaxRate(decimal maxPrice, decimal salePrice) =>
        maxPrice > 0 ? maxPrice : salePrice;

    public static void ApplyProductPricing(
        DocumentLine line,
        decimal minPrice,
        decimal maxPrice,
        decimal retailPrice,
        decimal salePrice,
        decimal costPrice,
        bool canEditPrices)
    {
        line.RateMin = ResolveMinRate(minPrice, costPrice);
        line.RateMax = canEditPrices
            ? ResolveMaxRate(maxPrice, salePrice)
            : ResolveRetailRate(retailPrice, maxPrice, salePrice);

        if (!canEditPrices)
        {
            line.UnitPrice = line.RateMax;
        }
    }

    public static string? ValidateRateForUser(DocumentLine line, bool canEditPrices)
    {
        if (canEditPrices || line.RateMax <= 0)
        {
            return null;
        }

        if (line.RateMin > 0 && line.RateMax < line.RateMin)
        {
            return $"Rate cannot be below minimum ({line.RateMin:0.00}).";
        }

        return null;
    }

    public static string? ValidateDiscount(DocumentLine line, decimal maxDiscountPercent)
    {
        if (maxDiscountPercent <= 0 || line.ItemDiscountPercent <= maxDiscountPercent)
        {
            return null;
        }

        return $"Discount % cannot exceed product maximum ({maxDiscountPercent:0.##}%).";
    }

    public static void SyncLegacyFields(DocumentLine line)
    {
        if (!UsesWholesaleQuantities(line) && line.RateMax <= 0)
        {
            return;
        }

        var factor = line.ConversionFactor > 0 ? line.ConversionFactor : 1m;
        var baseQty = GetBaseQuantity(line);
        var gross = GetLineGrossAmount(line);

        line.Quantity = UsesWholesaleQuantities(line)
            ? line.PackQuantity + (factor > 0 ? line.LooseQuantity / factor : 0m)
            : line.Quantity;

        if (line.RateMax > 0)
        {
            line.UnitPrice = line.RateMax;
        }
        else if (baseQty > 0)
        {
            line.UnitPrice = gross / baseQty;
        }
    }

    public static void SyncWholesaleQuantitiesFromLegacy(DocumentLine line)
    {
        if (UsesWholesaleQuantities(line))
        {
            return;
        }

        if (line.Quantity <= 0)
        {
            return;
        }

        var factor = line.ConversionFactor > 0 ? line.ConversionFactor : 1m;
        if (factor <= 1m)
        {
            line.LooseQuantity = line.Quantity;
            line.PackQuantity = 0;
        }
        else
        {
            line.PackQuantity = line.Quantity;
            line.LooseQuantity = 0;
        }

        if (line.RateMax <= 0 && line.UnitPrice > 0)
        {
            line.RateMax = line.UnitPrice;
        }
    }
}
