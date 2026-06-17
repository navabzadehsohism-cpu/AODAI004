using AODAI004.Data;
using AODAI004.Models;
using AODAI004.Services;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace AODAI004.Views;

public partial class UsersManagementPage : ContentPage
{
    private readonly AppDbContext _dbContext;
    private readonly LogService _logService;
    private List<Role> _roles = new();
    private List<UserViewModel> _allUsers = new();
    private int _editingUserId = 0;
    private readonly User _currentUser;
    private readonly bool _isSuperAdmin;

    public UsersManagementPage(User currentUser, bool isSuperAdmin)
    {
        InitializeComponent();
        
        _currentUser = currentUser;
        _isSuperAdmin = isSuperAdmin;
        
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var connectionString = "Data Source=PC-AOD;Initial Catalog=AODAI004_DB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True";
        optionsBuilder.UseSqlServer(connectionString);
        _dbContext = new AppDbContext(optionsBuilder.Options);
        _logService = new LogService(_dbContext);
        
        if (_isSuperAdmin)
        {
            ActionButton.Text = "🔙 بازگشت به پنل مدیریت";
        }
        else
        {
            ActionButton.Text = "🚪 خروج از پنل";
        }
        
        ManageAccessButton.IsVisible = true;
        
        _ = InitializeAsync();
        
        SearchBar.TextChanged += OnSearchTextChanged;
        
        PasswordEntry.IsPassword = true;
        ConfirmPasswordEntry.IsPassword = true;
        
        if (!_isSuperAdmin)
        {
            Title = "مدیریت کاربران (ادمین سطح 2)";
        }
    }

    private async Task InitializeAsync()
    {
        await EnsureRolesExist();
        await LoadAccessLevels();
        await LoadUsers();
    }

    private async Task EnsureRolesExist()
    {
        string[] roles = { "کارشناس", "سرپرست", "رئیس", "مدیر", "معاون", "ادمین", "ادمین_سطح2", "ادمین_ارشد" };
        foreach (var roleName in roles)
        {
            bool exists = await _dbContext.Roles.AnyAsync(r => r.RoleName == roleName);
            if (!exists)
            {
                await _dbContext.Roles.AddAsync(new Role { RoleName = roleName });
            }
        }
        await _dbContext.SaveChangesAsync();
    }

    private async Task LoadAccessLevels()
    {
        List<string> accessLevels;
        
        if (_isSuperAdmin)
        {
            accessLevels = new List<string> { "کاربر عادی", "ادمین_سطح2", "ادمین_ارشد" };
        }
        else
        {
            accessLevels = new List<string> { "کاربر عادی" };
        }
        
        AccessLevelPicker.ItemsSource = accessLevels;
        AccessLevelPicker.SelectedIndex = 0;
    }

    private async Task LoadUsers()
    {
        try
        {
            var users = await _dbContext.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .ToListAsync();
            
            _allUsers = users
                .Where(u => u.UserID != 1 && u.Username != "admin")
                .Select(u => new UserViewModel
                {
                    UserID = u.UserID,
                    Username = u.Username,
                    FullName = u.FullName,
                    NationalCode = u.NationalCode,
                    Section = string.IsNullOrEmpty(u.Section) ? "XXX" : u.Section,
                    Email = u.Email,
                    Phone = u.Phone,
                    IsActive = u.IsActive,
                    IsLevel2Admin = u.UserRoles.Any(ur => ur.Role?.RoleName == "ادمین_سطح2"),
                    IsSeniorAdmin = u.UserRoles.Any(ur => ur.Role?.RoleName == "ادمین_ارشد"),
                    RoleNames = string.Join(", ", u.UserRoles.Select(ur => ur.Role?.RoleName ?? "")),
                    AdminType = GetAdminType(u),
                    AdminTypeColor = GetAdminTypeColor(u),
                    IsAdmin = u.UserRoles.Any(ur => ur.Role?.RoleName == "ادمین_سطح2" || ur.Role?.RoleName == "ادمین_ارشد")
                }).ToList();
            
            UsersCollectionView.ItemsSource = _allUsers;
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا", $"خطا در بارگیری کاربران: {ex.Message}", "باشه");
        }
    }

