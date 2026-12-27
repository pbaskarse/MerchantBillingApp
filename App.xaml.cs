using System.Windows;
using MerchantBillingApp.Data;
using MerchantBillingApp.Services;

namespace MerchantBillingApp;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var dbContext = new BillingDbContext();
        dbContext.InitializeDatabase();

        var repo = new BillingRepository(dbContext);
        repo.SeedInitialData();
    }
}
