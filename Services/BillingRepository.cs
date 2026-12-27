using Dapper;
using MerchantBillingApp.Data;
using MerchantBillingApp.Models;

namespace MerchantBillingApp.Services;

public class BillingRepository
{
    private readonly BillingDbContext _dbContext;

    public BillingRepository(BillingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void SeedInitialData()
    {
        using var conn = _dbContext.CreateConnection();
        var count = conn.ExecuteScalar<int>("SELECT COUNT(*) FROM Merchants;");
        if (count > 0) return;

        conn.Execute("""
            INSERT INTO Merchants (BusinessName, Gstin, Address, Phone)
            VALUES ('Chennai Retail Mart', '33AABCC1234D1Z5', 'Guindy, Chennai', '9876543210');

            INSERT INTO Customers (FullName, Phone, Email, CustomerGstin, BillingAddress)
            VALUES 
                ('Walk-in Customer', NULL, NULL, NULL, 'Local'),
                ('Arun Kumar', '9123456780', 'arun@example.com', '33XYZAB5678C1Z2', 'Adyar, Chennai');

            INSERT INTO Products (Sku, Name, HsnCode, UnitPrice, TaxRatePercent, StockQuantity)
            VALUES 
                ('SKU-101', 'Wireless Mouse', '8471', 650.00, 18, 50),
                ('SKU-102', 'Mechanical Keyboard', '8471', 2400.00, 18, 25),
                ('SKU-103', 'USB-C Hub', '8544', 1100.00, 12, 40);
        """);
    }

    public List<Product> GetProducts()
    {
        using var conn = _dbContext.CreateConnection();
        return conn.Query<Product>("SELECT * FROM Products ORDER BY Name;").ToList();
    }

    public void AddProduct(Product product)
    {
        using var conn = _dbContext.CreateConnection();
        const string sql = """
            INSERT INTO Products (Sku, Name, HsnCode, UnitPrice, TaxRatePercent, StockQuantity)
            VALUES (@Sku, @Name, @HsnCode, @UnitPrice, @TaxRatePercent, @StockQuantity);
        """;
        conn.Execute(sql, product);
    }

    public List<Customer> GetCustomers()
    {
        using var conn = _dbContext.CreateConnection();
        return conn.Query<Customer>("SELECT * FROM Customers ORDER BY CustomerId;").ToList();
    }

    public void AddCustomer(Customer customer)
    {
        using var conn = _dbContext.CreateConnection();
        const string sql = """
            INSERT INTO Customers (FullName, Phone, Email, CustomerGstin, BillingAddress)
            VALUES (@FullName, @Phone, @Email, @CustomerGstin, @BillingAddress);
        """;
        conn.Execute(sql, new
        {
            customer.FullName,
            Phone = string.IsNullOrWhiteSpace(customer.Phone) ? null : customer.Phone.Trim(),
            Email = string.IsNullOrWhiteSpace(customer.Email) ? null : customer.Email.Trim(),
            CustomerGstin = string.IsNullOrWhiteSpace(customer.CustomerGstin) ? null : customer.CustomerGstin.Trim(),
            customer.BillingAddress
        });
    }

    public List<InvoiceSummary> GetInvoiceHistory()
    {
        using var conn = _dbContext.CreateConnection();
        const string sql = """
            SELECT 
                i.InvoiceId,
                i.InvoiceNumber,
                i.InvoiceDate,
                COALESCE(c.FullName, 'Walk-in Customer') AS CustomerName,
                i.SubTotal,
                i.TaxTotal,
                i.GrandTotal,
                p.PaymentMethod,
                p.TransactionRef
            FROM Invoices i
            LEFT JOIN Customers c ON i.CustomerId = c.CustomerId
            LEFT JOIN Payments p ON i.InvoiceId = p.InvoiceId
            ORDER BY i.InvoiceId DESC;
        """;
        return conn.Query<InvoiceSummary>(sql).ToList();
    }

    public List<InvoiceItem> GetInvoiceItems(int invoiceId)
    {
        using var conn = _dbContext.CreateConnection();
        const string sql = """
            SELECT ii.*, pr.Name AS ProductName
            FROM InvoiceItems ii
            JOIN Products pr ON ii.ProductId = pr.ProductId
            WHERE ii.InvoiceId = @InvoiceId;
        """;
        return conn.Query<InvoiceItem>(sql, new { InvoiceId = invoiceId }).ToList();
    }

    public int SaveInvoiceWithPayment(Invoice invoice, string paymentMethod, string? transactionRef)
    {
        using var conn = _dbContext.CreateConnection();
        using var tx = conn.BeginTransaction();

        try
        {
            const string insertInvoiceSql = """
                INSERT INTO Invoices (InvoiceNumber, MerchantId, CustomerId, InvoiceDate, SubTotal, TaxTotal, DiscountAmount, GrandTotal, Status)
                VALUES (@InvoiceNumber, @MerchantId, @CustomerId, @InvoiceDate, @SubTotal, @TaxTotal, @DiscountAmount, @GrandTotal, @Status);
                SELECT last_insert_rowid();
            """;

            int invoiceId = conn.ExecuteScalar<int>(insertInvoiceSql, new
            {
                invoice.InvoiceNumber,
                invoice.MerchantId,
                invoice.CustomerId,
                InvoiceDate = invoice.InvoiceDate.ToString("yyyy-MM-dd HH:mm:ss"),
                invoice.SubTotal,
                invoice.TaxTotal,
                invoice.DiscountAmount,
                invoice.GrandTotal,
                Status = "PAID"
            }, tx);

            const string insertItemSql = """
                INSERT INTO InvoiceItems (InvoiceId, ProductId, Quantity, UnitPriceSnapshot, TaxRateSnapshot, LineTotal)
                VALUES (@InvoiceId, @ProductId, @Quantity, @UnitPriceSnapshot, @TaxRateSnapshot, @LineTotal);
            """;

            const string updateStockSql = """
                UPDATE Products
                SET StockQuantity = StockQuantity - @Quantity
                WHERE ProductId = @ProductId AND StockQuantity >= @Quantity;
            """;

            foreach (var item in invoice.Items)
            {
                item.InvoiceId = invoiceId;
                conn.Execute(insertItemSql, item, tx);

                int rowsAffected = conn.Execute(updateStockSql, new { item.Quantity, item.ProductId }, tx);
                if (rowsAffected == 0)
                    throw new InvalidOperationException($"Insufficient stock for {item.ProductName}.");
            }

            const string insertPaymentSql = """
                INSERT INTO Payments (InvoiceId, PaymentMethod, TransactionRef, AmountPaid)
                VALUES (@InvoiceId, @PaymentMethod, @TransactionRef, @AmountPaid);
            """;

            conn.Execute(insertPaymentSql, new
            {
                InvoiceId = invoiceId,
                PaymentMethod = paymentMethod,
                TransactionRef = string.IsNullOrWhiteSpace(transactionRef) ? null : transactionRef.Trim(),
                AmountPaid = invoice.GrandTotal
            }, tx);

            tx.Commit();
            return invoiceId;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }
}
