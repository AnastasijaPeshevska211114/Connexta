using Connexta.Data.Helpers.Constants;
using Connexta.Data.Models;
using Microsoft.AspNetCore.Identity;
using System.Linq;
using System.Threading.Tasks;

namespace Connexta.Data.Helpers
{
    public static class DbInitializer
    {
        public static async Task SeedUsersAndRolesAsync(
            UserManager<User> userManager,
            RoleManager<IdentityRole<int>> roleManager)
        {
            // Seed Roles
            foreach (var roleName in AppRoles.All) // e.g. { "Admin", "User" }
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole<int>(roleName));
                }
            }

            // Default password for all seeded users
            var defaultPassword = "Coding@1234?";

            // Seed Normal User
            var userEmail = "anastasija@peshevska.com";
            var user = await userManager.FindByEmailAsync(userEmail);

            if (user == null)
            {
                user = new User
                {
                    UserName = "anastasija.peshevska",
                    Email = userEmail,
                    FullName = "Anastasija Peshevska",
                    ProfilePictureUrl = "https://i.imgur.com/hyPNuuF.jpeg",
                    EmailConfirmed = true
                };

                await userManager.CreateAsync(user, defaultPassword);
            }

            if (!await userManager.IsInRoleAsync(user, AppRoles.User))
            {
                await userManager.AddToRoleAsync(user, AppRoles.User);
            }

            //  Seed Admin User
            var adminEmail = "admin@peshevska.com";
            var admin = await userManager.FindByEmailAsync(adminEmail);

            if (admin == null)
            {
                admin = new User
                {
                    UserName = "admin.admin",
                    Email = adminEmail,
                    FullName = "Anastasija Admin",
                    ProfilePictureUrl = "https://i.imgur.com/hyPNuuF.jpeg",
                    EmailConfirmed = true
                };

                await userManager.CreateAsync(admin, defaultPassword);
            }

            if (!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
            {
                await userManager.AddToRoleAsync(admin, AppRoles.Admin);
            }


        }

        public static async Task SeedAsync(AppDbContext appDbContext)
        {
            // Optional: 
        }
    }
}
