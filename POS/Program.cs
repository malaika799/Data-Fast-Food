// Program.cs  –  MULTI-TENANT, SLUG-ONLY ROUTING, READY-TO-PASTE
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using POS.Services;

var builder = WebApplication.CreateBuilder(args);

/* ── 1. MVC & RAZOR PAGES (slug routes for Identity) ───────────────────── */
builder.Services.AddControllersWithViews();

builder.Services.AddRazorPages()
  .AddRazorPagesOptions(o =>
  {
      var add = o.Conventions.AddAreaPageRoute;
      add("Identity", "/Account/Login", "{slug}/Identity/Account/Login");
      add("Identity", "/Account/Register", "{slug}/Identity/Account/Register");
      add("Identity", "/Account/AccessDenied", "{slug}/Identity/Account/AccessDenied");
      add("Identity", "/Account/RegisterList", "{slug}/Identity/Account/RegisterList");
  });

/* ── 2. MASTER DB ───────────────────────────────────────────────────────── */
builder.Services.AddDbContext<MasterDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("MasterDb")));

/* ── 3. TENANT DB  (dynamic per request) ────────────────────────────────── */
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantProvider, HttpContextTenantProvider>();

builder.Services.AddDbContext<ApplicationDbContext>((sp, opt) =>
{
    var tp = sp.GetRequiredService<ITenantProvider>();
    var conn = tp.Current?.ConnectionString
               ?? builder.Configuration.GetConnectionString("DefaultConnection");
    opt.UseSqlServer(conn);
});

/* ── 4. EMAIL (SMTP) ────────────────────────────────────────────────────── */
builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection("SmtpSettings"));
builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();

/* ── 5. IDENTITY ────────────────────────────────────────────────────────── */
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
       .AddEntityFrameworkStores<ApplicationDbContext>()
       .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.Events.OnRedirectToLogin = ctx =>
    {
        var slug = ctx.Request.RouteValues["slug"]?.ToString();
        var login = $"/{slug}/Identity/Account/Login";
        var ret = Uri.EscapeDataString(ctx.Request.Path + ctx.Request.QueryString);
        ctx.Response.Redirect($"{login}?ReturnUrl={ret}");
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        var slug = ctx.Request.RouteValues["slug"]?.ToString();
        ctx.Response.Redirect($"/{slug}/Identity/Account/AccessDenied");
        return Task.CompletedTask;
    };
});

/* ── 6. SESSION & CACHE ─────────────────────────────────────────────────── */
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromMinutes(30);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
});
builder.Services.AddMemoryCache();

/* ── 7. CUSTOM SERVICES (unchanged) ─────────────────────────────────────── */
builder.Services.AddScoped<IDefaultSettingService, DefaultSettingService>();
builder.Services.AddScoped<DropdownService>();
builder.Services.AddScoped<IRolePermissionService, RolePermissionService>();
builder.Services.AddLogging();

/* ── 8. POLICIES (unchanged) ────────────────────────────────────────────── */
builder.Services.AddAuthorization(opts =>
{
    string[] p = {
      "CanViewDashboard","CanViewSales","CanViewPOS","CanViewSaleReturn","CanViewQuotation",
      "CanViewDeliveryNote","CanViewProducts","CanViewCategories","CanViewBrands","CanViewUnits",
      "CanViewBarcode","CanViewPurchases","CanViewPurchaseReturn","CanViewStockAdjustment",
      "CanViewStockTransfer","CanViewExpenses","CanViewExpCategory","CanViewCustomers",
      "CanViewSuppliers","CanViewUsers","CanViewRole","CanViewStockSummary","CanViewWarehouseSummary",
      "CanViewStoreSummary","CanViewLowStock","CanViewStockMovement","CanViewSaleReport",
      "CanViewTopSelling","CanViewTopSellingCategory","CanViewTopSellingBrands",
      "CanViewSaleReturnReport","CanViewCustomerAccount","CanViewPurchaseReport",
      "CanViewPurchaseReturnReport","CanViewSupplierAccount","CanViewProfitLoss",
      "CanViewExpenseReport","CanViewAccountSummary","CanViewStore","CanViewWarehouse",
      "CanViewCurrency","CanViewBankAccounts","CanViewDefaultSetting","CanViewRestaurantTables", "CanViewEmployees"
    };
    foreach (var name in p)
        opts.AddPolicy(name, p => p.RequireClaim("Permission", name));
});
builder.Services.AddMvc(o => o.Filters.Add(new AuthorizeFilter()));

/* ── 9. BUILD & SEED ROOT ADMIN ─────────────────────────────────────────── */
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var rm = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    await SeedRootAdmin(um, rm);
}

/* ── 10. PIPELINE & SINGLE SLUG ROUTE ───────────────────────────────────── */
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

/* ONLY ONE ROUTE →  /{slug}/{controller}/{action}/{id?} */
app.MapControllerRoute(
    name: "tenant-only",
    pattern: "{slug}/{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();
app.Run();

/* ── 11. SEED ROOT ADMIN ───────────────────────────────────────────────── */
static async Task SeedRootAdmin(UserManager<ApplicationUser> userMgr,
                                RoleManager<IdentityRole> roleMgr)
{
    const string role = "Admin";
    const string email = "admin@dynsof.com";
    const string pass = "Password@45";

    if (!await roleMgr.RoleExistsAsync(role))
        await roleMgr.CreateAsync(new IdentityRole(role));

    var user = await userMgr.FindByEmailAsync(email);
    if (user != null) return;

    user = new ApplicationUser
    {
        UserName = email,
        Email = email,
        EmailConfirmed = true,
        FirstName = "System",
        LastName = "Administrator",
        MobileNumber = "03001234567",
        ImageUrl = "~/images/users/default.jpg",

        // Required Guarantor Fields
        GuarantorName = "Admin Guarantor",
        GuarantorPhoneNumber = "03001234568",
        GuarantorAddress = "Default Admin Address",
        GuarantorIDCARD = "12345-1234567-1",
        IDCardUrl = "~/images/products/default.jpg"
    };

    if ((await userMgr.CreateAsync(user, pass)).Succeeded)
        await userMgr.AddToRoleAsync(user, role);
}
