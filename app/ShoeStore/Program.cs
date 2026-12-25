using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Npgsql;
using ShoeStore.Data;

var builder = WebApplication.CreateBuilder(args);

var connection = builder.Configuration.GetConnectionString("Default")!;
builder.Services.AddSingleton(NpgsqlDataSource.Create(connection));
builder.Services.AddSingleton<Db>();
builder.Services.AddSingleton<Store>();
builder.Services.AddSingleton<PasswordHasher<string>>();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o => { o.LoginPath = "/Login"; o.AccessDeniedPath = "/Status/403"; });
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("Staff", p => p.RequireRole("admin", "manager"));
    o.AddPolicy("Admin", p => p.RequireRole("admin"));
    o.AddPolicy("Customer", p => p.RequireRole("customer"));
});
builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizePage("/Cart", "Customer");
    o.Conventions.AuthorizePage("/MyOrders", "Customer");
    o.Conventions.AuthorizePage("/Admin/Orders", "Staff");
    o.Conventions.AuthorizePage("/Admin/Order", "Staff");
    o.Conventions.AuthorizePage("/Admin/Products", "Admin");
    o.Conventions.AuthorizePage("/Admin/Product", "Admin");
});
builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

var app = builder.Build();

app.UseExceptionHandler("/Error");
app.UseStatusCodePagesWithReExecute("/Status/{0}");
app.UseRequestLocalization("ru-RU");
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

SeedUsers(app);
app.Run();

static void SeedUsers(WebApplication app)
{
    try
    {
        var db = app.Services.GetRequiredService<Db>();
        var hasher = app.Services.GetRequiredService<PasswordHasher<string>>();
        foreach (var (login, password, role) in new[] { ("admin", "Admin123!", "admin"), ("manager", "Manager123!", "manager") })
            db.Execute("INSERT INTO users (login, password_hash, role) VALUES ($1, $2, $3) ON CONFLICT (login) DO NOTHING",
                login, hasher.HashPassword(login, password), role);
        db.Execute("""
            INSERT INTO users (login, password_hash, role, customer_id)
            SELECT 'client', $1, 'customer', id FROM customers WHERE full_name = 'Орлова Мария'
            ON CONFLICT DO NOTHING
            """, hasher.HashPassword("client", "Client123!"));
    }
    catch (NpgsqlException e)
    {
        app.Logger.LogError(e, "Нет связи с базой данных при запуске");
    }
}
