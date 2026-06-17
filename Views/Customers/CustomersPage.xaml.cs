using AODAI004.Data;
using AODAI004.Models;
using AODAI004.Services;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;
using System.Text;
using ClosedXML.Excel;

#if WINDOWS
using Windows.Storage.Pickers;
using Windows.Storage;
using WinRT.Interop;
#endif

namespace AODAI004.Views.Customers;

public partial class CustomersPage : ContentPage
{
    private readonly AppDbContext _dbContext;
    private readonly User _currentUser;
    private readonly LogService _logService;
    private ObservableCollection<CustomerViewModel> _allCustomers = new();

    public CustomersPage(User currentUser)
    {
        InitializeComponent();
        
        _currentUser = currentUser;
        
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var connectionString = "Data Source=PC-AOD;Initial Catalog=AODAI004_DB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True";
        optionsBuilder.UseSqlServer(connectionString);
        _dbContext = new AppDbContext(optionsBuilder.Options);
        _logService = new LogService(_dbContext);
        
        SearchBar.TextChanged += OnSearchTextChanged;
        
        LoadCustomers();
    }

    public async void LoadCustomers()
    {
        try
        {
            var customers = await _dbContext.Customers
                .OrderByDescending(c => c.CustomerID)
                .ToListAsync();
            
            _allCustomers.Clear();
            foreach (var c in customers)
            {
                string code = "";
                string displayName = "";
                
                if (c.CustomerType == 1) // حقیقی
                {
                    code = c.NationalCode ?? "";
                    displayName = c.SakaFullName ?? "";
                }
                else // حقوقی
                {
                    code = c.NationalCode ?? ""; // کد اقتصادی
                    displayName = c.SakaFullName ?? ""; // نام شرکت
                }
                
                _allCustomers.Add(new CustomerViewModel
                {
                    CustomerID = c.CustomerID,
                    DisplayName = displayName,
                    Code = code,
                    CustomerType = c.CustomerType,
                    CustomerTypeText = c.CustomerType == 1 ? "👤 حقیقی" : "🏢 حقوقی",
                    CustomerTypeColor = c.CustomerType == 1 ? Colors.Blue : Colors.Green
                });
            }
            
            CustomersCollectionView.ItemsSource = _allCustomers;
            FilterInfoLabel.Text = $"📊 تعداد مشتریان: {_allCustomers.Count}";
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا", $"خطا در بارگیری مشتریان: {ex.Message}", "باشه");
        }
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        var searchText = e.NewTextValue?.Trim().ToLower() ?? "";
        
        if (string.IsNullOrEmpty(searchText))
        {
            CustomersCollectionView.ItemsSource = _allCustomers;
        }
        else
        {
            var filtered = _allCustomers.Where(c => 
                c.DisplayName.ToLower().Contains(searchText) ||
                c.Code.ToLower().Contains(searchText)
            ).ToList();
            CustomersCollectionView.ItemsSource = filtered;
        }
    }

    private async void OnAddCustomerClicked(object sender, EventArgs e)
    {
        var addPage = new AddEditCustomerPage(_currentUser, null);
        addPage.Disappearing += (s, args) => LoadCustomers();
        await Navigation.PushAsync(addPage);
    }

    private async void OnEditClicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        if (button?.CommandParameter == null) return;
        
        int customerId = (int)button.CommandParameter;
        
