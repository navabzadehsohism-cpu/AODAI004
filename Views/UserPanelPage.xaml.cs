using AODAI004.Data;
using AODAI004.Models;
using AODAI004.Services;
using AODAI004.Views.Customers;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace AODAI004.Views;

public partial class UserPanelPage : ContentPage
{
    private readonly User _currentUser;
    private readonly AppDbContext _dbContext;
    private readonly LogService _logService;
    private ObservableCollection<MenuViewModel> _allMenus;
    private ObservableCollection<MenuViewModel> _filteredMenus;
    private List<string> _userRoles;

    public UserPanelPage(User currentUser)
    {
        InitializeComponent();
        _currentUser = currentUser;
        
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var connectionString = "Data Source=PC-AOD;Initial Catalog=AODAI004_DB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True";
        optionsBuilder.UseSqlServer(connectionString);
        _dbContext = new AppDbContext(optionsBuilder.Options);
        _logService = new LogService(_dbContext);
        
        _userRoles = _dbContext.UserRoles
            .Include(ur => ur.Role)
            .Where(ur => ur.UserID == _currentUser.UserID)
            .Select(ur => ur.Role!.RoleName)
            .ToList();
        
        string roleText = _userRoles.Count > 0 ? string.Join(", ", _userRoles) : "کاربر";
        WelcomeLabel.Text = $"خوش آمدید {_currentUser.FullName} ({roleText})";
        
        LoadMenus();
    }

    private bool HasRole(string roleName)
    {
        return _userRoles.Contains(roleName);
    }

    private bool IsSuperAdmin()
    {
        return _currentUser.IsSuperAdmin || _currentUser.Username == "admin";
    }

    private bool CanManageUsers()
    {
        return IsSuperAdmin() || HasRole("ادمین_ارشد") || HasRole("ادمین_سطح2");
    }

    private bool CanViewLogs()
    {
        return IsSuperAdmin() || HasRole("ادمین_ارشد");
    }

    private bool CanViewAdminMenus()
    {
        return IsSuperAdmin() || HasRole("ادمین_ارشد") || HasRole("ادمین_سطح2");
    }

