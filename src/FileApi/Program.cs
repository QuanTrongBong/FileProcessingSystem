var builder = WebApplication.CreateBuilder(args);

// 1. Đăng ký Controllers
builder.Services.AddControllers();

// 2. Đăng ký FileStorageService
builder.Services.AddScoped<FileApi.Services.FileStorageService>();

// 3. Đăng ký FileMetadataService
builder.Services.AddScoped<FileApi.Services.FileMetadataService>();

// 4. Đăng ký IFileMetadataStore
builder.Services.AddScoped<Shared.IFileMetadataStore>(
    provider => provider.GetRequiredService<FileApi.Services.FileMetadataService>()
);

// 5. Đăng ký hàng đợi xử lý file
builder.Services.AddSingleton<ProcessingWorker.FileProcessingQueue>();

// 6. Đăng ký Background Worker
builder.Services.AddHostedService<ProcessingWorker.Worker>();

// 7. Đăng ký OpenAPI
builder.Services.AddOpenApi();

var app = builder.Build();

// 8. Cấu hình OpenAPI
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// 9. Ánh xạ API Controllers
app.MapControllers();

app.Run();