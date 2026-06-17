using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AODAI004.Models;

public class Customer
{
    [Key]
    public int CustomerID { get; set; }

    public int CustomerType { get; set; } // 1=حقیقی, 2=حقوقی

    // ========== بخش سخا ==========
    [MaxLength(100)]
    public string? SakaFullName { get; set; }

    [MaxLength(10)]
    public string? NationalCode { get; set; }

    [MaxLength(11)]
    public string? SakaPhone { get; set; }

    [MaxLength(11)]
    public string? SakaLandline { get; set; } // شماره ثابت سخا

    [MaxLength(100)]
    public string? SakaEmail { get; set; } // ایمیل

    [MaxLength(20)]
    public string? IdNumber { get; set; }

    [MaxLength(50)]
    public string? IssuePlace { get; set; }

    [MaxLength(50)]
    public string? FatherName { get; set; }

    public DateTime? BirthDate { get; set; }

    [MaxLength(10)]
    public string? SakaPostalCode { get; set; }

    [MaxLength(50)]
    public string? Province { get; set; }

    [MaxLength(50)]
    public string? City { get; set; }

    [MaxLength(500)]
    public string? SakaAddress { get; set; }

    // ========== بخش فرم درخواست ==========
    [MaxLength(11)]
    public string? RequestMobile { get; set; }

    [MaxLength(11)]
    public string? RequestPhone { get; set; }

    [MaxLength(10)]
    public string? RequestPostalCode { get; set; }

    [MaxLength(500)]
    public string? RequestAddress { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    // ========== بخش وکیل ==========
    [MaxLength(100)]
    public string? LawyerFullName { get; set; }

    [MaxLength(11)]
    public string? LawyerPhone { get; set; }

    [MaxLength(50)]
    public string? DocumentId { get; set; }

    [MaxLength(50)]
    public string? VerificationCode { get; set; }

    // ========== بخش سایر ==========
    [MaxLength(1000)]
    public string? SpecialCases { get; set; } // موارد خاص

    [MaxLength(20)]
    public string? VeteranPercent { get; set; } // درصد جانبازی

    [MaxLength(100)]
    public string? DisabilityType { get; set; } // نوع معلولیت

    [MaxLength(200)]
    public string? SpecialDisease { get; set; } // بیماری خاص

    public bool IsSacredDefender { get; set; } // ایثارگر

// ========== بخش حقوقی ==========
[MaxLength(100)]
public string? CompanyName { get; set; }

[MaxLength(12)]
public string? EconomicCode { get; set; }

[MaxLength(20)]
public string? RegistrationNumber { get; set; }

[MaxLength(11)]
public string? Mobile { get; set; }      // شماره همراه

[MaxLength(11)]
public string? Landline { get; set; }    // شماره ثابت

[MaxLength(11)]
public string? FaxNumber { get; set; }   // شماره فکس

[MaxLength(100)]
public string? Email { get; set; }       // ایمیل

[MaxLength(50)]
public string? Country { get; set; }     // کشور

[MaxLength(500)]
public string? Address { get; set; }     // آدرس

    // ========== فیلدهای مدیریتی ==========
    public int CreatedBy { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public int? ModifiedBy { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public bool IsActive { get; set; } = true;

    [ForeignKey("CreatedBy")]
    public virtual User? Creator { get; set; }

    [ForeignKey("ModifiedBy")]
    public virtual User? Modifier { get; set; }
}