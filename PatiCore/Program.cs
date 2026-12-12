using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PatiCore.Data;
using PatiCore.Models.Entities;
using PatiCore.Services;
using Microsoft.AspNetCore.Authentication;
using PatiCore.Mcp;
using PatiCore.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Bağlantı dizesi 'DefaultConnection' bulunamadı.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // admin şifresi 'sau' olacağı için kuralları gevşettim
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 3;

    options.User.RequireUniqueEmail = true;

    // 5 yanlış şifrede hesap 5 dk kilitleniyor
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddErrorDescriber<TurkishIdentityErrorDescriber>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddScoped<IPatiCoreService, PatiCoreService>();

builder.Services.AddHttpContextAccessor();

builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpBearerAuthenticationHandler>(
        McpBearerAuthenticationHandler.SchemeName, null);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpPolicy", policy =>
    {
        // sadece token ile girilsin, yoksa 401 dönsün
        policy.AddAuthenticationSchemes(McpBearerAuthenticationHandler.SchemeName);
        policy.RequireAuthenticatedUser();
    });
});

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

builder.Services.AddControllersWithViews(options =>
{
    options.ModelBinderProviders.Insert(0, new DecimalModelBinderProvider());

    // varsayılan hata mesajları İngilizce
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    messages.SetValueIsInvalidAccessor(value => string.IsNullOrEmpty(value) ? "Bu alan zorunludur." : $"'{value}' geçerli bir değer değil.");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"'{value}' değeri {field} alanı için geçerli değil.");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"'{value}' geçerli bir değer değil.");
    messages.SetUnknownValueIsInvalidAccessor(field => $"{field} alanı için geçersiz değer.");
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Geçersiz değer.");
    messages.SetValueMustBeANumberAccessor(field => $"{field} alanı bir sayı olmalıdır.");
    messages.SetNonPropertyValueMustBeANumberAccessor(() => "Bu alan bir sayı olmalıdır.");
    messages.SetMissingBindRequiredValueAccessor(field => $"{field} alanı zorunludur.");
    messages.SetMissingKeyOrValueAccessor(() => "Bu alan zorunludur.");
    messages.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
});

var trCulture = new System.Globalization.CultureInfo("tr-TR");
trCulture.NumberFormat.NumberDecimalSeparator = ".";
trCulture.NumberFormat.CurrencyDecimalSeparator = ".";
// ikisi de nokta olunca 3.500.00 gibi görünüyordu
trCulture.NumberFormat.NumberGroupSeparator = ",";
trCulture.NumberFormat.CurrencyGroupSeparator = ",";
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = trCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = trCulture;

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// sırası önemli, önce authentication
app.UseAuthentication();
app.UseAuthorization();

app.MapMcp("/mcp").RequireAuthorization("McpPolicy");

// sonradan yüklenen fotoğraflar bu olmadan yayında açılmıyor
app.UseStaticFiles();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// roller, admin ve örnek veriler
await DbInitializer.InitializeAsync(app.Services);

app.Run();
