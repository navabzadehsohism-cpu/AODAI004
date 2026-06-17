using AODAI004.Data;
using AODAI004.Models;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Globalization;

namespace AODAI004.Views;

public partial class LogsPage : ContentPage
{
    private readonly AppDbContext _dbContext;
    private List<LogViewModel> _allLogs = new();
    private List<LogViewModel> _filteredLogs = new();
    private string _currentFilter = "All";
    private List<User> _allUsers = new();
    private User? _selectedUser = null;
    private PersianCalendar _pc = new PersianCalendar();
    
    private DateTime _selectedStartDate;
    private DateTime _selectedEndDate;

    public LogsPage()
    {
        InitializeComponent();
        
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var connectionString = "Data Source=PC-AOD;Initial Catalog=AODAI004_DB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True";
        optionsBuilder.UseSqlServer(connectionString);
        _dbContext = new AppDbContext(optionsBuilder.Options);
        
        SetDefaultDates();
        
        LogSearchBar.TextChanged += OnLogSearchChanged;
        
        _ = LoadUsers();
        _ = LoadLogs();
    }

    private void SetDefaultDates()
    {
        _selectedStartDate = DateTime.Now.AddDays(-30);
        _selectedEndDate = DateTime.Now;
        
        UpdateStartDateLabel();
        UpdateEndDateLabel();
        
        StartTimePicker.Time = new TimeSpan(0, 0, 0);
        EndTimePicker.Time = new TimeSpan(23, 59, 59);
    }

    private void UpdateStartDateLabel()
    {
        int year = _pc.GetYear(_selectedStartDate);
        int month = _pc.GetMonth(_selectedStartDate);
        int day = _pc.GetDayOfMonth(_selectedStartDate);
        StartDateLabel.Text = $"{year}/{month:00}/{day:00}";
    }

    private void UpdateEndDateLabel()
    {
        int year = _pc.GetYear(_selectedEndDate);
        int month = _pc.GetMonth(_selectedEndDate);
        int day = _pc.GetDayOfMonth(_selectedEndDate);
        EndDateLabel.Text = $"{year}/{month:00}/{day:00}";
    }

    private async Task LoadUsers()
    {
        _allUsers = await _dbContext.Users.ToListAsync();
    }

    private void OnUserSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        var searchText = e.NewTextValue?.Trim() ?? "";
        
        if (string.IsNullOrEmpty(searchText))
        {
            UserResultsFrame.IsVisible = false;
            return;
        }
        
        var results = _allUsers
            .Where(u => u.FullName.Contains(searchText) || u.Username.Contains(searchText))
            .Take(10)
            .ToList();
        
