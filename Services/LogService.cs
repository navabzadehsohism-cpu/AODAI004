using AODAI004.Data;
using AODAI004.Models;

namespace AODAI004.Services;

public class LogService
{
    private readonly AppDbContext _dbContext;

    public LogService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task LogAsync(int? userId, string actionType, string action)
    {
        try
        {
            var log = new SystemLog
            {
                UserID = userId,
                ActionType = actionType,
                Action = action,
                LogDate = DateTime.Now,
                IPAddress = GetIPAddress(),
                UserAgent = GetUserAgent()
            };

            await _dbContext.SystemLogs.AddAsync(log);
            await _dbContext.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Log error: {ex.Message}");
        }
    }

    public async Task LogLoginAsync(int? userId, string username, bool success)
    {
        if (success)
        {
            await LogAsync(userId, "Login", $"ورود موفق کاربر: {username}");
        }
        else
        {
            await LogAsync(null, "LoginFailed", $"تلاش ناموفق برای ورود با نام کاربری: {username}");
        }
    }

    public async Task LogLogoutAsync(int userId, string username)
    {
        await LogAsync(userId, "Logout", $"خروج کاربر: {username}");
    }

    public async Task LogCreateUserAsync(int? adminId, string newUserName, string role, string nationalCode)
    {
        await LogAsync(adminId, "CreateUser", $"ایجاد کاربر جدید: {newUserName} با نقش {role} و کد ملی {nationalCode}");
    }

    public async Task LogEditUserAsync(int? adminId, string userName, string changes)
    {
        await LogAsync(adminId, "EditUser", $"ویرایش کاربر: {userName} - تغییرات: {changes}");
    }

    public async Task LogDeleteUserAsync(int? adminId, string userName, string nationalCode)
    {
        await LogAsync(adminId, "DeleteUser", $"حذف کاربر: {userName} با کد ملی {nationalCode}");
    }

    public async Task LogChangePasswordAsync(int? userId, string userName)
    {
        await LogAsync(userId, "ChangePassword", $"تغییر رمز عبور کاربر: {userName}");
    }

    private string GetIPAddress()
    {
        try
        {
            return "127.0.0.1";
        }
        catch
        {
            return "Unknown";
        }
    }

    private string GetUserAgent()
    {
        try
        {
            return Environment.OSVersion.ToString();
        }
        catch
        {
            return "Unknown";
        }
    }
}