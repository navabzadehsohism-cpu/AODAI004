using AODAI004.Data;
using AODAI004.Models;
using AODAI004.Services;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace AODAI004.Views;

public partial class LoginPage : ContentPage
{
    private readonly AppDbContext _dbContext;
    private readonly LogService _logService;

    public LoginPage()
    {
        InitializeComponent();
        
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var connectionString = "Data Source=PC-AOD;Initial Catalog=AODAI004_DB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True";
        optionsBuilder.UseSqlServer(connectionString);
        _dbContext = new AppDbContext(optionsBuilder.Options);
        _logService = new LogService(_dbContext);
        
        CheckConnection();
    }

    private async void CheckConnection()
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync();
            if (canConnect)
            {
                ConnectionStatusLabel.Text = "✓ اتصال به دیتابیس برقرار است";
                ConnectionStatusLabel.TextColor = Colors.Green;
            }
            else
            {
                ConnectionStatusLabel.Text = "✗ اتصال به دیتابیس برقرار نیست";
                ConnectionStatusLabel.TextColor = Colors.Red;
            }
        }
        catch (Exception ex)
        {
            ConnectionStatusLabel.Text = $"✗ خطا: {ex.Message}";
            ConnectionStatusLabel.TextColor = Colors.Red;
        }
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        var username = UsernameEntry.Text?.Trim();
        var password = PasswordEntry.Text;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            ShowError("لطفاً نام کاربری و رمز عبور را وارد کنید");
            return;
        }

        ((Button)sender).IsEnabled = false;
        ErrorMessageLabel.IsVisible = false;

        try
        {
            var passwordHash = HashPassword(password);
            
            var user = await _dbContext.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Username == username && u.PasswordHash == passwordHash && u.IsActive);

            if (user != null)
            {
                user.LastLoginDate = DateTime.Now;
                await _dbContext.SaveChangesAsync();

                await _logService.LogLoginAsync(user.UserID, username, true);

                // همه کاربران به صفحه آبی می‌روند
                await Navigation.PushAsync(new UserPanelPage(user));
                
                Navigation.RemovePage(Navigation.NavigationStack[0]);
            }
            else
            {
                await _logService.LogLoginAsync(null, username, false);
                ShowError("نام کاربری یا رمز عبور اشتباه است");
            }
        }
        catch (Exception ex)
        {
            await _logService.LogAsync(null, "LoginFailed", $"خطا در ورود: {ex.Message}");
            ShowError($"خطا در ارتباط با دیتابیس: {ex.Message}");
        }
        finally
        {
            ((Button)sender).IsEnabled = true;
        }
    }

    private void ShowError(string message)
    {
        ErrorMessageLabel.Text = message;
        ErrorMessageLabel.IsVisible = true;
    }

    private string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLower();
    }
}