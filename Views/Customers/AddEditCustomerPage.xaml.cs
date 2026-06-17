using AODAI004.Data;
using AODAI004.Models;
using AODAI004.Services;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace AODAI004.Views.Customers;

public partial class AddEditCustomerPage : ContentPage
{
    private readonly AppDbContext _dbContext;
    private readonly User _currentUser;
    private readonly LogService _logService;
    private Customer? _editingCustomer;
    private bool _isIndividual = true;
    private readonly PersianCalendar _pc = new PersianCalendar();

    public AddEditCustomerPage(User currentUser, Customer? customer)
    {
        InitializeComponent();
        
        _currentUser = currentUser;
        _editingCustomer = customer;
        
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var connectionString = "Data Source=PC-AOD;Initial Catalog=AODAI004_DB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True";
        optionsBuilder.UseSqlServer(connectionString);
        _dbContext = new AppDbContext(optionsBuilder.Options);
        _logService = new LogService(_dbContext);
        
        if (_editingCustomer != null)
        {
            Title = "✏️ ویرایش مشتری";
            LoadCustomerData();
        }
        else
        {
            Title = "➕ مشتری جدید";
            SetIndividualMode(true);
        }
    }

    private void OnIndividualClicked(object sender, EventArgs e)
    {
        SetIndividualMode(true);
    }

    private void OnLegalClicked(object sender, EventArgs e)
    {
        SetIndividualMode(false);
    }

    private void SetIndividualMode(bool isIndividual)
    {
        _isIndividual = isIndividual;
        
        if (isIndividual)
        {
            IndividualButton.BackgroundColor = Colors.Green;
            LegalButton.BackgroundColor = Colors.Gray;
            SakaFrame.IsVisible = true;
            LegalFrame.IsVisible = false;
            RequestFrame.IsVisible = true;
            LawyerFrame.IsVisible = true;
            OtherFrame.IsVisible = true;
        }
        else
        {
            IndividualButton.BackgroundColor = Colors.Gray;
            LegalButton.BackgroundColor = Colors.Green;
            SakaFrame.IsVisible = false;
            LegalFrame.IsVisible = true;
            RequestFrame.IsVisible = false;
            LawyerFrame.IsVisible = false;
            OtherFrame.IsVisible = false;
        }
    }

    private DateTime? ConvertPersianToGregorian(string persianDate)
    {
        if (string.IsNullOrWhiteSpace(persianDate)) return null;
        
        try
        {
            var parts = persianDate.Split('/');
            if (parts.Length == 3)
            {
                int year = int.Parse(parts[0]);
                int month = int.Parse(parts[1]);
                int day = int.Parse(parts[2]);
                return _pc.ToDateTime(year, month, day, 0, 0, 0, 0);
            }
        }
        catch { }
        return null;
    }

    private string ConvertGregorianToPersian(DateTime? date)
    {
        if (!date.HasValue) return "";
        int year = _pc.GetYear(date.Value);
        int month = _pc.GetMonth(date.Value);
        int day = _pc.GetDayOfMonth(date.Value);
        return $"{year}/{month:00}/{day:00}";
    }

