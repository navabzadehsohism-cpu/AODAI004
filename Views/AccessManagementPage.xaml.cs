using AODAI004.Data;
using AODAI004.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;

namespace AODAI004.Views;

public partial class AccessManagementPage : ContentPage
{
    private readonly AppDbContext _dbContext;
    private readonly User _targetUser;
    private ObservableCollection<SectionItem> _allSections = new();
    private string _selectedSection = "";
    private string _selectedAccessLevel = "";
    private ObservableCollection<UserAccessViewModel> _currentAccesses = new();

    private readonly List<string> _availableSections = new List<string>
    {
        "مشتریان", "اطلاعات محصول لجستیک", "اطلاعات محصول بازرگانی", "لجستیک",
        "ثبت سفارش", "کارشناس ترخیص", "فاکتورها", "گزارشات", "انبار", "خدمات پس از فروش", "تنظیمات"
    };

    private readonly List<string> _accessLevels = new List<string>
    {
        "کارشناس", "سرپرست", "رئیس", "مدیر", "معاون", "ادمین"
    };

    public AccessManagementPage(User targetUser)
    {
        InitializeComponent();
        
        _targetUser = targetUser;
        
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var connectionString = "Data Source=PC-AOD;Initial Catalog=AODAI004_DB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True";
        optionsBuilder.UseSqlServer(connectionString);
        _dbContext = new AppDbContext(optionsBuilder.Options);
        
        UserInfoLabel.Text = $"تنظیم دسترسی‌ها برای: {_targetUser.FullName} ({_targetUser.Username})";
        
        LoadSections();
        LoadCurrentAccesses();
    }

    private void LoadSections()
    {
        _allSections = new ObservableCollection<SectionItem>();
        foreach (var section in _availableSections)
        {
            _allSections.Add(new SectionItem { Name = section });
        }
        SectionsCollectionView.ItemsSource = _allSections;
    }

    private async void LoadCurrentAccesses()
    {
        try
        {
            var accesses = await _dbContext.UserSectionAccesses
                .Where(a => a.UserID == _targetUser.UserID)
                .ToListAsync();
            
            _currentAccesses = new ObservableCollection<UserAccessViewModel>();
            foreach (var access in accesses)
            {
                _currentAccesses.Add(new UserAccessViewModel
                {
                    Id = access.Id,
                    SectionName = access.SectionName,
                    AccessLevel = access.AccessLevel,
                    AccessLevelDisplay = GetAccessLevelDisplay(access.AccessLevel),
                    AccessLevelColor = GetAccessLevelColor(access.AccessLevel)
                });
            }
            CurrentAccessCollectionView.ItemsSource = _currentAccesses;
            
            UpdateAccessStatus();
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا", $"خطا در بارگیری دسترسی‌ها: {ex.Message}", "باشه");
        }
    }

    private void UpdateAccessStatus()
    {
        if (_currentAccesses.Count == 0)
        {
            // هیچ دسترسی‌ای وجود ندارد
        }
    }

    private string GetAccessLevelDisplay(string level)
    {
        switch (level)
        {
            case "کارشناس": return "🔰 کارشناس";
            case "سرپرست": return "👔 سرپرست";
            case "رئیس": return "👑 رئیس";
            case "مدیر": return "📋 مدیر";
            case "معاون": return "⭐ معاون";
            case "ادمین": return "⚡ ادمین";
            default: return level;
        }
    }

    private Color GetAccessLevelColor(string level)
    {
        switch (level)
        {
            case "کارشناس": return Colors.Blue;
            case "سرپرست": return Colors.Purple;
            case "رئیس": return Colors.Orange;
            case "مدیر": return Colors.DarkGreen;
            case "معاون": return Colors.Teal;
            case "ادمین": return Colors.Red;
            default: return Colors.Gray;
        }
    }

    private void OnSectionSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        var searchText = e.NewTextValue?.Trim().ToLower() ?? "";
        
