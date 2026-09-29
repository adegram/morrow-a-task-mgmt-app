using Taskflow.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddSingleton<TaskStore>();

var app = builder.Build();
var store = app.Services.GetRequiredService<TaskStore>();
await store.InitializeAsync();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/");
}
app.UseStaticFiles();
app.UseRouting();
app.MapRazorPages();
app.Run();