    private async void LoadCustomerData()
    {
        if (_editingCustomer == null) return;
        
        _editingCustomer = await _dbContext.Customers
            .FirstOrDefaultAsync(c => c.CustomerID == _editingCustomer.CustomerID);
        
        if (_editingCustomer == null) return;
        
        SetIndividualMode(_editingCustomer.CustomerType == 1);
        
        if (_editingCustomer.CustomerType == 1)
        {
            NationalCodeEntry.Text = _editingCustomer.NationalCode;
            SakaFullNameEntry.Text = _editingCustomer.SakaFullName;
            SakaPhoneEntry.Text = _editingCustomer.SakaPhone;
            SakaLandlineEntry.Text = _editingCustomer.SakaLandline;
            SakaEmailEntry.Text = _editingCustomer.SakaEmail;
            IdNumberEntry.Text = _editingCustomer.IdNumber;
            IssuePlaceEntry.Text = _editingCustomer.IssuePlace;
            FatherNameEntry.Text = _editingCustomer.FatherName;
            BirthDateEntry.Text = ConvertGregorianToPersian(_editingCustomer.BirthDate);
            SakaPostalCodeEntry.Text = _editingCustomer.SakaPostalCode;
            ProvinceEntry.Text = _editingCustomer.Province;
            CityEntry.Text = _editingCustomer.City;
            SakaAddressEditor.Text = _editingCustomer.SakaAddress;
            
            SpecialCasesEntry.Text = _editingCustomer.SpecialCases;
            VeteranPercentEntry.Text = _editingCustomer.VeteranPercent;
            DisabilityTypeEntry.Text = _editingCustomer.DisabilityType;
            SpecialDiseaseEntry.Text = _editingCustomer.SpecialDisease;
            IsSacredDefenderCheck.IsChecked = _editingCustomer.IsSacredDefender;
        }
        else
        {
            CompanyNameEntry.Text = _editingCustomer.CompanyName;
            EconomicCodeEntry.Text = _editingCustomer.EconomicCode;
            RegistrationNumberEntry.Text = _editingCustomer.RegistrationNumber;
            MobileEntry.Text = _editingCustomer.Mobile;
            LandlineEntry.Text = _editingCustomer.Landline;
            FaxNumberEntry.Text = _editingCustomer.FaxNumber;
            EmailEntry.Text = _editingCustomer.Email;
            CountryEntry.Text = _editingCustomer.Country;
            LegalAddressEditor.Text = _editingCustomer.Address;
        }
        
        RequestMobileEntry.Text = _editingCustomer.RequestMobile;
        RequestPhoneEntry.Text = _editingCustomer.RequestPhone;
        RequestPostalCodeEntry.Text = _editingCustomer.RequestPostalCode;
        RequestAddressEditor.Text = _editingCustomer.RequestAddress;
        DescriptionEditor.Text = _editingCustomer.Description;
        
        LawyerFullNameEntry.Text = _editingCustomer.LawyerFullName;
        LawyerPhoneEntry.Text = _editingCustomer.LawyerPhone;
        DocumentIdEntry.Text = _editingCustomer.DocumentId;
        VerificationCodeEntry.Text = _editingCustomer.VerificationCode;
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        try
        {
            Customer customer;
            
            if (_editingCustomer == null)
            {
                customer = new Customer();
                _dbContext.Customers.Add(customer);
            }
            else
            {
                customer = _editingCustomer;
            }
            
            customer.CustomerType = _isIndividual ? 1 : 2;
            
            if (_isIndividual)
            {
                string nationalCode = NationalCodeEntry.Text?.Trim();
                string fullName = SakaFullNameEntry.Text?.Trim();
                string birthDate = BirthDateEntry.Text?.Trim();
                
                if (string.IsNullOrEmpty(nationalCode))
                {
                    await DisplayAlert("خطا", "کد ملی الزامی است", "باشه");
                    return;
                }
                
                if (nationalCode.Length != 10)
                {
                    await DisplayAlert("خطا", "کد ملی باید 10 رقم باشد", "باشه");
                    return;
                }
                
                if (!nationalCode.All(char.IsDigit))
                {
                    await DisplayAlert("خطا", "کد ملی باید فقط شامل اعداد باشد", "باشه");
                    return;
                }
                
                if (string.IsNullOrEmpty(fullName))
                {
                    await DisplayAlert("خطا", "نام و نام خانوادگی الزامی است", "باشه");
                    return;
                }
                
                customer.NationalCode = nationalCode;
                customer.SakaFullName = fullName;
                customer.SakaPhone = SakaPhoneEntry.Text?.Trim();
                customer.SakaLandline = SakaLandlineEntry.Text?.Trim();
                customer.SakaEmail = SakaEmailEntry.Text?.Trim();
                customer.IdNumber = IdNumberEntry.Text?.Trim();
                customer.IssuePlace = IssuePlaceEntry.Text?.Trim();
                customer.FatherName = FatherNameEntry.Text?.Trim();
                customer.BirthDate = ConvertPersianToGregorian(birthDate);
                customer.SakaPostalCode = SakaPostalCodeEntry.Text?.Trim();
                customer.Province = ProvinceEntry.Text?.Trim();
                customer.City = CityEntry.Text?.Trim();
                customer.SakaAddress = SakaAddressEditor.Text?.Trim();
                
                customer.SpecialCases = SpecialCasesEntry.Text?.Trim();
                customer.VeteranPercent = VeteranPercentEntry.Text?.Trim();
                customer.DisabilityType = DisabilityTypeEntry.Text?.Trim();
                customer.SpecialDisease = SpecialDiseaseEntry.Text?.Trim();
                customer.IsSacredDefender = IsSacredDefenderCheck.IsChecked;
            }
            else
            {
                string companyName = CompanyNameEntry.Text?.Trim();
                string economicCode = EconomicCodeEntry.Text?.Trim();
                
                if (string.IsNullOrEmpty(companyName))
                {
                    await DisplayAlert("خطا", "نام شرکت الزامی است", "باشه");
                    return;
                }
                
                if (string.IsNullOrEmpty(economicCode))
                {
                    await DisplayAlert("خطا", "کد اقتصادی الزامی است", "باشه");
                    return;
                }
                
                customer.CompanyName = companyName;
                customer.EconomicCode = economicCode;
                customer.RegistrationNumber = RegistrationNumberEntry.Text?.Trim();
                customer.Mobile = MobileEntry.Text?.Trim();
                customer.Landline = LandlineEntry.Text?.Trim();
                customer.FaxNumber = FaxNumberEntry.Text?.Trim();
                customer.Email = EmailEntry.Text?.Trim();
                customer.Country = CountryEntry.Text?.Trim();
                customer.Address = LegalAddressEditor.Text?.Trim();
                
                customer.SpecialCases = null;
                customer.VeteranPercent = null;
                customer.DisabilityType = null;
                customer.SpecialDisease = null;
                customer.IsSacredDefender = false;
            }
            
            customer.RequestMobile = RequestMobileEntry.Text?.Trim();
            customer.RequestPhone = RequestPhoneEntry.Text?.Trim();
            customer.RequestPostalCode = RequestPostalCodeEntry.Text?.Trim();
            customer.RequestAddress = RequestAddressEditor.Text?.Trim();
            customer.Description = DescriptionEditor.Text?.Trim();
            
            customer.LawyerFullName = LawyerFullNameEntry.Text?.Trim();
            customer.LawyerPhone = LawyerPhoneEntry.Text?.Trim();
            customer.DocumentId = DocumentIdEntry.Text?.Trim();
            customer.VerificationCode = VerificationCodeEntry.Text?.Trim();
            
            if (_editingCustomer == null)
            {
                customer.CreatedBy = _currentUser.UserID;
                customer.CreatedDate = DateTime.Now;
            }
            else
            {
                customer.ModifiedBy = _currentUser.UserID;
                customer.ModifiedDate = DateTime.Now;
            }
            
            customer.IsActive = true;
            
            await _dbContext.SaveChangesAsync();
            
            await _logService.LogAsync(_currentUser.UserID, "Customer", 
                _editingCustomer == null ? $"ثبت مشتری جدید: {(_isIndividual ? SakaFullNameEntry.Text : CompanyNameEntry.Text)}" : $"ویرایش مشتری: {(_isIndividual ? SakaFullNameEntry.Text : CompanyNameEntry.Text)}");
            
            await DisplayAlert("موفق", "اطلاعات مشتری با موفقیت ذخیره شد", "باشه");
            
            if (_editingCustomer != null)
            {
                _editingCustomer = customer;
            }
            
            await Navigation.PopAsync();
        }
        catch (DbUpdateException ex)
        {
            if (ex.InnerException?.Message.Contains("UNIQUE") == true)
            {
                await DisplayAlert("خطا", "کد ملی / کد اقتصادی قبلاً در سیستم ثبت شده است", "باشه");
            }
            else
            {
                await DisplayAlert("خطا", $"خطا در ذخیره اطلاعات: {ex.Message}", "باشه");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("خطا", $"خطا در ذخیره اطلاعات: {ex.Message}", "باشه");
        }
    }
}