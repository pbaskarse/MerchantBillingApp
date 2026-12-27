namespace MerchantBillingApp.Models;

public class Customer
{
    public int CustomerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }

     public string? Email { get; set; }
    public string? CustomerGstin { get; set; }
    public string? BillingAddress { get; set; }
}