        var customer = await _dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CustomerID == customerId);
        
        if (customer != null)
        {
            var editPage = new AddEditCustomerPage(_currentUser, customer);
            editPage.Disappearing += (s, args) => LoadCustomers();
            await Navigation.PushAsync(editPage);
        }
    }

    private async void OnDeleteClicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        if (button?.CommandParameter == null) return;
        
        int customerId = (int)button.CommandParameter;
        
        bool answer = await DisplayAlert("تأیید حذف", "آیا از حذف این مشتری مطمئن هستید؟", "بله", "خیر");
        
        if (answer)
        {
            var customer = await _dbContext.Customers.FindAsync(customerId);
            if (customer != null)
            {
                _dbContext.Customers.Remove(customer);
                await _dbContext.SaveChangesAsync();
                
                await _logService.LogAsync(_currentUser.UserID, "DeleteCustomer", $"حذف مشتری: {customer.SakaFullName}");
                LoadCustomers();
                await DisplayAlert("موفق", "مشتری با موفقیت حذف شد", "باشه");
            }
        }
    }

    // ============================================================
    // IMPORT EXCEL (آپلود)
    // ============================================================
    private async void OnImportExcelClicked(object sender, EventArgs e)
    {
        try
        {
            string? filePath = await OpenFileDialogAsync();
            
            if (string.IsNullOrEmpty(filePath))
            {
                return;
            }

            var workbook = new XLWorkbook(filePath);
            var worksheet = workbook.Worksheet(1);
            
            int importedCount = 0;
            int updatedCount = 0;
            int skippedCount = 0;
            int errorCount = 0;
            var errors = new List<string>();

            int lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;

            for (int row = 2; row <= lastRow; row++)
            {
                try
                {
                    // ===== ستون‌های اصلی =====
                    string customerType = worksheet.Cell(row, 2).GetString().Trim();
                    string fullName = worksheet.Cell(row, 3).GetString().Trim();
                    string nationalCode = worksheet.Cell(row, 4).GetString().Trim();
                    string economicCode = worksheet.Cell(row, 5).GetString().Trim();
                    string sakaPhone = worksheet.Cell(row, 6).GetString().Trim();
                    string idNumber = worksheet.Cell(row, 7).GetString().Trim();
                    string issuePlace = worksheet.Cell(row, 8).GetString().Trim();
                    string fatherName = worksheet.Cell(row, 9).GetString().Trim();
                    string birthDateStr = worksheet.Cell(row, 10).GetString().Trim();
                    string sakaPostalCode = worksheet.Cell(row, 11).GetString().Trim();
                    string province = worksheet.Cell(row, 12).GetString().Trim();
                    string city = worksheet.Cell(row, 13).GetString().Trim();
                    string sakaAddress = worksheet.Cell(row, 14).GetString().Trim();
                    string requestMobile = worksheet.Cell(row, 15).GetString().Trim();
                    string requestPhone = worksheet.Cell(row, 16).GetString().Trim();
                    string requestPostalCode = worksheet.Cell(row, 17).GetString().Trim();
                    string requestAddress = worksheet.Cell(row, 18).GetString().Trim();
                    string description = worksheet.Cell(row, 19).GetString().Trim();
                    string lawyerFullName = worksheet.Cell(row, 20).GetString().Trim();
                    string lawyerPhone = worksheet.Cell(row, 21).GetString().Trim();
                    string documentId = worksheet.Cell(row, 22).GetString().Trim();
                    string verificationCode = worksheet.Cell(row, 23).GetString().Trim();

                    // ===== فیلدهای جدید بخش سایر =====
                    string specialCases = worksheet.Cell(row, 24).GetString().Trim();
                    string veteranPercent = worksheet.Cell(row, 25).GetString().Trim();
                    string disabilityType = worksheet.Cell(row, 26).GetString().Trim();
                    string specialDisease = worksheet.Cell(row, 27).GetString().Trim();
                    string isSacredDefenderStr = worksheet.Cell(row, 28).GetString().Trim();

                    if (string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(nationalCode))
                    {
                        skippedCount++;
                        continue;
                    }

                    int type = customerType == "حقوقی" ? 2 : 1;
                    
                    DateTime? birthDate = null;
                    if (!string.IsNullOrEmpty(birthDateStr))
                    {
                        try
                        {
                            var pc = new System.Globalization.PersianCalendar();
                            var parts = birthDateStr.Split('/');
                            if (parts.Length == 3)
                            {
                                int year = int.Parse(parts[0]);
                                int month = int.Parse(parts[1]);
                                int day = int.Parse(parts[2]);
                                birthDate = pc.ToDateTime(year, month, day, 0, 0, 0, 0);
                            }
                        }
                        catch { }
                    }

                    Customer? existing = null;
                    if (!string.IsNullOrEmpty(nationalCode))
                    {
                        existing = await _dbContext.Customers
                            .FirstOrDefaultAsync(c => c.NationalCode == nationalCode);
                    }

                    if (existing != null)
                    {
                        // ===== به‌روزرسانی =====
                        existing.SakaFullName = fullName;
                        existing.NationalCode = nationalCode;
                        existing.NationalCode = string.IsNullOrEmpty(economicCode) ? nationalCode : economicCode;
                        existing.SakaPhone = string.IsNullOrEmpty(sakaPhone) ? null : sakaPhone;
                        existing.IdNumber = string.IsNullOrEmpty(idNumber) ? null : idNumber;
                        existing.IssuePlace = string.IsNullOrEmpty(issuePlace) ? null : issuePlace;
                        existing.FatherName = string.IsNullOrEmpty(fatherName) ? null : fatherName;
                        existing.BirthDate = birthDate;
                        existing.SakaPostalCode = string.IsNullOrEmpty(sakaPostalCode) ? null : sakaPostalCode;
                        existing.Province = string.IsNullOrEmpty(province) ? null : province;
                        existing.City = string.IsNullOrEmpty(city) ? null : city;
                        existing.SakaAddress = string.IsNullOrEmpty(sakaAddress) ? null : sakaAddress;
                        existing.RequestMobile = string.IsNullOrEmpty(requestMobile) ? null : requestMobile;
                        existing.RequestPhone = string.IsNullOrEmpty(requestPhone) ? null : requestPhone;
                        existing.RequestPostalCode = string.IsNullOrEmpty(requestPostalCode) ? null : requestPostalCode;
                        existing.RequestAddress = string.IsNullOrEmpty(requestAddress) ? null : requestAddress;
                        existing.Description = string.IsNullOrEmpty(description) ? null : description;
                        existing.LawyerFullName = string.IsNullOrEmpty(lawyerFullName) ? null : lawyerFullName;
                        existing.LawyerPhone = string.IsNullOrEmpty(lawyerPhone) ? null : lawyerPhone;
                        existing.DocumentId = string.IsNullOrEmpty(documentId) ? null : documentId;
                        existing.VerificationCode = string.IsNullOrEmpty(verificationCode) ? null : verificationCode;

                        // ===== فیلدهای جدید بخش سایر =====
                        existing.SpecialCases = string.IsNullOrEmpty(specialCases) ? null : specialCases;
                        existing.VeteranPercent = string.IsNullOrEmpty(veteranPercent) ? null : veteranPercent;
                        existing.DisabilityType = string.IsNullOrEmpty(disabilityType) ? null : disabilityType;
                        existing.SpecialDisease = string.IsNullOrEmpty(specialDisease) ? null : specialDisease;
                        existing.IsSacredDefender = isSacredDefenderStr == "بله" || isSacredDefenderStr == "true" || isSacredDefenderStr == "1";

                        existing.ModifiedBy = _currentUser.UserID;
                        existing.ModifiedDate = DateTime.Now;
                        
                        await _dbContext.SaveChangesAsync();
                        updatedCount++;
                    }
                    else
                    {
                        // ===== ثبت جدید =====
                        var customer = new Customer
                        {
                            CustomerType = type,
                            SakaFullName = fullName,
                            NationalCode = string.IsNullOrEmpty(economicCode) ? nationalCode : economicCode,
                            SakaPhone = string.IsNullOrEmpty(sakaPhone) ? null : sakaPhone,
                            IdNumber = string.IsNullOrEmpty(idNumber) ? null : idNumber,
                            IssuePlace = string.IsNullOrEmpty(issuePlace) ? null : issuePlace,
                            FatherName = string.IsNullOrEmpty(fatherName) ? null : fatherName,
                            BirthDate = birthDate,
                            SakaPostalCode = string.IsNullOrEmpty(sakaPostalCode) ? null : sakaPostalCode,
                            Province = string.IsNullOrEmpty(province) ? null : province,
                            City = string.IsNullOrEmpty(city) ? null : city,
                            SakaAddress = string.IsNullOrEmpty(sakaAddress) ? null : sakaAddress,
                            RequestMobile = string.IsNullOrEmpty(requestMobile) ? null : requestMobile,
                            RequestPhone = string.IsNullOrEmpty(requestPhone) ? null : requestPhone,
                            RequestPostalCode = string.IsNullOrEmpty(requestPostalCode) ? null : requestPostalCode,
                            RequestAddress = string.IsNullOrEmpty(requestAddress) ? null : requestAddress,
                            Description = string.IsNullOrEmpty(description) ? null : description,
                            LawyerFullName = string.IsNullOrEmpty(lawyerFullName) ? null : lawyerFullName,
                            LawyerPhone = string.IsNullOrEmpty(lawyerPhone) ? null : lawyerPhone,
                            DocumentId = string.IsNullOrEmpty(documentId) ? null : documentId,
                            VerificationCode = string.IsNullOrEmpty(verificationCode) ? null : verificationCode,
                            
                            // ===== فیلدهای جدید بخش سایر =====
                            SpecialCases = string.IsNullOrEmpty(specialCases) ? null : specialCases,
                            VeteranPercent = string.IsNullOrEmpty(veteranPercent) ? null : veteranPercent,
                            DisabilityType = string.IsNullOrEmpty(disabilityType) ? null : disabilityType,
                            SpecialDisease = string.IsNullOrEmpty(specialDisease) ? null : specialDisease,
                            IsSacredDefender = isSacredDefenderStr == "بله" || isSacredDefenderStr == "true" || isSacredDefenderStr == "1",
                            
                            CreatedBy = _currentUser.UserID,
                            CreatedDate = DateTime.Now,
                            IsActive = true
                        };
                        
                        await _dbContext.Customers.AddAsync(customer);
                        await _dbContext.SaveChangesAsync();
                        importedCount++;
                    }
                }
                catch (Exception ex)
                {
                    errorCount++;
                    errors.Add($"ردیف {row}: {ex.Message}");
                }
            }

            string message = $"✅ تعداد ثبت شده: {importedCount}\n" +
                             $"🔄 تعداد به‌روزرسانی: {updatedCount}\n" +
                             $"⏭️ تعداد رد شده: {skippedCount}\n" +
                             $"❌ تعداد خطا: {errorCount}";
            
            if (errors.Count > 0)
            {
                message += $"\n\nخطاها:\n{string.Join("\n", errors.Take(5))}";
                if (errors.Count > 5) message += $"\n... و {errors.Count - 5} خطای دیگر";
            }

            await DisplayAlert("نتیجه آپلود", message, "باشه");
            LoadCustomers();
            await _logService.LogAsync(_currentUser.UserID, "ImportCustomers", $"آپلود {importedCount} مشتری جدید و {updatedCount} به‌روزرسانی");
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا", $"خطا در آپلود فایل: {ex.Message}", "باشه");
        }
    }

    private async void OnExportExcelClicked(object sender, EventArgs e)
{
    try
    {
        if (_allCustomers.Count == 0)
        {
            await DisplayAlert("خطا", "هیچ مشتری برای خروجی گرفتن وجود ندارد", "باشه");
            return;
        }

        string fileType = await DisplayActionSheet("انتخاب نوع فایل خروجی", "انصراف", null, 
            "📊 Excel (xlsx)", "📄 CSV");
        
        if (string.IsNullOrEmpty(fileType) || fileType == "انصراف")
        {
            return;
        }

        bool isExcel = fileType.Contains("Excel");
        string extension = isExcel ? ".xlsx" : ".csv";
        string fileTypeName = isExcel ? "Excel File" : "CSV File";
        
        string? filePath = await SaveFileDialogAsync(extension, fileTypeName);
        
        if (string.IsNullOrEmpty(filePath))
        {
            return;
        }

        var customers = await _dbContext.Customers
            .OrderByDescending(c => c.CustomerID)
            .ToListAsync();

        var pc = new System.Globalization.PersianCalendar();

        if (isExcel)
        {
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("مشتریان");
                worksheet.RightToLeft = true;
                
                // ===== هدرها با فیلدهای حقوقی =====
                worksheet.Cell(1, 1).Value = "ردیف";
                worksheet.Cell(1, 2).Value = "نوع مشتری";
                worksheet.Cell(1, 3).Value = "نام و نام خانوادگی / نام شرکت";
                worksheet.Cell(1, 4).Value = "کد ملی";
                worksheet.Cell(1, 5).Value = "کد اقتصادی";
                worksheet.Cell(1, 6).Value = "شماره همراه سخا";
                worksheet.Cell(1, 7).Value = "شماره ثابت سخا";
                worksheet.Cell(1, 8).Value = "ایمیل سخا";
                worksheet.Cell(1, 9).Value = "شماره شناسنامه";
                worksheet.Cell(1, 10).Value = "صادره";
                worksheet.Cell(1, 11).Value = "نام پدر";
                worksheet.Cell(1, 12).Value = "تاریخ تولد";
                worksheet.Cell(1, 13).Value = "کد پستی سخا";
                worksheet.Cell(1, 14).Value = "استان";
                worksheet.Cell(1, 15).Value = "شهر/شهرستان";
                worksheet.Cell(1, 16).Value = "آدرس سخا";
                worksheet.Cell(1, 17).Value = "شماره همراه (فرم درخواست)";
                worksheet.Cell(1, 18).Value = "شماره ثابت (فرم درخواست)";
                worksheet.Cell(1, 19).Value = "کد پستی (فرم درخواست)";
                worksheet.Cell(1, 20).Value = "آدرس (فرم درخواست)";
                worksheet.Cell(1, 21).Value = "توضیحات";
                worksheet.Cell(1, 22).Value = "نام خانوادگی وکیل";
                worksheet.Cell(1, 23).Value = "شماره وکیل";
                worksheet.Cell(1, 24).Value = "شناسه سند";
                worksheet.Cell(1, 25).Value = "رمز تصدیق";
                
                // ===== فیلدهای حقوقی =====
                worksheet.Cell(1, 26).Value = "شماره ثبت شرکت";
                worksheet.Cell(1, 27).Value = "شماره همراه شرکت";
                worksheet.Cell(1, 28).Value = "شماره ثابت شرکت";
                worksheet.Cell(1, 29).Value = "شماره فکس";
                worksheet.Cell(1, 30).Value = "ایمیل شرکت";
                worksheet.Cell(1, 31).Value = "کشور";
                worksheet.Cell(1, 32).Value = "آدرس شرکت";
                
                // ===== فیلدهای بخش سایر =====
                worksheet.Cell(1, 33).Value = "موارد خاص";
                worksheet.Cell(1, 34).Value = "درصد جانبازی";
                worksheet.Cell(1, 35).Value = "نوع معلولیت";
                worksheet.Cell(1, 36).Value = "بیماری خاص";
                worksheet.Cell(1, 37).Value = "ایثارگر";
                worksheet.Cell(1, 38).Value = "تاریخ ثبت";
                
                var headerRange = worksheet.Range(1, 1, 1, 38);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.FromArgb(81, 43, 212);
                headerRange.Style.Font.FontColor = XLColor.White;
                headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                headerRange.Style.Alignment.WrapText = true;
                
                int rowNumber = 2;
                foreach (var c in customers)
                {
                    string customerType = c.CustomerType == 1 ? "حقیقی" : "حقوقی";
                    string nationalCode = c.NationalCode ?? "";
                    string economicCode = c.NationalCode ?? "";
                    
                    string birthDate = "";
                    if (c.BirthDate.HasValue)
                    {
                        int year = pc.GetYear(c.BirthDate.Value);
                        int month = pc.GetMonth(c.BirthDate.Value);
                        int day = pc.GetDayOfMonth(c.BirthDate.Value);
                        birthDate = $"{year}/{month:00}/{day:00}";
                    }
                    
                    string createdDate = "";
                    int cyear = pc.GetYear(c.CreatedDate);
                    int cmonth = pc.GetMonth(c.CreatedDate);
                    int cday = pc.GetDayOfMonth(c.CreatedDate);
                    createdDate = $"{cyear}/{cmonth:00}/{cday:00}";
                    
                    worksheet.Cell(rowNumber, 1).Value = rowNumber - 1;
                    worksheet.Cell(rowNumber, 2).Value = customerType;
                    worksheet.Cell(rowNumber, 3).Value = c.SakaFullName ?? "";
                    worksheet.Cell(rowNumber, 4).Value = nationalCode;
                    worksheet.Cell(rowNumber, 5).Value = economicCode;
                    worksheet.Cell(rowNumber, 6).Value = c.SakaPhone ?? "";
                    worksheet.Cell(rowNumber, 7).Value = c.SakaLandline ?? "";
                    worksheet.Cell(rowNumber, 8).Value = c.SakaEmail ?? "";
                    worksheet.Cell(rowNumber, 9).Value = c.IdNumber ?? "";
                    worksheet.Cell(rowNumber, 10).Value = c.IssuePlace ?? "";
                    worksheet.Cell(rowNumber, 11).Value = c.FatherName ?? "";
                    worksheet.Cell(rowNumber, 12).Value = birthDate;
                    worksheet.Cell(rowNumber, 13).Value = c.SakaPostalCode ?? "";
                    worksheet.Cell(rowNumber, 14).Value = c.Province ?? "";
                    worksheet.Cell(rowNumber, 15).Value = c.City ?? "";
                    worksheet.Cell(rowNumber, 16).Value = c.SakaAddress ?? "";
                    worksheet.Cell(rowNumber, 17).Value = c.RequestMobile ?? "";
                    worksheet.Cell(rowNumber, 18).Value = c.RequestPhone ?? "";
                    worksheet.Cell(rowNumber, 19).Value = c.RequestPostalCode ?? "";
                    worksheet.Cell(rowNumber, 20).Value = c.RequestAddress ?? "";
                    worksheet.Cell(rowNumber, 21).Value = c.Description ?? "";
                    worksheet.Cell(rowNumber, 22).Value = c.LawyerFullName ?? "";
                    worksheet.Cell(rowNumber, 23).Value = c.LawyerPhone ?? "";
                    worksheet.Cell(rowNumber, 24).Value = c.DocumentId ?? "";
                    worksheet.Cell(rowNumber, 25).Value = c.VerificationCode ?? "";
                    
                    // ===== فیلدهای حقوقی =====
                    worksheet.Cell(rowNumber, 26).Value = c.RegistrationNumber ?? "";
                    worksheet.Cell(rowNumber, 27).Value = c.Mobile ?? "";
                    worksheet.Cell(rowNumber, 28).Value = c.Landline ?? "";
                    worksheet.Cell(rowNumber, 29).Value = c.FaxNumber ?? "";
                    worksheet.Cell(rowNumber, 30).Value = c.Email ?? "";
                    worksheet.Cell(rowNumber, 31).Value = c.Country ?? "";
                    worksheet.Cell(rowNumber, 32).Value = c.Address ?? "";
                    
                    // ===== فیلدهای بخش سایر =====
                    worksheet.Cell(rowNumber, 33).Value = c.SpecialCases ?? "";
                    worksheet.Cell(rowNumber, 34).Value = c.VeteranPercent ?? "";
                    worksheet.Cell(rowNumber, 35).Value = c.DisabilityType ?? "";
                    worksheet.Cell(rowNumber, 36).Value = c.SpecialDisease ?? "";
                    worksheet.Cell(rowNumber, 37).Value = c.IsSacredDefender ? "بله" : "خیر";
                    worksheet.Cell(rowNumber, 38).Value = createdDate;
                    
                    rowNumber++;
                }
                
                // ===== تنظیم عرض ستون‌ها =====
                worksheet.Column(1).Width = 8;
                worksheet.Column(2).Width = 14;
                worksheet.Column(3).Width = 30;
                worksheet.Column(4).Width = 18;
                worksheet.Column(5).Width = 18;
                worksheet.Column(6).Width = 18;
                worksheet.Column(7).Width = 18;
                worksheet.Column(8).Width = 25;
                worksheet.Column(9).Width = 18;
                worksheet.Column(10).Width = 18;
                worksheet.Column(11).Width = 18;
                worksheet.Column(12).Width = 18;
                worksheet.Column(13).Width = 18;
                worksheet.Column(14).Width = 18;
                worksheet.Column(15).Width = 18;
                worksheet.Column(16).Width = 45;
                worksheet.Column(17).Width = 18;
                worksheet.Column(18).Width = 18;
                worksheet.Column(19).Width = 18;
                worksheet.Column(20).Width = 45;
                worksheet.Column(21).Width = 30;
                worksheet.Column(22).Width = 22;
                worksheet.Column(23).Width = 18;
                worksheet.Column(24).Width = 18;
                worksheet.Column(25).Width = 18;
                worksheet.Column(26).Width = 18;
                worksheet.Column(27).Width = 18;
                worksheet.Column(28).Width = 18;
                worksheet.Column(29).Width = 18;
                worksheet.Column(30).Width = 25;
                worksheet.Column(31).Width = 18;
                worksheet.Column(32).Width = 45;
                worksheet.Column(33).Width = 30;
                worksheet.Column(34).Width = 18;
                worksheet.Column(35).Width = 18;
                worksheet.Column(36).Width = 25;
                worksheet.Column(37).Width = 12;
                worksheet.Column(38).Width = 18;
                
                workbook.SaveAs(filePath);
            }
        }
        else
        {
            // ===== خروجی CSV =====
            var csv = new StringBuilder();
            csv.AppendLine("\"ردیف\",\"نوع مشتری\",\"نام\",\"کد ملی\",\"کد اقتصادی\",\"شماره همراه سخا\",\"شماره ثابت سخا\",\"ایمیل سخا\",\"شماره شناسنامه\",\"صادره\",\"نام پدر\",\"تاریخ تولد\",\"کد پستی سخا\",\"استان\",\"شهر/شهرستان\",\"آدرس سخا\",\"شماره همراه\",\"شماره ثابت\",\"کد پستی\",\"آدرس\",\"توضیحات\",\"نام وکیل\",\"شماره وکیل\",\"شناسه سند\",\"رمز تصدیق\",\"شماره ثبت شرکت\",\"شماره همراه شرکت\",\"شماره ثابت شرکت\",\"شماره فکس\",\"ایمیل شرکت\",\"کشور\",\"آدرس شرکت\",\"موارد خاص\",\"درصد جانبازی\",\"نوع معلولیت\",\"بیماری خاص\",\"ایثارگر\",\"تاریخ ثبت\"");
            
            int rowNumber = 1;
            foreach (var c in customers)
            {
                string customerType = c.CustomerType == 1 ? "حقیقی" : "حقوقی";
                string nationalCode = c.NationalCode ?? "";
                string economicCode = c.NationalCode ?? "";
                
                string birthDate = "";
                if (c.BirthDate.HasValue)
                {
                    int year = pc.GetYear(c.BirthDate.Value);
                    int month = pc.GetMonth(c.BirthDate.Value);
                    int day = pc.GetDayOfMonth(c.BirthDate.Value);
                    birthDate = $"{year}/{month:00}/{day:00}";
                }
                
                string createdDate = "";
                int cyear = pc.GetYear(c.CreatedDate);
                int cmonth = pc.GetMonth(c.CreatedDate);
                int cday = pc.GetDayOfMonth(c.CreatedDate);
                createdDate = $"{cyear}/{cmonth:00}/{cday:00}";
                
                csv.AppendLine($"\"{rowNumber}\",\"{customerType}\",\"{c.SakaFullName ?? ""}\",\"{nationalCode}\",\"{economicCode}\",\"{c.SakaPhone ?? ""}\",\"{c.SakaLandline ?? ""}\",\"{c.SakaEmail ?? ""}\",\"{c.IdNumber ?? ""}\",\"{c.IssuePlace ?? ""}\",\"{c.FatherName ?? ""}\",\"{birthDate}\",\"{c.SakaPostalCode ?? ""}\",\"{c.Province ?? ""}\",\"{c.City ?? ""}\",\"{c.SakaAddress ?? ""}\",\"{c.RequestMobile ?? ""}\",\"{c.RequestPhone ?? ""}\",\"{c.RequestPostalCode ?? ""}\",\"{c.RequestAddress ?? ""}\",\"{c.Description ?? ""}\",\"{c.LawyerFullName ?? ""}\",\"{c.LawyerPhone ?? ""}\",\"{c.DocumentId ?? ""}\",\"{c.VerificationCode ?? ""}\",\"{c.RegistrationNumber ?? ""}\",\"{c.Mobile ?? ""}\",\"{c.Landline ?? ""}\",\"{c.FaxNumber ?? ""}\",\"{c.Email ?? ""}\",\"{c.Country ?? ""}\",\"{c.Address ?? ""}\",\"{c.SpecialCases ?? ""}\",\"{c.VeteranPercent ?? ""}\",\"{c.DisabilityType ?? ""}\",\"{c.SpecialDisease ?? ""}\",\"{(c.IsSacredDefender ? "بله" : "خیر")}\",\"{createdDate}\"");
                rowNumber++;
            }
            
            File.WriteAllText(filePath, csv.ToString(), Encoding.UTF8);
        }

        await DisplayAlert("موفق", $"فایل با موفقیت ذخیره شد\n\nمسیر: {filePath}\nتعداد رکوردها: {customers.Count}", "باشه");
    }
    catch (Exception ex)
    {
        await DisplayAlert("خطا", $"خطا در خروجی گرفتن: {ex.Message}", "باشه");
    }
}

    // ============================================================
    // HELPERS (Open / Save File Dialog)
    // ============================================================
    private async Task<string?> OpenFileDialogAsync()
    {
        try
        {
#if WINDOWS
            var picker = new FileOpenPicker();
            
            var window = App.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView as MauiWinUIWindow;
            if (window != null)
            {
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
                WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
            }
            
            picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
            picker.FileTypeFilter.Add(".xlsx");
            picker.FileTypeFilter.Add(".xls");
            picker.FileTypeFilter.Add(".csv");
            
            var file = await picker.PickSingleFileAsync();
            if (file != null)
            {
                return file.Path;
            }
#else
            var result = await DisplayPromptAsync("آپلود فایل", 
                "مسیر فایل را وارد کنید:", 
                initialValue: "",
                maxLength: 300);
            return result;
#endif
        }
        catch
        {
            return null;
        }
        
        return null;
    }

    private async Task<string?> SaveFileDialogAsync(string extension, string fileTypeName)
    {
        try
        {
#if WINDOWS
            var picker = new FileSavePicker();
            
            var window = App.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView as MauiWinUIWindow;
            if (window != null)
            {
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
                WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
            }
            
            picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
            picker.FileTypeChoices.Add(fileTypeName, new List<string>() { extension });
            picker.DefaultFileExtension = extension;
            picker.SuggestedFileName = $"Customers_{DateTime.Now:yyyyMMdd_HHmmss}";
            
            var file = await picker.PickSaveFileAsync();
            if (file != null)
            {
                return file.Path;
            }
#else
            var defaultPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"Customers_{DateTime.Now:yyyyMMdd_HHmmss}{extension}");
            var result = await DisplayPromptAsync("ذخیره فایل", 
                "مسیر ذخیره فایل را وارد کنید:", 
                initialValue: defaultPath,
                maxLength: 300);
            return result;
#endif
        }
        catch
        {
            var fallbackPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"Customers_{DateTime.Now:yyyyMMdd_HHmmss}{extension}");
            return fallbackPath;
        }
        
        return null;
    }
}

public class CustomerViewModel
{
    public int CustomerID { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int CustomerType { get; set; }
    public string CustomerTypeText { get; set; } = string.Empty;
    public Color CustomerTypeColor { get; set; } = Colors.Blue;
}