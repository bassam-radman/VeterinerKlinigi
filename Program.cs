using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;
using ModelContextProtocol.AspNetCore;
using System.Globalization;
using Microsoft.AspNetCore.Localization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(
    options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    // Oturumun en fazla 15 dakika geçerli olması
    options.ExpireTimeSpan = TimeSpan.FromMinutes(15);

    // Kullanıcı işlem yapsa bile süre uzatılmasın
    options.SlidingExpiration = false;

    // JavaScript giriş çerezini okuyamasın
    options.Cookie.HttpOnly = true;

    options.Cookie.SameSite = SameSiteMode.Lax;

    // Yayın ortamında HTTPS zorunlu
    options.Cookie.SecurePolicy =
        builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});


builder.Services.AddControllersWithViews();

builder.Services.AddScoped<RandevuService>();

builder.Services.AddScoped<AsiTakvimiService>();


builder.Services.AddMcpServer()

.WithHttpTransport(options =>
{
    options.SessionMode =
        HttpServerSessionMode.Stateless;
})

    .AddAuthorizationFilters()
    .WithToolsFromAssembly();

var app = builder.Build();

var turkce = new CultureInfo("tr-TR");

var yerellestirmeAyarlari = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = new[] { turkce },
    SupportedUICultures = new[] { turkce }
};

app.UseRequestLocalization(yerellestirmeAyarlari);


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
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/mcp"))
    {
        string origin =
            context.Request.Headers.Origin.ToString();

        // Tarayicidan gelen Origin degerini kontrol et.
        if (!string.IsNullOrWhiteSpace(origin) &&
            !string.Equals(
                origin,
                "http://localhost:5300",
                StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode =
                StatusCodes.Status403Forbidden;

            await context.Response.WriteAsync(
                "MCP: Bu kaynaktan erisim yasak.");

            return;
        }
    }

    await next();
});
app.UseAuthentication();
app.UseAuthorization();




app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")


    .WithStaticAssets();
app.MapControllers();
app.MapMcp("/mcp").RequireAuthorization();


app.MapRazorPages()
   .WithStaticAssets();


await VeterinerKlinigi.Data.RolOlusturucu
    .RolleriOlusturAsync(app.Services);

await VeterinerKlinigi.Data.AdminOlusturucu
    .AdminiOlusturAsync(app.Services);



app.Run();



