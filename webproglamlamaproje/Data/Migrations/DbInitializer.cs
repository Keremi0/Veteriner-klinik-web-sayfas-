using Microsoft.AspNetCore.Identity;

namespace webproglamlamaproje.Data.Migrations
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(
            IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = serviceProvider
                .GetRequiredService<UserManager<IdentityUser>>();

            var configuration = serviceProvider
                .GetRequiredService<IConfiguration>();

            var environment = serviceProvider
                .GetRequiredService<IWebHostEnvironment>();

            // 1. Kullanıcı rollerini oluştur
            string[] roles = { "Admin", "Veteriner", "Member" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    if (!result.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"Rol oluşturulamadı: {role}");
                    }
                }
            }

            // 2. Varsayılan Admin hesabını yalnızca
            // geliştirme ortamında oluştur
            if (!environment.IsDevelopment())
                return;

            string adminEmail =
                configuration["AdminSettings:Email"]
                ?? throw new InvalidOperationException(
                    "Admin e-postası tanımlanmamış.");

            string adminPassword =
                configuration["AdminSettings:Password"]
                ?? throw new InvalidOperationException(
                    "Admin şifresi tanımlanmamış.");

            var adminUser =
                await userManager.FindByEmailAsync(adminEmail);

            if (adminUser == null)
            {
                adminUser = new IdentityUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(
                    adminUser, adminPassword);

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        string.Join(", ",
                            result.Errors.Select(e => e.Description)));
                }
            }

            // 3. Admin rolünü kullanıcıya ata
            if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
            {
                var result = await userManager.AddToRoleAsync(
                    adminUser, "Admin");

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Admin rolü atanamadı.");
                }
            }
        }
    }
}