        if (results.Any())
        {
            UserResultsCollection.ItemsSource = results;
            UserResultsFrame.IsVisible = true;
        }
        else
        {
            UserResultsFrame.IsVisible = false;
        }
    }

    private void OnUserSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is User selectedUser)
        {
            _selectedUser = selectedUser;
            SelectedUserNameLabel.Text = $"{selectedUser.FullName} ({selectedUser.Username})";
            SelectedUserFrame.IsVisible = true;
            UserResultsFrame.IsVisible = false;
            UserSearchBar.Text = "";
        }
    }

    private void OnClearUserFilterClicked(object sender, EventArgs e)
    {
        _selectedUser = null;
        SelectedUserFrame.IsVisible = false;
        UserSearchBar.Text = "";
    }

    private async void OnStartDateTapped(object sender, EventArgs e)
    {
        var result = await DisplayPromptAsync("انتخاب تاریخ شمسی", 
            "تاریخ را به صورت (سال/ماه/روز) وارد کنید:\nمثال: 1403/01/15", 
            initialValue: StartDateLabel.Text,
            keyboard: Keyboard.Numeric,
            maxLength: 10);
        
        if (!string.IsNullOrEmpty(result) && result.Length == 10 && result.Contains('/'))
        {
            var parts = result.Split('/');
            if (parts.Length == 3 && int.TryParse(parts[0], out int year) && 
                int.TryParse(parts[1], out int month) && int.TryParse(parts[2], out int day))
            {
                try
                {
                    var persianDate = new DateTime(year, month, day, _pc);
                    _selectedStartDate = persianDate;
                    UpdateStartDateLabel();
                }
                catch
                {
                    await DisplayAlert("خطا", "تاریخ وارد شده معتبر نیست", "باشه");
                }
            }
            else
            {
                await DisplayAlert("خطا", "فرمت تاریخ نامعتبر است. فرمت صحیح: 1403/01/15", "باشه");
            }
        }
    }

    private async void OnEndDateTapped(object sender, EventArgs e)
    {
        var result = await DisplayPromptAsync("انتخاب تاریخ شمسی", 
            "تاریخ را به صورت (سال/ماه/روز) وارد کنید:\nمثال: 1403/12/29", 
            initialValue: EndDateLabel.Text,
            keyboard: Keyboard.Numeric,
            maxLength: 10);
        
        if (!string.IsNullOrEmpty(result) && result.Length == 10 && result.Contains('/'))
        {
            var parts = result.Split('/');
            if (parts.Length == 3 && int.TryParse(parts[0], out int year) && 
                int.TryParse(parts[1], out int month) && int.TryParse(parts[2], out int day))
            {
                try
                {
                    var persianDate = new DateTime(year, month, day, _pc);
                    _selectedEndDate = persianDate;
                    UpdateEndDateLabel();
                }
                catch
                {
                    await DisplayAlert("خطا", "تاریخ وارد شده معتبر نیست", "باشه");
                }
            }
            else
            {
                await DisplayAlert("خطا", "فرمت تاریخ نامعتبر است. فرمت صحیح: 1403/12/29", "باشه");
            }
        }
    }

    private async Task LoadLogs()
    {
        await LoadLogs(_currentFilter, _selectedStartDate, _selectedEndDate, StartTimePicker.Time, EndTimePicker.Time, _selectedUser);
    }

    private async Task LoadLogs(string filter, DateTime startDate, DateTime endDate, TimeSpan? startTime, TimeSpan? endTime, User? selectedUser)
    {
        try
        {
            var query = _dbContext.SystemLogs
                .Include(l => l.User)
                .AsQueryable();

            switch (filter)
            {
                case "UserActions":
                    query = query.Where(l => l.ActionType == "CreateUser" || l.ActionType == "EditUser" || l.ActionType == "DeleteUser" || l.ActionType == "ChangePassword");
                    break;
                case "LoginActions":
                    query = query.Where(l => l.ActionType == "Login" || l.ActionType == "Logout" || l.ActionType == "LoginFailed");
                    break;
                case "SystemActions":
                    query = query.Where(l => l.ActionType == "SystemSetting" || l.ActionType == "Backup");
                    break;
            }

            var startDateTime = startDate.Date + (startTime ?? new TimeSpan(0, 0, 0));
            var endDateTime = endDate.Date + (endTime ?? new TimeSpan(23, 59, 59));
            query = query.Where(l => l.LogDate >= startDateTime && l.LogDate <= endDateTime);

            if (selectedUser != null)
            {
                query = query.Where(l => l.UserID == selectedUser.UserID);
            }

            var logs = await query
                .OrderByDescending(l => l.LogDate)
                .ToListAsync();

            _allLogs = logs.Select(l => new LogViewModel
            {
                LogID = l.LogID,
                LogDate = l.LogDate,
                PersianLogDate = ConvertToPersianDateTime(l.LogDate),
                ActionType = GetActionTypePersian(l.ActionType ?? ""),
                Action = l.Action ?? "",
                UserName = l.User?.FullName ?? "سیستم",
                IPAddress = l.IPAddress ?? "Unknown",
                ActionIcon = GetActionIcon(l.ActionType)
            }).ToList();

            _filteredLogs = new List<LogViewModel>(_allLogs);
            LogsCollectionView.ItemsSource = _filteredLogs;

            await UpdateStatistics();
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا", $"خطا در بارگیری لاگ‌ها: {ex.Message}", "باشه");
        }
    }

    private void OnLogSearchChanged(object? sender, TextChangedEventArgs e)
    {
        var searchText = e.NewTextValue?.Trim().ToLower() ?? "";
        
        if (string.IsNullOrEmpty(searchText))
        {
            _filteredLogs = new List<LogViewModel>(_allLogs);
        }
        else
        {
            _filteredLogs = _allLogs.Where(l => 
                l.Action.ToLower().Contains(searchText) ||
                l.UserName.ToLower().Contains(searchText) ||
                l.ActionType.ToLower().Contains(searchText)
            ).ToList();
        }
        
        LogsCollectionView.ItemsSource = _filteredLogs;
    }

    private string ConvertToPersianDateTime(DateTime date)
    {
        int year = _pc.GetYear(date);
        int month = _pc.GetMonth(date);
        int day = _pc.GetDayOfMonth(date);
        return $"{year}/{month:00}/{day:00} {date.Hour:00}:{date.Minute:00}:{date.Second:00}";
    }

    private string GetActionTypePersian(string actionType)
    {
        switch (actionType)
        {
            case "Login": return "ورود به سیستم";
            case "Logout": return "خروج از سیستم";
            case "LoginFailed": return "ورود ناموفق";
            case "CreateUser": return "ایجاد کاربر";
            case "EditUser": return "ویرایش کاربر";
            case "DeleteUser": return "حذف کاربر";
            case "ChangePassword": return "تغییر رمز عبور";
            default: return actionType;
        }
    }

    private async Task UpdateStatistics()
    {
        var today = DateTime.Now.Date;
        
        var totalCount = await _dbContext.SystemLogs.CountAsync();
        var todayCount = await _dbContext.SystemLogs.CountAsync(l => l.LogDate.Date == today);

        TotalCountLabel.Text = $"کل: {totalCount}";
        TodayCountLabel.Text = $"امروز: {todayCount}";
    }

    private string GetActionIcon(string? actionType)
    {
        switch (actionType)
        {
            case "Login": return "🔓";
            case "Logout": return "🔒";
            case "LoginFailed": return "⚠️";
            case "CreateUser": return "➕";
            case "EditUser": return "✏️";
            case "DeleteUser": return "🗑️";
            case "ChangePassword": return "🔑";
            default: return "📋";
        }
    }

    private void OnClearDateFilterClicked(object sender, EventArgs e)
    {
        SetDefaultDates();
        DisplayAlert("توجه", "فیلتر تاریخ بازنشانی شد", "باشه");
    }

    private async void OnAllFilterClicked(object sender, EventArgs e)
    {
        _currentFilter = "All";
        ResetButtonColors();
        AllButton.BackgroundColor = Colors.Green;
        await LoadLogs(_currentFilter, _selectedStartDate, _selectedEndDate, StartTimePicker.Time, EndTimePicker.Time, _selectedUser);
        FilterInfoLabel.Text = "نمایش همه لاگ‌ها";
    }

    private async void OnUserActionsFilterClicked(object sender, EventArgs e)
    {
        _currentFilter = "UserActions";
        ResetButtonColors();
        UserActionsButton.BackgroundColor = Colors.Green;
        await LoadLogs(_currentFilter, _selectedStartDate, _selectedEndDate, StartTimePicker.Time, EndTimePicker.Time, _selectedUser);
        FilterInfoLabel.Text = "نمایش عملیات مدیریت کاربران";
    }

    private async void OnLoginActionsFilterClicked(object sender, EventArgs e)
    {
        _currentFilter = "LoginActions";
        ResetButtonColors();
        LoginActionsButton.BackgroundColor = Colors.Green;
        await LoadLogs(_currentFilter, _selectedStartDate, _selectedEndDate, StartTimePicker.Time, EndTimePicker.Time, _selectedUser);
        FilterInfoLabel.Text = "نمایش عملیات ورود و خروج";
    }

    private async void OnSystemActionsFilterClicked(object sender, EventArgs e)
    {
        _currentFilter = "SystemActions";
        ResetButtonColors();
        SystemActionsButton.BackgroundColor = Colors.Green;
        await LoadLogs(_currentFilter, _selectedStartDate, _selectedEndDate, StartTimePicker.Time, EndTimePicker.Time, _selectedUser);
        FilterInfoLabel.Text = "نمایش عملیات سیستمی";
    }

    private void ResetButtonColors()
    {
        AllButton.BackgroundColor = Colors.Gray;
        UserActionsButton.BackgroundColor = Colors.Gray;
        LoginActionsButton.BackgroundColor = Colors.Gray;
        SystemActionsButton.BackgroundColor = Colors.Gray;
    }

    private async void OnSearchClicked(object sender, EventArgs e)
    {
        await LoadLogs(_currentFilter, _selectedStartDate, _selectedEndDate, StartTimePicker.Time, EndTimePicker.Time, _selectedUser);
    }

    private async void OnExportExcelClicked(object sender, EventArgs e)
    {
        if (_filteredLogs.Count == 0)
        {
            await DisplayAlert("خطا", "هیچ داده‌ایی برای خروجی گرفتن وجود ندارد", "باشه");
            return;
        }

        try
        {
            // درخواست از کاربر برای وارد کردن مسیر ذخیره
            string? savePath = await DisplayPromptAsync("ذخیره فایل CSV", 
                "لطفاً مسیر کامل ذخیره فایل را وارد کنید:\n(مثال: C:\\Users\\YourName\\Desktop\\logs.csv)", 
                initialValue: Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"Logs_{DateTime.Now:yyyyMMdd_HHmmss}.csv"),
                maxLength: 300);
            
            if (string.IsNullOrEmpty(savePath))
            {
                return; // کاربر انصراف داد
            }

            // اطمینان از پسوند .csv
            if (!savePath.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                savePath += ".csv";
            }

            // ایجاد محتوای CSV
            var csv = new StringBuilder();
            csv.AppendLine("\"ردیف\",\"تاریخ و زمان\",\"نوع عملیات\",\"توضیحات کامل\",\"کاربر\",\"IP آدرس\"");

            int rowNumber = 1;
            foreach (var log in _filteredLogs)
            {
                string line = $"\"{rowNumber}\",\"{log.PersianLogDate}\",\"{log.ActionType}\",\"{log.Action}\",\"{log.UserName}\",\"{log.IPAddress}\"";
                csv.AppendLine(line);
                rowNumber++;
            }

            // ذخیره فایل
            File.WriteAllText(savePath, csv.ToString(), Encoding.UTF8);

            await DisplayAlert("موفق", $"فایل خروجی با موفقیت ذخیره شد\n\nمسیر: {savePath}\nتعداد رکوردها: {_filteredLogs.Count}", "باشه");
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا", $"خطا در ذخیره فایل: {ex.Message}", "باشه");
        }
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}

public class LogViewModel
{
    public long LogID { get; set; }
    public DateTime LogDate { get; set; }
    public string PersianLogDate { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string IPAddress { get; set; } = string.Empty;
    public string ActionIcon { get; set; } = string.Empty;
}