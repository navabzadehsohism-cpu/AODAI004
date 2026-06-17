using AODAI004.Data;
using AODAI004.Models;
using AODAI004.Services;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace AODAI004.Views;

public partial class AdminPanelPage : ContentPage
{
    private readonly User _currentUser;
    private readonly bool _isSuperAdmin;
    private readonly LogService _logService;
    private readonly AppDbContext _dbContext;

    public AdminPanelPage(User currentUser, bool isSuperAdmin)
    {
        InitializeComponent();
        
        _currentUser = currentUser;
        _isSuperAdmin = isSuperAdmin;
        
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var connectionString = "Data Source=PC-AOD;Initial Catalog=AODAI004_DB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True";
        optionsBuilder.UseSqlServer(connectionString);
        _dbContext = new AppDbContext(optionsBuilder.Options);
        _logService = new LogService(_dbContext);
        
        WelcomeLabel.Text = $"خوش آمدید {_currentUser.FullName} (ادمین اصلی)";
    }

    private async void OnUsersManagementClicked(object sender, EventArgs e)
    {
        var managementPage = new UsersManagementPage(_currentUser, true);
        await Navigation.PushAsync(managementPage);
    }

    // ===== این متد رو حذف کن =====
// private async void OnCreateLevel2AdminClicked(object sender, EventArgs e)
// {
//     // ... کل کد این متد
// }

    private async void OnLogsClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new LogsPage());
    }

    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        bool answer = await DisplayAlert("خروج", "آیا مطمئن هستید می‌خواهید خارج شوید؟", "بله", "خیر");
        
        if (answer)
        {
            await _logService.LogLogoutAsync(_currentUser.UserID, _currentUser.Username);
            Application.Current!.MainPage = new NavigationPage(new LoginPage());
        }
    }
    
    private string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLower();
    }
}