        if (string.IsNullOrEmpty(searchText))
        {
            SectionsCollectionView.ItemsSource = _allSections;
        }
        else
        {
            var results = _allSections.Where(s => s.Name.ToLower().Contains(searchText)).ToList();
            SectionsCollectionView.ItemsSource = new ObservableCollection<SectionItem>(results);
        }
    }

    private void OnSectionSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is SectionItem selectedSection)
        {
            _selectedSection = selectedSection.Name;
            SelectedSectionLabel.Text = $"بخش انتخاب شده: {_selectedSection}";
            SelectedSectionFrame.IsVisible = true;
            
            var existingAccess = _currentAccesses.FirstOrDefault(a => a.SectionName == _selectedSection);
            if (existingAccess != null)
            {
                _selectedAccessLevel = existingAccess.AccessLevel;
                SelectedAccessLabel.Text = $"سطح دسترسی فعلی: {GetAccessLevelDisplay(_selectedAccessLevel)}";
            }
            else
            {
                _selectedAccessLevel = "";
                SelectedAccessLabel.Text = "سطح دسترسی انتخاب شده: هیچکدام (عدم دسترسی)";
            }
        }
    }

    private void OnClearSectionClicked(object sender, EventArgs e)
    {
        _selectedSection = "";
        SelectedSectionFrame.IsVisible = false;
        SectionsCollectionView.SelectedItem = null;
        _selectedAccessLevel = "";
        SelectedAccessLabel.Text = "سطح دسترسی انتخاب شده: هیچکدام";
    }

    private async void OnAccessLevelSelected(string level)
    {
        if (string.IsNullOrEmpty(_selectedSection))
        {
            await DisplayAlert("توجه", "لطفاً ابتدا یک بخش را انتخاب کنید", "باشه");
            return;
        }
        
        _selectedAccessLevel = level;
        SelectedAccessLabel.Text = $"سطح دسترسی انتخاب شده: {GetAccessLevelDisplay(level)}";
        
        try
        {
            var existingAccess = await _dbContext.UserSectionAccesses
                .FirstOrDefaultAsync(a => a.UserID == _targetUser.UserID && a.SectionName == _selectedSection);

            if (existingAccess != null)
            {
                existingAccess.AccessLevel = _selectedAccessLevel;
                _dbContext.UserSectionAccesses.Update(existingAccess);
            }
            else
            {
                var newAccess = new UserSectionAccess
                {
                    UserID = _targetUser.UserID,
                    SectionName = _selectedSection,
                    AccessLevel = _selectedAccessLevel,
                    CreatedDate = DateTime.Now
                };
                await _dbContext.UserSectionAccesses.AddAsync(newAccess);
            }

            await _dbContext.SaveChangesAsync();
            
            LoadCurrentAccesses();
            
            await DisplayAlert("موفق", $"دسترسی بخش {_selectedSection} با سطح {GetAccessLevelDisplay(level)} ذخیره شد", "باشه");
            
            _selectedSection = "";
            _selectedAccessLevel = "";
            SelectedSectionFrame.IsVisible = false;
            SectionsCollectionView.SelectedItem = null;
            SelectedAccessLabel.Text = "سطح دسترسی انتخاب شده: هیچکدام";
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا", $"خطا در ذخیره دسترسی: {ex.Message}", "باشه");
        }
    }

    private async void OnDeleteAccessClicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        if (button?.CommandParameter == null) return;
        
        int accessId = (int)button.CommandParameter;
        
        var confirm = await DisplayAlert("تأیید حذف", "آیا از حذف این دسترسی مطمئن هستید؟", "بله", "خیر");
        if (confirm)
        {
            var access = await _dbContext.UserSectionAccesses.FindAsync(accessId);
            if (access != null)
            {
                _dbContext.UserSectionAccesses.Remove(access);
                await _dbContext.SaveChangesAsync();
                LoadCurrentAccesses();
            }
        }
    }

    // دکمه‌های سطح دسترسی
    private void OnExpertClicked(object sender, EventArgs e) => OnAccessLevelSelected("کارشناس");
    private void OnSupervisorClicked(object sender, EventArgs e) => OnAccessLevelSelected("سرپرست");
    private void OnChiefClicked(object sender, EventArgs e) => OnAccessLevelSelected("رئیس");
    private void OnManagerClicked(object sender, EventArgs e) => OnAccessLevelSelected("مدیر");
    private void OnDeputyClicked(object sender, EventArgs e) => OnAccessLevelSelected("معاون");
    private void OnAdminClicked(object sender, EventArgs e) => OnAccessLevelSelected("ادمین");
}

public class SectionItem
{
    public string Name { get; set; } = string.Empty;
}

public class UserAccessViewModel
{
    public int Id { get; set; }
    public string SectionName { get; set; } = string.Empty;
    public string AccessLevel { get; set; } = string.Empty;
    public string AccessLevelDisplay { get; set; } = string.Empty;
    public Color AccessLevelColor { get; set; } = Colors.Gray;
}