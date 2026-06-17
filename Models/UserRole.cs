using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AODAI004.Models
{
    public class UserRole
    {
        [Key]
        public int UserRoleID { get; set; }

        [Required]
        public int UserID { get; set; }

        [Required]
        public int RoleID { get; set; }

        [JsonIgnore]
        public virtual User? User { get; set; }

        [JsonIgnore]
        public virtual Role? Role { get; set; }
    }
}