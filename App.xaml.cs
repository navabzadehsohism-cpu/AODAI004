using AODAI004.Data;
using AODAI004.Views;
using Microsoft.EntityFrameworkCore;

namespace AODAI004;

public partial class App : Application
{
    private static AppDbContext? _dbContext;
    
    public App()
    {
        InitializeComponent();
    }

    protected override async void OnStart()
    {
        base.OnStart();
        
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var connectionString = "Data Source=PC-AOD;Initial Catalog=AODAI004_DB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True";
        optionsBuilder.UseSqlServer(connectionString);
        
        _dbContext = new AppDbContext(optionsBuilder.Options);
        await DatabaseSeeder.SeedAsync(_dbContext);
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new NavigationPage(new LoginPage()));
        
        window.MaximumWidth = double.PositiveInfinity;
        window.MaximumHeight = double.PositiveInfinity;
        window.MinimumWidth = 800;
        window.MinimumHeight = 600;
        
        if (DeviceInfo.Current.Platform == DevicePlatform.WinUI)
        {
            window.Width = 1200;
            window.Height = 800;
        }
        
        return window;
    }
}