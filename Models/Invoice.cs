namespace MerchantBillingApp.Models;

public class Invoice
{
    public int InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int MerchantId { get; set; }
    public int? CustomerId { get; set; }
    public DateTime InvoiceDate { get; set; } = DateTime.Now;
    public decimal SubTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public string Status { get; set; } = "UNPAID";
    public List<InvoiceItem> Items { get; set; } = new();
}
