
var builder = WebApplication.CreateBuilder(args);

// Đăng ký Controllers
builder.Services.AddControllers();

// Đăng ký FileStorageService
builder.Services.AddScoped<FileApi.Services.FileStorageService>();

// Đăng ký OpenAPI
builder.Services.AddOpenApi();

var app = builder.Build();

// Cấu hình OpenAPI
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Ánh xạ API Controllers
app.MapControllers();

app.Run();