    private string GetAdminType(User user)
    {
        if (user.UserRoles.Any(ur => ur.Role?.RoleName == "ادمین_ارشد"))
            return "⭐ ادمین ارشد";
        if (user.UserRoles.Any(ur => ur.Role?.RoleName == "ادمین_سطح2"))
            return "🔰 ادمین سطح 2";
        return "";
    }

    private Color GetAdminTypeColor(User user)
    {
        if (user.UserRoles.Any(ur => ur.Role?.RoleName == "ادمین_ارشد"))
            return Colors.Purple;
        if (user.UserRoles.Any(ur => ur.Role?.RoleName == "ادمین_سطح2"))
            return Colors.Blue;
        return Colors.Transparent;
    }

    private void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
    {
        var searchText = e.NewTextValue?.Trim().ToLower() ?? "";
        
        if (string.IsNullOrEmpty(searchText))
        {
            UsersCollectionView.ItemsSource = _allUsers;
        }
        else
        {
            var filtered = _allUsers.Where(u => 
                u.Username.ToLower().Contains(searchText) ||
                u.FullName.ToLower().Contains(searchText) ||
                u.NationalCode.Contains(searchText) ||
                u.RoleNames.ToLower().Contains(searchText) ||
                u.AdminType.ToLower().Contains(searchText)
            ).ToList();
            UsersCollectionView.ItemsSource = filtered;
        }
    }

    private async void OnSubmitClicked(object sender, EventArgs e)
    {
        ErrorMessageLabel.IsVisible = false;

        var username = UsernameEntry.Text?.Trim();
        var fullName = FullNameEntry.Text?.Trim();
        var nationalCode = NationalCodeEntry.Text?.Trim();
        var password = PasswordEntry.Text;
        var confirmPassword = ConfirmPasswordEntry.Text;
        var selectedAccessLevel = AccessLevelPicker.SelectedItem as string;
        var email = EmailEntry.Text?.Trim();
        var phone = PhoneEntry.Text?.Trim();

        if (string.IsNullOrEmpty(username))
        {
            ShowError("نام کاربری الزامی است");
            return;
        }

        if (password != confirmPassword)
        {
            ShowError("رمز عبور و تکرار آن یکسان نیست");
            return;
        }

        try
        {
            User user;
            if (_editingUserId == 0)
            {
                // ایجاد کاربر جدید
                user = new User
                {
                    Username = username,
                    FullName = fullName,
                    NationalCode = nationalCode,
                    Email = email,
                    Phone = phone,
                    IsActive = true,
                    UserRoles = new List<UserRole>()
                };

                if (!string.IsNullOrEmpty(password))
                    user.PasswordHash = HashPassword(password);

                await _dbContext.Users.AddAsync(user);
                await _dbContext.SaveChangesAsync(); // ذخیره تا UserID ساخته بشه
            }
            else
            {
                // ویرایش کاربر موجود
                user = await _dbContext.Users
                    .Include(u => u.UserRoles)
                    .FirstOrDefaultAsync(u => u.UserID == _editingUserId);

                if (user == null)
                {
                    ShowError("کاربر یافت نشد");
                    return;
                }

                user.Username = username;
                user.FullName = fullName;
                user.NationalCode = nationalCode;
                user.Email = email;
                user.Phone = phone;

                if (!string.IsNullOrEmpty(password))
                    user.PasswordHash = HashPassword(password);

                _dbContext.Users.Update(user);
                await _dbContext.SaveChangesAsync();
            }

            // مدیریت نقش‌ها
            if (!string.IsNullOrEmpty(selectedAccessLevel))
            {
                var role = await _dbContext.Roles.FirstOrDefaultAsync(r => r.RoleName == selectedAccessLevel);
                if (role != null)
                {
                    // پاک کردن نقش‌های قبلی
                    user.UserRoles.Clear();

                    // اضافه کردن نقش جدید
                    user.UserRoles.Add(new UserRole
                    {
                        UserID = user.UserID,
                        RoleID = role.RoleID
                    });

                    await _dbContext.SaveChangesAsync();
                }
            }

            await DisplayAlert("موفق", "اطلاعات کاربر ذخیره شد", "باشه");
            await LoadUsers(); // لیست کاربران رو دوباره بارگذاری کن
        }
        catch (Exception ex)
        {
            ShowError($"خطا در ذخیره کاربر: {ex.Message}");
        }
    }