    private void LoadMenus()
    {
        var allMenusList = new List<MenuViewModel>();

        if (CanViewAdminMenus())
        {
            if (CanManageUsers())
            {
                allMenusList.Add(new MenuViewModel 
                { 
                    Id = 1, Title = "مدیریت کاربران", Subtitle = "افزودن، ویرایش، حذف کاربر", Icon = "👥", 
                    BackgroundColor = "#FFFFFF", TitleColor = "#333333", SubtitleColor = "#666666",
                    TapCommand = new Command(async () => await OnUsersManagementClicked())
                });
            }

            if (CanViewLogs())
            {
                allMenusList.Add(new MenuViewModel 
                { 
                    Id = 3, Title = "مشاهده لاگ‌ها", Subtitle = "گزارشات سیستم", Icon = "📋",
                    BackgroundColor = "#FFFFFF", TitleColor = "#333333", SubtitleColor = "#666666",
                    TapCommand = new Command(async () => await OnLogsClicked())
                });
            }
        }

        // منوهای اصلی
        allMenusList.Add(new MenuViewModel 
        { 
            Id = 10, Title = "مشتریان", Subtitle = "مدیریت مشتریان", Icon = "👥",
            BackgroundColor = "#FFFFFF", TitleColor = "#333333", SubtitleColor = "#666666",
            TapCommand = new Command(async () => await OnCustomersTempClicked())
        });

        allMenusList.Add(new MenuViewModel 
        { 
            Id = 11, Title = "اطلاعات محصول لجستیک", Subtitle = "محصولات لجستیکی", Icon = "🚚",
            BackgroundColor = "#FFFFFF", TitleColor = "#333333", SubtitleColor = "#666666",
            TapCommand = new Command(async () => await OnLogisticsProductsClicked())
        });

        allMenusList.Add(new MenuViewModel 
        { 
            Id = 12, Title = "اطلاعات محصول بازرگانی", Subtitle = "محصولات بازرگانی", Icon = "📊",
            BackgroundColor = "#FFFFFF", TitleColor = "#333333", SubtitleColor = "#666666",
            TapCommand = new Command(async () => await OnCommercialProductsClicked())
        });

        allMenusList.Add(new MenuViewModel 
        { 
            Id = 13, Title = "لجستیک", Subtitle = "مدیریت لجستیک", Icon = "📦",
            BackgroundColor = "#FFFFFF", TitleColor = "#333333", SubtitleColor = "#666666",
            TapCommand = new Command(async () => await OnLogisticsClicked())
        });

        allMenusList.Add(new MenuViewModel 
        { 
            Id = 14, Title = "ثبت سفارش", Subtitle = "ثبت سفارش جدید", Icon = "📝",
            BackgroundColor = "#FFFFFF", TitleColor = "#333333", SubtitleColor = "#666666",
            TapCommand = new Command(async () => await OnCreateOrderClicked())
        });

        allMenusList.Add(new MenuViewModel 
        { 
            Id = 15, Title = "کارشناس ترخیص", Subtitle = "امور گمرکی", Icon = "🛃",
            BackgroundColor = "#FFFFFF", TitleColor = "#333333", SubtitleColor = "#666666",
            TapCommand = new Command(async () => await OnClearanceExpertClicked())
        });

        allMenusList.Add(new MenuViewModel 
        { 
            Id = 16, Title = "فاکتورها", Subtitle = "لیست فاکتورها", Icon = "🧾",
            BackgroundColor = "#FFFFFF", TitleColor = "#333333", SubtitleColor = "#666666",
            TapCommand = new Command(async () => await OnInvoicesClicked())
        });

        allMenusList.Add(new MenuViewModel 
        { 
            Id = 17, Title = "گزارشات", Subtitle = "گزارشات مالی", Icon = "📈",
            BackgroundColor = "#FFFFFF", TitleColor = "#333333", SubtitleColor = "#666666",
            TapCommand = new Command(async () => await OnReportsClicked())
        });

        allMenusList.Add(new MenuViewModel 
        { 
            Id = 18, Title = "انبار", Subtitle = "مدیریت انبار", Icon = "🏪",
            BackgroundColor = "#FFFFFF", TitleColor = "#333333", SubtitleColor = "#666666",
            TapCommand = new Command(async () => await OnWarehouseClicked())
        });

        allMenusList.Add(new MenuViewModel 
        { 
            Id = 19, Title = "خدمات پس از فروش", Subtitle = "پشتیبانی", Icon = "🔧",
            BackgroundColor = "#FFFFFF", TitleColor = "#333333", SubtitleColor = "#666666",
            TapCommand = new Command(async () => await OnAfterSalesClicked())
        });

        allMenusList.Add(new MenuViewModel 
        { 
            Id = 20, Title = "تنظیمات", Subtitle = "تنظیمات کاربری", Icon = "⚙️",
            BackgroundColor = "#FFFFFF", TitleColor = "#333333", SubtitleColor = "#666666",
            TapCommand = new Command(async () => await OnSettingsClicked())
        });

        allMenusList.Add(new MenuViewModel 
        { 
            Id = 21, Title = "راهنما", Subtitle = "راهنمای استفاده", Icon = "❓",
            BackgroundColor = "#FFFFFF", TitleColor = "#333333", SubtitleColor = "#666666",
            TapCommand = new Command(async () => await OnHelpClicked())
        });

        _allMenus = new ObservableCollection<MenuViewModel>(allMenusList);
        _filteredMenus = new ObservableCollection<MenuViewModel>(_allMenus);
        MenusCollectionView.ItemsSource = _filteredMenus;
    }

    private void OnMenuSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        var searchText = e.NewTextValue?.Trim().ToLower() ?? "";
        
        if (string.IsNullOrEmpty(searchText))
        {
            _filteredMenus = new ObservableCollection<MenuViewModel>(_allMenus);
        }
        else
        {
            var results = _allMenus.Where(m => 
                m.Title.ToLower().Contains(searchText) ||
                m.Subtitle.ToLower().Contains(searchText)
            ).ToList();
            _filteredMenus = new ObservableCollection<MenuViewModel>(results);
        }
        
