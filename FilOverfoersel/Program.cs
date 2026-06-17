using FilOverfoersel.Services;

var builder = WebApplication.CreateBuilder(args);

var uploadAppBaseUrl = builder.Configuration["UploadApp:BaseUrl"]
  ?? throw new InvalidOperationException("UploadApp:BaseUrl must be configured.");

builder.Services.AddHttpClient<SecureFileUploadClient>(client =>
{
  client.BaseAddress = new Uri(uploadAppBaseUrl);
});

builder.Services.AddSingleton<AesHandler>();
builder.Services.AddSingleton<AesGcmHandler>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
  app.UseExceptionHandler("/Home/Error");
  app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Transfer}/{action=Index}/{id?}")
  .WithStaticAssets();

app.Run();
