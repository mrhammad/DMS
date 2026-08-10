using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using AsapErpClone.Wpf.Services;

namespace AsapErpClone.Wpf.Views;

public partial class ProductPriceSettingWindow : Window
{
    private readonly JsonRecordStore _recordStore;
    private readonly ModuleSchemaCatalog _schemaCatalog;
    private readonly ObservableCollection<ProductPriceRow> _allRows = [];
    private readonly ObservableCollection<ProductPriceRow> _filteredRows = [];
    private readonly Dictionary<string, DataRow> _rowsBySku = new(StringComparer.OrdinalIgnoreCase);
    private readonly bool _canEditPrices;

    public ProductPriceSettingWindow(JsonRecordStore recordStore, ModuleSchemaCatalog schemaCatalog)
    {
        InitializeComponent();
        _recordStore = recordStore;
        _schemaCatalog = schemaCatalog;
        _canEditPrices = AppSession.CanEditPrices;
        PriceGrid.ItemsSource = _filteredRows;
        LoadProducts();
        BindCategoryFilter();
        ApplyFilter();

        if (!_canEditPrices)
        {
            PriceGrid.IsReadOnly = true;
            SaveButton.IsEnabled = false;
            Title = "Product / Item Prices (View Only)";
        }
    }

    private void LoadProducts()
    {
        _allRows.Clear();
        _rowsBySku.Clear();

        var schema = _schemaCatalog.GetSchemaOrDefault("products-list", "Products");
        var table = _recordStore.Load(schema);
        foreach (DataRow row in table.Rows)
        {
            var status = ReadText(row, "status", "Active");
            if (!status.Equals("Active", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var productType = ReadText(row, "productType", "Single");
            if (ProductVariantService.IsVariantProductType(productType))
            {
                continue;
            }

            var sku = ReadText(row, "sku");
            if (string.IsNullOrWhiteSpace(sku))
            {
                continue;
            }

            _rowsBySku[sku] = row;
            _allRows.Add(new ProductPriceRow
            {
                Sku = sku,
                Name = ReadText(row, "name"),
                NameUrdu = ReadText(row, "nameUrdu"),
                Category = ReadText(row, "category"),
                MinPrice = ParseDecimal(ReadText(row, "minPrice")),
                MaxPrice = ParseDecimal(ReadText(row, "maxPrice")),
                RetailPrice = ParseDecimal(ReadText(row, "retailPrice")),
                CostPrice = ParseDecimal(ReadText(row, "costPrice")),
                MaxDiscountPercent = ParseDecimal(ReadText(row, "maxDiscountPercent")),
                PackLabel = FirstNonEmpty(ReadText(row, "packSize"), ReadText(row, "unit"))
            });
        }
    }

    private void BindCategoryFilter()
    {
        var categories = _allRows
            .Select(row => row.Category)
            .Where(category => !string.IsNullOrWhiteSpace(category))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(category => category, StringComparer.OrdinalIgnoreCase)
            .ToList();

        categories.Insert(0, "All Categories");
        CategoryFilterComboBox.ItemsSource = categories;
        CategoryFilterComboBox.SelectedIndex = 0;
    }

    private void ApplyFilter()
    {
        var search = SearchTextBox.Text.Trim();
        var category = CategoryFilterComboBox.SelectedItem?.ToString() ?? "All Categories";

        _filteredRows.Clear();
        foreach (var row in _allRows
                     .Where(item => category.Equals("All Categories", StringComparison.OrdinalIgnoreCase) ||
                                    item.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
                     .Where(item => string.IsNullOrWhiteSpace(search) ||
                                    item.Sku.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                    item.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                    item.NameUrdu.Contains(search, StringComparison.OrdinalIgnoreCase))
                     .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase))
        {
            _filteredRows.Add(row);
        }

        RowCountTextBlock.Text = $"{_filteredRows.Count} product(s)";
    }

    private void SearchTextBox_OnTextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void CategoryFilterComboBox_OnSelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilter();

    private void PriceGrid_OnCellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        if (!_canEditPrices || e.EditAction == DataGridEditAction.Cancel || e.Row.Item is not ProductPriceRow row)
        {
            return;
        }

        if (e.EditingElement is TextBox editor)
        {
            var header = e.Column.Header?.ToString() ?? string.Empty;
            if (header.Contains("min", StringComparison.OrdinalIgnoreCase))
            {
                row.MinPrice = ParseDecimal(editor.Text);
            }
            else if (header.Contains("max", StringComparison.OrdinalIgnoreCase))
            {
                row.MaxPrice = ParseDecimal(editor.Text);
            }
            else if (header.Contains("Retail", StringComparison.OrdinalIgnoreCase))
            {
                row.RetailPrice = ParseDecimal(editor.Text);
            }
            else if (header.Contains("Disc", StringComparison.OrdinalIgnoreCase))
            {
                row.MaxDiscountPercent = ParseDecimal(editor.Text);
            }
        }
    }

    private void SaveButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (!_canEditPrices)
        {
            return;
        }

        var schema = _schemaCatalog.GetSchemaOrDefault("products-list", "Products");
        var table = _recordStore.Load(schema);
        var changed = false;

        foreach (var row in _allRows)
        {
            if (!_rowsBySku.TryGetValue(row.Sku, out var dataRow))
            {
                continue;
            }

            SetColumn(dataRow, "nameUrdu", row.NameUrdu);
            SetColumn(dataRow, "minPrice", row.MinPrice.ToString("0.00", CultureInfo.InvariantCulture));
            SetColumn(dataRow, "maxPrice", row.MaxPrice.ToString("0.00", CultureInfo.InvariantCulture));
            SetColumn(dataRow, "retailPrice", row.RetailPrice.ToString("0.00", CultureInfo.InvariantCulture));
            SetColumn(dataRow, "maxDiscountPercent", row.MaxDiscountPercent.ToString("0.##", CultureInfo.InvariantCulture));
            SetColumn(dataRow, "packSize", row.PackLabel);
            if (row.RetailPrice > 0)
            {
                SetColumn(dataRow, "salePrice", row.RetailPrice.ToString("0.00", CultureInfo.InvariantCulture));
            }
            else if (row.MaxPrice > 0)
            {
                SetColumn(dataRow, "salePrice", row.MaxPrice.ToString("0.00", CultureInfo.InvariantCulture));
            }

            changed = true;
        }

        if (!changed)
        {
            MessageBox.Show(this, "No products to save.", "Prices", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _recordStore.Save(schema, table);
        DataChangeBus.Publish($"module:{schema.Id}");
        MessageBox.Show(this, "Product prices updated successfully.", "Prices", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void CloseButton_OnClick(object sender, RoutedEventArgs e) => Close();

    private static void SetColumn(DataRow row, string column, string value)
    {
        if (row.Table.Columns.Contains(column))
        {
            row[column] = value;
        }
    }

    private static string ReadText(DataRow row, string column, string fallback = "")
    {
        if (!row.Table.Columns.Contains(column))
        {
            return fallback;
        }

        var value = row[column]?.ToString()?.Trim();
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }

    private static string FirstNonEmpty(params string[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return string.Empty;
    }

    private static decimal ParseDecimal(string text) =>
        decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var value) ? value : 0m;

    private sealed class ProductPriceRow : INotifyPropertyChanged
    {
        private string _nameUrdu = string.Empty;
        private decimal _minPrice;
        private decimal _maxPrice;
        private decimal _retailPrice;
        private decimal _maxDiscountPercent;
        private string _packLabel = string.Empty;

        public string Sku { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        public string Category { get; init; } = string.Empty;

        public decimal CostPrice { get; init; }

        public string NameUrdu
        {
            get => _nameUrdu;
            set => SetField(ref _nameUrdu, value);
        }

        public decimal MinPrice
        {
            get => _minPrice;
            set => SetField(ref _minPrice, value);
        }

        public decimal MaxPrice
        {
            get => _maxPrice;
            set => SetField(ref _maxPrice, value);
        }

        public decimal RetailPrice
        {
            get => _retailPrice;
            set => SetField(ref _retailPrice, value);
        }

        public decimal MaxDiscountPercent
        {
            get => _maxDiscountPercent;
            set => SetField(ref _maxDiscountPercent, value);
        }

        public string PackLabel
        {
            get => _packLabel;
            set => SetField(ref _packLabel, value);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return;
            }

            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
