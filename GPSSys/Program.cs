var builder = WebApplication.CreateBuilder(args);

// ADD THIS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});

// ADD THIS BLOCK
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.ListenAnyIP(7014); // allow LAN access
    //serverOptions.ListenAnyIP(7015, listenOptions => listenOptions.UseHttps()); // HTTPS
});


builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

Console.WriteLine("CONTENT ROOT: " + builder.Environment.ContentRootPath);
Console.WriteLine("WEB ROOT: " + builder.Environment.WebRootPath);


var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("AllowAll");

app.MapControllers();

app.Run();