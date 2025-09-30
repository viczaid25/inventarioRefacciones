using Microsoft.EntityFrameworkCore;
using inventarioRefacciones.Data;
using inventarioRefacciones.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IInventarioStockService, InventarioStockService>();
builder.Services.AddScoped<ISurtidoService, SurtidoService>();



builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer")));

// Servicio para leer PO en Oracle
builder.Services.AddScoped<IPoOracleService>(sp =>
    new PoOracleService(builder.Configuration.GetConnectionString("OracleEBS")!));

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Inventario}/{action=Index}/{id?}");
app.Run();
