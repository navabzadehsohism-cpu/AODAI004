using System.ComponentModel.DataAnnotations;

namespace AODAI004.Models
{
    public class Role
    {
        [Key]
        public int RoleID { get; set; }

        [Required]
        [MaxLength(50)]
        public string RoleName { get; set; } = string.Empty;

        public virtual ICollection<UserRole> Roles { get; set; } = new List<UserRole>();
    }
}