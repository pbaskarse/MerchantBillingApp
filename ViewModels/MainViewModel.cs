using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MerchantBillingApp.Data;
using MerchantBillingApp.Models;
using MerchantBillingApp.Services;

namespace MerchantBillingApp.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly BillingRepository _repository;

    // Shared Collections
    public ObservableCollection<Product> Products { get; } = new();
    public ObservableCollection<Customer> Customers { get; } = new();
    public ObservableCollection<InvoiceItem> CartItems { get; } = new();
    public ObservableCollection<InvoiceSummary> InvoiceHistory { get; } = new();
    public ObservableCollection<InvoiceItem> SelectedInvoiceItems { get; } = new();
    public List<string> PaymentMethods { get; } = ["CASH", "UPI", "CARD"];

    // --- Tab 1: POS Billing Properties ---
    [ObservableProperty] private Product? _selectedProduct;
    [ObservableProperty] private Customer? _selectedCustomer;
    [ObservableProperty] private int _quantity = 1;
    [ObservableProperty] private string _selectedPaymentMethod = "UPI";
    [ObservableProperty] private string _transactionRef = string.Empty;

    partial void OnQuantityChanged(int value)
    {
        if (value < 1) Quantity = 1;
    }

    public decimal SubTotal => CartItems.Sum(i => i.UnitPriceSnapshot * i.Quantity);
    public decimal TaxTotal => CartItems.Sum(i => (i.UnitPriceSnapshot * i.Quantity) * (i.TaxRateSnapshot / 100m));
    public decimal GrandTotal => SubTotal + TaxTotal;

    // --- Tab 2: New Product Form Properties ---
    [ObservableProperty] private string _newSku = string.Empty;
    [ObservableProperty] private string _newProductName = string.Empty;
    [ObservableProperty] private string _newHsnCode = string.Empty;
    [ObservableProperty] private decimal _newUnitPrice;
    [ObservableProperty] private decimal _newTaxRate = 18;
    [ObservableProperty] private int _newStockQuantity = 10;

    // --- Tab 3: New Customer Form Properties ---
    [ObservableProperty] private string _newCustomerName = string.Empty;
    [ObservableProperty] private string _newCustomerPhone = string.Empty;
    [ObservableProperty] private string _newCustomerEmail = string.Empty;
    [ObservableProperty] private string _newCustomerGstin = string.Empty;
    [ObservableProperty] private string _newCustomerAddress = string.Empty;

    // --- Tab 4: Invoice History Selection ---
    [ObservableProperty] private InvoiceSummary? _selectedHistoryInvoice;

    partial void OnSelectedHistoryInvoiceChanged(InvoiceSummary? value)
    {
        SelectedInvoiceItems.Clear();
        if (value is null) return;

        foreach (var item in _repository.GetInvoiceItems(value.InvoiceId))
        {
            SelectedInvoiceItems.Add(item);
        }
    }

    public MainViewModel()
    {
        _repository = new BillingRepository(new BillingDbContext());
        LoadAllData();
    }

    private void LoadAllData()
    {
        Products.Clear();
        foreach (var p in _repository.GetProducts()) Products.Add(p);
        SelectedProduct = Products.FirstOrDefault();

        Customers.Clear();
        foreach (var c in _repository.GetCustomers()) Customers.Add(c);
        SelectedCustomer = Customers.FirstOrDefault();

        InvoiceHistory.Clear();
        foreach (var inv in _repository.GetInvoiceHistory()) InvoiceHistory.Add(inv);
    }

    [RelayCommand]
    private void AddToCart()
    {
        if (SelectedProduct is null) return;

        var existing = CartItems.FirstOrDefault(x => x.ProductId == SelectedProduct.ProductId);
        if (existing is not null)
        {
            existing.Quantity += Quantity;
            existing.LineTotal = Math.Round(existing.Quantity * existing.UnitPriceSnapshot * (1 + existing.TaxRateSnapshot / 100m), 2);
            var idx = CartItems.IndexOf(existing);
            CartItems[idx] = existing;
        }
        else
        {
            var lineTotal = Quantity * SelectedProduct.UnitPrice * (1 + SelectedProduct.TaxRatePercent / 100m);
            CartItems.Add(new InvoiceItem
            {
                ProductId = SelectedProduct.ProductId,
                ProductName = SelectedProduct.Name,
                Quantity = Quantity,
                UnitPriceSnapshot = SelectedProduct.UnitPrice,
                TaxRateSnapshot = SelectedProduct.TaxRatePercent,
                LineTotal = Math.Round(lineTotal, 2)
            });
        }

        Quantity = 1;
        RefreshTotals();
    }

    [RelayCommand]
    private void RemoveItem(InvoiceItem? item)
    {
        if (item is null) return;
        CartItems.Remove(item);
        RefreshTotals();
    }

    [RelayCommand]
    private void SaveBill()
    {
        if (CartItems.Count == 0)
        {
            MessageBox.Show("Add at least one product to the bill.", "Empty Cart");
            return;
        }

        try
        {
            var invoice = new Invoice
            {
                InvoiceNumber = $"INV-{DateTime.Now:yyyyMMdd-HHmmss}",
                MerchantId = 1,
                CustomerId = SelectedCustomer?.CustomerId,
                SubTotal = Math.Round(SubTotal, 2),
                TaxTotal = Math.Round(TaxTotal, 2),
                GrandTotal = Math.Round(GrandTotal, 2),
                Items = CartItems.ToList()
            };

            int id = _repository.SaveInvoiceWithPayment(invoice, SelectedPaymentMethod, TransactionRef);
            MessageBox.Show($"Bill saved! Invoice ID: {id} ({invoice.InvoiceNumber})", "Success");

            CartItems.Clear();
            TransactionRef = string.Empty;
            RefreshTotals();
            LoadAllData();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving bill: {ex.Message}", "Database Error");
        }
    }

    [RelayCommand]
    private void CreateProduct()
    {
        if (string.IsNullOrWhiteSpace(NewSku) || string.IsNullOrWhiteSpace(NewProductName))
        {
            MessageBox.Show("SKU (Unique Key) and Product Name are required.", "Validation");
            return;
        }

        try
        {
            _repository.AddProduct(new Product
            {
                Sku = NewSku.Trim(),
                Name = NewProductName.Trim(),
                HsnCode = NewHsnCode.Trim(),
                UnitPrice = NewUnitPrice,
                TaxRatePercent = NewTaxRate,
                StockQuantity = NewStockQuantity
            });

            NewSku = string.Empty;
            NewProductName = string.Empty;
            NewHsnCode = string.Empty;
            NewUnitPrice = 0;
            NewStockQuantity = 10;
            LoadAllData();
            MessageBox.Show("Product added successfully!", "Saved");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not add product (check if SKU already exists): {ex.Message}", "Unique Key Constraint");
        }
    }

    [RelayCommand]
    private void CreateCustomer()
    {
        if (string.IsNullOrWhiteSpace(NewCustomerName))
        {
            MessageBox.Show("Customer Name is required.", "Validation");
            return;
        }

        try
        {
            _repository.AddCustomer(new Customer
            {
                FullName = NewCustomerName.Trim(),
                Phone = NewCustomerPhone,
                Email = NewCustomerEmail,
                CustomerGstin = NewCustomerGstin,
                BillingAddress = NewCustomerAddress.Trim()
            });

            NewCustomerName = string.Empty;
            NewCustomerPhone = string.Empty;
            NewCustomerEmail = string.Empty;
            NewCustomerGstin = string.Empty;
            NewCustomerAddress = string.Empty;
            LoadAllData();
            MessageBox.Show("Customer added successfully!", "Saved");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not add customer (Phone and Email must be unique): {ex.Message}", "Unique Key Constraint");
        }
    }

    private void RefreshTotals()
    {
        OnPropertyChanged(nameof(SubTotal));
        OnPropertyChanged(nameof(TaxTotal));
        OnPropertyChanged(nameof(GrandTotal));
    }
}