    private async void OnEditClicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        if (button?.CommandParameter == null) return;
        
        int userId = (int)button.CommandParameter;
        
        if (userId == 1)
        {
            await DisplayAlert("خطا", "شما اجازه ویرایش مدیر سیستم را ندارید", "باشه");
            return;
        }
        
        var targetUser = await _dbContext.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.UserID == userId);
        
        if (targetUser != null)
        {
            bool isTargetLevel2Admin = targetUser.UserRoles.Any(ur => ur.Role?.RoleName == "ادمین_سطح2");
            bool isTargetSuperAdmin = targetUser.UserRoles.Any(ur => ur.Role?.RoleName == "ادمین_ارشد");
            
            if ((isTargetLevel2Admin || isTargetSuperAdmin) && !_isSuperAdmin)
            {
                await DisplayAlert("خطا", "شما نمی‌توانید سایر ادمین‌ها را ویرایش کنید", "باشه");
                return;
            }
        }
        
        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.UserID == userId);
        
        if (user == null) return;
        
        _editingUserId = userId;
        
        UsernameEntry.Text = user.Username;
        FullNameEntry.Text = user.FullName;
        NationalCodeEntry.Text = user.NationalCode;
        PhoneEntry.Text = user.Phone;
        EmailEntry.Text = user.Email;
        AccessLevelPicker.SelectedIndex = 0;
        
        FormTitleLabel.Text = "✏️ ویرایش کاربر";
        SubmitButton.Text = "ویرایش کاربر";
        CancelButton.IsVisible = true;
        PasswordEntry.Placeholder = "رمز جدید (اختیاری)";
    }

    private async void OnResetPasswordClicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        if (button?.CommandParameter == null) return;
        
        int userId = (int)button.CommandParameter;
        
        if (userId == 1)
        {
            await DisplayAlert("خطا", "شما اجازه تغییر رمز مدیر سیستم را ندارید", "باشه");
            return;
        }
        
        var user = await _dbContext.Users.FindAsync(userId);
        if (user == null) return;
        
        string? newPassword = await DisplayPromptAsync("تغییر رمز عبور", 
            $"رمز عبور جدید برای کاربر {user.FullName} را وارد کنید:", 
            keyboard: Keyboard.Text, 
            maxLength: 20);
        
        if (string.IsNullOrEmpty(newPassword)) return;
        
        if (newPassword.Length < 4)
        {
            await DisplayAlert("خطا", "رمز عبور باید حداقل 4 کاراکتر باشد", "باشه");
            return;
        }
        
        user.PasswordHash = HashPassword(newPassword);
        await _dbContext.SaveChangesAsync();
        
        await _logService.LogChangePasswordAsync(_currentUser.UserID, user.FullName);
        await DisplayAlert("موفق", $"رمز عبور کاربر {user.FullName} با موفقیت تغییر کرد", "باشه");
    }

    private async void OnDeleteClicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        if (button?.CommandParameter == null) return;
        
        int userId = (int)button.CommandParameter;
        
        if (userId == 1)
        {
            await DisplayAlert("خطا", "شما اجازه حذف مدیر سیستم را ندارید", "باشه");
            return;
        }
        
        var user = await _dbContext.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.UserID == userId);
        
        if (user == null) return;
        
        bool isLevel2Admin = user.UserRoles.Any(ur => ur.Role?.RoleName == "ادمین_سطح2");
        bool isSuperAdmin = user.UserRoles.Any(ur => ur.Role?.RoleName == "ادمین_ارشد");
        
        if ((isLevel2Admin || isSuperAdmin) && !_isSuperAdmin)
        {
            await DisplayAlert("خطا", "شما نمی‌توانید ادمین‌ها را حذف کنید", "باشه");
            return;
        }
        
        bool answer = await DisplayAlert("تأیید حذف", 
            $"آیا از حذف کاربر {user.FullName} مطمئن هستید؟", 
            "بله، حذف شود", "انصراف");
        
        if (answer)
        {
            var userRoles = _dbContext.UserRoles.Where(ur => ur.UserID == userId);
            _dbContext.UserRoles.RemoveRange(userRoles);
            
            var userAccesses = _dbContext.UserSectionAccesses.Where(ua => ua.UserID == userId);
            _dbContext.UserSectionAccesses.RemoveRange(userAccesses);
            
            _dbContext.Users.Remove(user);
            await _dbContext.SaveChangesAsync();
            
            await _logService.LogDeleteUserAsync(_currentUser.UserID, user.FullName, user.NationalCode);
            await LoadUsers();
            await DisplayAlert("موفق", "کاربر با موفقیت حذف شد", "باشه");
        }
    }

    private async void OnManageAccessClicked(object sender, EventArgs e)
{
    if (_editingUserId == 0)
    {
        await DisplayAlert("خطا", "لطفاً ابتدا یک کاربر را برای ویرایش انتخاب کنید", "باشه");
        return;
    }
    
    var user = await _dbContext.Users.FindAsync(_editingUserId);
    if (user == null)
    {
        await DisplayAlert("خطا", "کاربر مورد نظر یافت نشد", "باشه");
        return;
    }
    
    var accessPage = new AccessManagementPage(user);
    
    // وقتی از صفحه دسترسی برمیگردی، لیست کاربران رو بروز کن
    accessPage.Disappearing += async (s, args) =>
    {
        await LoadUsers();
    };
    
    await Navigation.PushAsync(accessPage);
}

    private void OnCancelClicked(object sender, EventArgs e)
    {
        ClearForm();
    }

    private async void OnActionClicked(object sender, EventArgs e)
    {
        if (_isSuperAdmin)
        {
            await Navigation.PopAsync();
        }
        else
        {
            bool answer = await DisplayAlert("خروج", "آیا مطمئن هستید می‌خواهید خارج شوید؟", "بله", "خیر");
            
            if (answer)
            {
                await _logService.LogLogoutAsync(_currentUser.UserID, _currentUser.Username);
                Application.Current!.MainPage = new NavigationPage(new LoginPage());
            }
        }
    }

    private void ShowError(string message)
    {
        ErrorMessageLabel.Text = message;
        ErrorMessageLabel.IsVisible = true;
    }

    private void ClearForm()
    {
        _editingUserId = 0;
        UsernameEntry.Text = "";
        FullNameEntry.Text = "";
        NationalCodeEntry.Text = "";
        PasswordEntry.Text = "";
        ConfirmPasswordEntry.Text = "";
        PhoneEntry.Text = "";
        EmailEntry.Text = "";
        AccessLevelPicker.SelectedIndex = 0;
        ErrorMessageLabel.IsVisible = false;
        
        FormTitleLabel.Text = "➕ ثبت کاربر جدید";
        SubmitButton.Text = "ثبت کاربر";
        CancelButton.IsVisible = false;
        PasswordEntry.Placeholder = "رمز عبور";
    }

    private string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLower();
    }
}

public class UserViewModel
{
    public int UserID { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string NationalCode { get; set; } = string.Empty;
    public string? Section { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; }
    public bool IsLevel2Admin { get; set; }
    public bool IsSeniorAdmin { get; set; }
    public string RoleNames { get; set; } = string.Empty;
    public string AdminType { get; set; } = string.Empty;
    public Color AdminTypeColor { get; set; } = Colors.Transparent;
    public bool IsAdmin { get; set; }
}