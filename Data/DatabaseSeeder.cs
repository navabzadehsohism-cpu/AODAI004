using AODAI004.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace AODAI004.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        // اگر دیتابیس وجود ندارد، بساز
        await context.Database.EnsureCreatedAsync();

        // بررسی آیا نقش‌ها وجود دارند
        if (!await context.Roles.AnyAsync())
        {
            var roles = new List<Role>
            {
                new Role { RoleName = "مدیر سیستم" },
                new Role { RoleName = "کاربر عادی" },
                new Role { RoleName = "انباردار" },
                new Role { RoleName = "حسابدار" },
                new Role { RoleName = "مدیر فروش" }
            };
            
            await context.Roles.AddRangeAsync(roles);
            await context.SaveChangesAsync();
        }

        // بررسی آیا کاربر ادمین وجود دارد
        if (!await context.Users.AnyAsync(u => u.Username == "admin"))
        {
            var adminUser = new User
            {
                Username = "admin",
                PasswordHash = HashPassword("Admin@123"),
                FullName = "مدیر سیستم",
                Email = "admin@aodai.com",
                Phone = "09121234567",
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            
            await context.Users.AddAsync(adminUser);
            await context.SaveChangesAsync();
            
            // اضافه کردن نقش مدیر سیستم به کاربر ادمین
            var adminRole = await context.Roles.FirstOrDefaultAsync(r => r.RoleName == "مدیر سیستم");
            if (adminRole != null)
            {
                var userRole = new UserRole
                {
                    UserID = adminUser.UserID,
                    RoleID = adminRole.RoleID
                };
                await context.UserRoles.AddAsync(userRole);
                await context.SaveChangesAsync();
            }
        }
    }

    private static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLower();
    }
}