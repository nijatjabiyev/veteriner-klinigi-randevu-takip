using VeterinerKlinigi.Web.Mcp;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Services;
using VeterinerKlinigi.Web.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<RandevuService>();
builder.Services.AddScoped<AsiService>();

// MCP sunucusu ve klinik araçları
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<KlinikAraclari>();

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
app.UseAuthorization();

app.MapStaticAssets();

// MCP araçlarına yalnızca üye rolündeki kullanıcılar erişebilir.
app.MapMcp("/mcp")
    .RequireAuthorization(policy => policy.RequireRole("Üye"));

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();
using (var scope = app.Services.CreateScope())
{
    var rolYoneticisi = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    string[] roller = { "Admin", "Veteriner", "Üye" };

    foreach (string rolAdi in roller)
    {
        if (await rolYoneticisi.RoleExistsAsync(rolAdi))
            continue;

        var sonuc = await rolYoneticisi.CreateAsync(new IdentityRole(rolAdi));

        if (!sonuc.Succeeded)
        {
            var hatalar = string.Join(", ", sonuc.Errors.Select(hata => hata.Description));
            throw new InvalidOperationException($"{rolAdi} rolü oluşturulamadı: {hatalar}");
        }

        Console.WriteLine($"Rol oluşturuldu: {rolAdi}");
    }
}
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var kullaniciYoneticisi = scope.ServiceProvider
        .GetRequiredService<UserManager<IdentityUser>>();

    var eposta = app.Configuration["Admin:Email"];
    var parola = app.Configuration["Admin:Password"];

    if (!string.IsNullOrWhiteSpace(eposta) && !string.IsNullOrWhiteSpace(parola))
    {
        var admin = await kullaniciYoneticisi.FindByEmailAsync(eposta);

        if (admin == null)
        {
            admin = new IdentityUser
            {
                UserName = eposta,
                Email = eposta,
                EmailConfirmed = true
            };

            // Ödevde belirtilen kısa parolayı yalnızca bu yerel hesap için hazırla.
            admin.PasswordHash = kullaniciYoneticisi.PasswordHasher
                .HashPassword(admin, parola);

            var hesapSonucu = await kullaniciYoneticisi.CreateAsync(admin);
            if (!hesapSonucu.Succeeded)
            {
                var hatalar = string.Join(", ", hesapSonucu.Errors.Select(h => h.Description));
                throw new InvalidOperationException($"Admin hesabı oluşturulamadı: {hatalar}");
            }

            var rolSonucu = await kullaniciYoneticisi.AddToRoleAsync(admin, "Admin");
            if (!rolSonucu.Succeeded)
            {
                var hatalar = string.Join(", ", rolSonucu.Errors.Select(h => h.Description));
                throw new InvalidOperationException($"Admin rolü atanamadı: {hatalar}");
            }

            Console.WriteLine("Admin hesabı oluşturuldu ve Admin rolü atandı.");
        }
        else if (!await kullaniciYoneticisi.IsInRoleAsync(admin, "Admin"))
        {
            throw new InvalidOperationException(
                "Admin için belirlenen e-posta zaten kullanımda. Hesabın rolünü kontrol edin.");
        }
    }
}

if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("OrnekVeri"))
{
    using var kapsam = app.Services.CreateScope();
    await OrnekVeriler.YukleAsync(
        kapsam.ServiceProvider.GetRequiredService<ApplicationDbContext>(),
        kapsam.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>(),
        app.Configuration["OrnekParola"]);
}

app.Run();
