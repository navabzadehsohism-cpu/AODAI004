using System.ComponentModel.DataAnnotations;

namespace AODAI004.Models;

public class CustomerDynamicColumn
{
    [Key]
    public int ColumnID { get; set; }

    [Required]
    [MaxLength(100)]
    public string ColumnName { get; set; } = string.Empty; // نام ستون

    [Required]
    [MaxLength(20)]
    public string ColumnType { get; set; } = "Text"; // Text, Number, Date, Boolean, Dropdown

    public bool IsRequired { get; set; } = false;

    [MaxLength(500)]
    public string? DefaultValue { get; set; }

    [MaxLength(500)]
    public string? Options { get; set; } // برای Dropdown: گزینه1|گزینه2|گزینه3

    public int DisplayOrder { get; set; } = 0;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.Now;
}