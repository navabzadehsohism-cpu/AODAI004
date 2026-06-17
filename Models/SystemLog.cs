using System.ComponentModel.DataAnnotations;

namespace AODAI004.Models;

public class SystemLog
{
    [Key]
    public long LogID { get; set; }

    public DateTime LogDate { get; set; } = DateTime.Now;

    public int? UserID { get; set; }

    [MaxLength(50)]
    public string? ActionType { get; set; }

    [MaxLength(500)]
    public string? Action { get; set; }

    [MaxLength(50)]
    public string? IPAddress { get; set; }

    [MaxLength(50)]
    public string? UserAgent { get; set; }

    public virtual User? User { get; set; }
}