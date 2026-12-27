namespace MerchantBillingApp.Models;

public class InvoiceItem
{
    //public int InvoiceItemId { get; set; }
    public int InvoiceId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty; // Useful for UI display
    public int Quantity { get; set; }
    public decimal UnitPriceSnapshot { get; set; }
    public decimal TaxRateSnapshot { get; set; }
    public decimal LineTotal { get; set; }
}