        MenusCollectionView.ItemsSource = _filteredMenus;
    }

    private async Task OnUsersManagementClicked()
    {
        bool isSuperAdmin = IsSuperAdmin() || HasRole("ادمین_ارشد");
        await Navigation.PushAsync(new UsersManagementPage(_currentUser, isSuperAdmin));
    }

    private async Task OnLogsClicked()
    {
        await Navigation.PushAsync(new LogsPage());
    }

    private async Task OnCustomersTempClicked()
    {
        await Navigation.PushAsync(new CustomersPage(_currentUser));
    }

    private async Task OnLogisticsProductsClicked()
    {
        await DisplayAlert("در حال ساخت", "بخش اطلاعات محصول لجستیک در حال توسعه است", "باشه");
        await _logService.LogAsync(_currentUser.UserID, "LogisticsProducts", "مشاهده بخش محصولات لجستیک");
    }

    private async Task OnCommercialProductsClicked()
    {
        await DisplayAlert("در حال ساخت", "بخش اطلاعات محصول بازرگانی در حال توسعه است", "باشه");
        await _logService.LogAsync(_currentUser.UserID, "CommercialProducts", "مشاهده بخش محصولات بازرگانی");
    }

    private async Task OnLogisticsClicked()
    {
        await DisplayAlert("در حال ساخت", "بخش مدیریت لجستیک در حال توسعه است", "باشه");
        await _logService.LogAsync(_currentUser.UserID, "Logistics", "مشاهده بخش لجستیک");
    }

    private async Task OnCreateOrderClicked()
    {
        await DisplayAlert("در حال ساخت", "بخش ثبت سفارش در حال توسعه است", "باشه");
        await _logService.LogAsync(_currentUser.UserID, "CreateOrder", "مشاهده بخش ثبت سفارش");
    }

    private async Task OnClearanceExpertClicked()
    {
        await DisplayAlert("در حال ساخت", "بخش کارشناس ترخیص در حال توسعه است", "باشه");
        await _logService.LogAsync(_currentUser.UserID, "ClearanceExpert", "مشاهده بخش کارشناس ترخیص");
    }

    private async Task OnInvoicesClicked()
    {
        await DisplayAlert("در حال ساخت", "بخش فاکتورها در حال توسعه است", "باشه");
        await _logService.LogAsync(_currentUser.UserID, "Invoices", "مشاهده بخش فاکتورها");
    }

    private async Task OnReportsClicked()
    {
        await DisplayAlert("در حال ساخت", "بخش گزارشات در حال توسعه است", "باشه");
        await _logService.LogAsync(_currentUser.UserID, "Reports", "مشاهده بخش گزارشات");
    }

    private async Task OnWarehouseClicked()
    {
        await DisplayAlert("در حال ساخت", "بخش مدیریت انبار در حال توسعه است", "باشه");
        await _logService.LogAsync(_currentUser.UserID, "Warehouse", "مشاهده بخش انبار");
    }

    private async Task OnAfterSalesClicked()
    {
        await DisplayAlert("در حال ساخت", "بخش خدمات پس از فروش در حال توسعه است", "باشه");
        await _logService.LogAsync(_currentUser.UserID, "AfterSales", "مشاهده بخش خدمات پس از فروش");
    }

    private async Task OnSettingsClicked()
    {
        await DisplayAlert("در حال ساخت", "بخش تنظیمات در حال توسعه است", "باشه");
        await _logService.LogAsync(_currentUser.UserID, "Settings", "مشاهده بخش تنظیمات");
    }

    private async Task OnHelpClicked()
    {
        await DisplayAlert("راهنما", 
            "📱 راهنمای پنل کاربری\n\n" +
            "🔍 از نوار جستجو برای پیدا کردن سریع منوها استفاده کنید\n\n" +
            "👥 مشتریان - مدیریت اطلاعات مشتریان\n\n" +
            "🚚 لجستیک - مدیریت حمل و نقل\n\n" +
            "📝 ثبت سفارش - ثبت سفارش جدید\n\n" +
            "🛃 کارشناس ترخیص - امور گمرکی\n\n" +
            "🏪 انبار - مدیریت موجودی انبار\n\n" +
            "🔧 خدمات پس از فروش - پشتیبانی مشتریان", 
            "متوجه شدم");
        await _logService.LogAsync(_currentUser.UserID, "Help", "مشاهده راهنما");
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
}

public class MenuViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string BackgroundColor { get; set; } = "#FFFFFF";
    public string TitleColor { get; set; } = "#333333";
    public string SubtitleColor { get; set; } = "#666666";
    public ICommand? TapCommand { get; set; }
}