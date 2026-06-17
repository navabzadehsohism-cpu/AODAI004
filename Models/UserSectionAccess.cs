using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AODAI004.Models;

[Table("UserSectionAccesses")]
public class UserSectionAccess
{
    [Key]
    public int Id { get; set; }

    public int UserID { get; set; }

    [MaxLength(50)]
    public string SectionName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string AccessLevel { get; set; } = string.Empty;

    public DateTime CreatedDate { get; set; } = DateTime.Now;

    [ForeignKey("UserID")]
    public virtual User? User { get; set; }
}