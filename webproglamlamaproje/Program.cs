using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.AspNetCore;
using System.Security.Claims;
using webproglamlamaproje.Data;
using webproglamlamaproje.Data.Migrations;
using webproglamlamaproje.MCP;
using webproglamlamaproje.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();


builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;

    if (builder.Environment.IsDevelopment())
    {
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 3;
        options.Password.RequiredUniqueChars = 1;
    }
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddControllersWithViews();

builder.Services.AddScoped<AsiTakipServisi>();

builder.Services.AddScoped<RandevuServisi>();

builder.Services.AddAuthentication()
    .AddBearerToken("McpBearer", options =>
    {
        options.BearerTokenExpiration =
            TimeSpan.FromMinutes(15);

        options.RefreshTokenExpiration =
            TimeSpan.FromMinutes(15);
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpMemberPolicy", policy =>
    {
        policy.AddAuthenticationSchemes("McpBearer");

        policy.RequireAuthenticatedUser();

        policy.RequireRole("Member");

        policy.RequireAssertion(async context =>
        {
            if (context.Resource is not HttpContext http)
            {
                return false;
            }

            var signInManager = http.RequestServices
                .GetRequiredService<SignInManager<IdentityUser>>();

            var userManager = http.RequestServices
                .GetRequiredService<UserManager<IdentityUser>>();

            var db = http.RequestServices
                .GetRequiredService<ApplicationDbContext>();

            var user = await signInManager
                .ValidateSecurityStampAsync(context.User);

            if (user == null)
            {
                return false;
            }

            if (!await userManager.IsInRoleAsync(
                user, "Member"))
            {
                return false;
            }

            if (await userManager.IsLockedOutAsync(user))
            {
                return false;
            }

            return await db.HayvanSahipleri
                .AnyAsync(h => h.UserId == user.Id);
        });
    });
});

builder.Services.AddMcpServer()
    .WithHttpTransport(options =>
    {
        options.SessionMode =
            HttpServerSessionMode.Stateless;
    })
    .WithToolsFromAssembly();


var app = builder.Build();



// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();

// Veteriner hesabının aktiflik kontrolü
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true &&
        context.User.IsInRole("Veteriner"))
    {
        var userId = context.User
            .FindFirst(ClaimTypes.NameIdentifier)?.Value;

        var db = context.RequestServices
            .GetRequiredService<ApplicationDbContext>();

        bool aktifVeteriner = await db.Veterinerler
            .AnyAsync(v =>
                v.UserId == userId &&
                v.AktifMi);

        if (!aktifVeteriner)
        {
            await context.SignOutAsync(
                IdentityConstants.ApplicationScheme);

            context.Response.StatusCode =
                StatusCodes.Status403Forbidden;

            await context.Response.WriteAsync(
                "Veteriner hesabiniz aktif degildir.");

            return;
        }
    }



    // Hayvan sahibi hesabının güvenlik kontrolü
    if (context.User.Identity?.IsAuthenticated == true &&
        context.User.IsInRole("Member"))
    {
        var memberDb = context.RequestServices
            .GetRequiredService<ApplicationDbContext>();

        var identityOptions = context.RequestServices
            .GetRequiredService<
                Microsoft.Extensions.Options.IOptions<IdentityOptions>>()
            .Value;

        var memberUserId = context.User
            .FindFirst(identityOptions.ClaimsIdentity.UserIdClaimType)
            ?.Value;

        var oturumDamgasi = context.User
            .FindFirst(identityOptions.ClaimsIdentity.SecurityStampClaimType)
            ?.Value;

        var hesap = await memberDb.Users
            .AsNoTracking()
            .Where(u => u.Id == memberUserId)
            .Select(u => new
            {
                u.LockoutEnabled,
                u.LockoutEnd,
                u.SecurityStamp,

                MemberMi = memberDb.UserRoles.Any(ur =>
                    ur.UserId == u.Id &&
                    memberDb.Roles.Any(r =>
                        r.Id == ur.RoleId &&
                        r.NormalizedName == "MEMBER"))
            })
            .FirstOrDefaultAsync();

        bool hesapKilitli =
            hesap != null &&
            hesap.LockoutEnabled &&
            hesap.LockoutEnd.HasValue &&
            hesap.LockoutEnd.Value > DateTimeOffset.UtcNow;

        bool oturumGecersiz =
            hesap == null ||
            !hesap.MemberMi ||
            string.IsNullOrEmpty(oturumDamgasi) ||
            oturumDamgasi != hesap.SecurityStamp;

        if (hesapKilitli || oturumGecersiz)
        {
            await context.SignOutAsync(
                IdentityConstants.ApplicationScheme);

            context.Response.StatusCode =
                StatusCodes.Status403Forbidden;

            await context.Response.WriteAsync(
                "Oturumunuz gecersiz veya hesabiniz kilitli. " +
                "Lutfen tekrar giris yapiniz.");

            return;
        }
    }



    await next(context);
});

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    await DbInitializer.InitializeAsync(
        scope.ServiceProvider);
}

app.MapControllers();

app.MapMcp("/mcp")
    .RequireAuthorization("McpMemberPolicy");

app.Run();
