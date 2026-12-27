using System.IO;
using Dapper;
using Microsoft.Data.Sqlite;

namespace MerchantBillingApp.Data;

public class BillingDbContext
{
    private readonly string _connectionString;

    public BillingDbContext()
    {
        var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "billing.db");
        _connectionString = $"Data Source={dbPath}";
    }

    public SqliteConnection CreateConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        connection.Execute("PRAGMA foreign_keys = ON;");
        return connection;
    }

    public void InitializeDatabase()
    {
        using var conn = CreateConnection();
        conn.Execute("""
            -- 1. MERCHANTS
            -- Surrogate & Primary Key: MerchantId
            -- Candidate Keys: {MerchantId}, {Gstin}
            -- Alternate & Unique Key: Gstin
            CREATE TABLE IF NOT EXISTS Merchants (
                MerchantId INTEGER PRIMARY KEY AUTOINCREMENT,
                BusinessName TEXT NOT NULL,
                Gstin TEXT UNIQUE,
                Address TEXT,
                Phone TEXT
            );

            -- 2. CUSTOMERS
            -- Surrogate & Primary Key: CustomerId
            -- Candidate Keys: {CustomerId}, {Phone}, {Email}
            -- Alternate & Unique Keys: Phone, Email
            -- Example Super Keys: {CustomerId, FullName}, {Phone, BillingAddress}
            CREATE TABLE IF NOT EXISTS Customers (
                CustomerId INTEGER PRIMARY KEY AUTOINCREMENT,
                FullName TEXT NOT NULL,
                Phone TEXT UNIQUE,
                Email TEXT UNIQUE,
                CustomerGstin TEXT,
                BillingAddress TEXT
            );

            -- 3. PRODUCTS
            -- Surrogate & Primary Key: ProductId
            -- Candidate Keys: {ProductId}, {Sku}
            -- Alternate & Unique Key: Sku
            -- Example Super Keys: {ProductId, Sku}, {Sku, Name, UnitPrice}
            CREATE TABLE IF NOT EXISTS Products (
                ProductId INTEGER PRIMARY KEY AUTOINCREMENT,
                Sku TEXT NOT NULL UNIQUE,
                Name TEXT NOT NULL,
                HsnCode TEXT,
                UnitPrice NUMERIC NOT NULL,
                TaxRatePercent NUMERIC NOT NULL DEFAULT 0,
                StockQuantity INTEGER NOT NULL DEFAULT 0
            );

            -- 4. INVOICES
            -- Surrogate & Primary Key: InvoiceId
            -- Candidate Keys: {InvoiceId}, {InvoiceNumber}
            -- Alternate & Unique Key: InvoiceNumber
            -- Foreign Keys: MerchantId, CustomerId
            CREATE TABLE IF NOT EXISTS Invoices (
                InvoiceId INTEGER PRIMARY KEY AUTOINCREMENT,
                InvoiceNumber TEXT NOT NULL UNIQUE,
                MerchantId INTEGER NOT NULL,
                CustomerId INTEGER,
                InvoiceDate TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                SubTotal NUMERIC NOT NULL,
                TaxTotal NUMERIC NOT NULL,
                DiscountAmount NUMERIC NOT NULL DEFAULT 0,
                GrandTotal NUMERIC NOT NULL,
                Status TEXT NOT NULL DEFAULT 'UNPAID',
                FOREIGN KEY (MerchantId) REFERENCES Merchants(MerchantId) ON DELETE RESTRICT,
                FOREIGN KEY (CustomerId) REFERENCES Customers(CustomerId) ON DELETE SET NULL
            );

            -- 5. INVOICE ITEMS
            -- Composite Primary Key: (InvoiceId, ProductId)
            -- Foreign Keys: InvoiceId, ProductId
            -- Example Super Key: {InvoiceId, ProductId, Quantity}
            CREATE TABLE IF NOT EXISTS InvoiceItems (
                InvoiceId INTEGER NOT NULL,
                ProductId INTEGER NOT NULL,
                Quantity INTEGER NOT NULL,
                UnitPriceSnapshot NUMERIC NOT NULL,
                TaxRateSnapshot NUMERIC NOT NULL,
                LineTotal NUMERIC NOT NULL,
                PRIMARY KEY (InvoiceId, ProductId),
                FOREIGN KEY (InvoiceId) REFERENCES Invoices(InvoiceId) ON DELETE CASCADE,
                FOREIGN KEY (ProductId) REFERENCES Products(ProductId) ON DELETE RESTRICT
            );

            -- 6. PAYMENTS
            -- Surrogate & Primary Key: PaymentId
            -- Alternate & Unique Key: TransactionRef
            -- Foreign Key: InvoiceId
            CREATE TABLE IF NOT EXISTS Payments (
                PaymentId INTEGER PRIMARY KEY AUTOINCREMENT,
                InvoiceId INTEGER NOT NULL,
                PaymentMethod TEXT NOT NULL,
                TransactionRef TEXT UNIQUE,
                AmountPaid NUMERIC NOT NULL,
                PaidAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                FOREIGN KEY (InvoiceId) REFERENCES Invoices(InvoiceId) ON DELETE CASCADE
            );
        """);
    }
}
