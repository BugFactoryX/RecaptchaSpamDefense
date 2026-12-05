using RecaptchaSpamDefense.AspNetCore.Mvc.Composition;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddRecaptchaSpamDefenseMvc(builder.Configuration);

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
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

public partial class Program { }
