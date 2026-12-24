
using System.Diagnostics;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using VehicleDocuments.Api.Data;
using VehicleDocuments.Api.Services;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5135");



builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

builder.Services.AddControllers()
    .AddJsonOptions(o =>
        o.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter()
        )
    );


builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(
        "Data Source=C:\\Dev\\VehicleDocumentsManager\\Backend\\VehicleDocuments.Api\\vehicules.db"
    )
);



builder.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme
)
.AddJwtBearer(options =>
{
    options.MapInboundClaims = false;

    options.TokenValidationParameters =
        new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = builder.Configuration["Jwt:Issuer"],

            ValidAudience = builder.Configuration["Jwt:Audience"],

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    builder.Configuration["Jwt:Key"]!
                )
            )
        };
});

// ==========================================
// 4. AUTORISATION
// ==========================================

builder.Services.AddAuthorization();

// ==========================================
// 5. SERVICE EMAIL ET RAPPELS
// ==========================================

builder.Services.Configure<SmtpSettings>(
    builder.Configuration.GetSection("Smtp")
);

builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.AddHostedService<RappelService>();



builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod()
    );
});



var app = builder.Build();



using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    db.Database.EnsureCreated();
}


app.MapOpenApi();

app.UseSwagger();
app.UseSwaggerUI();


var frontend = new PhysicalFileProvider(
    @"C:\Dev\VehicleDocumentsManager\Frontend_Web"
);

app.UseDefaultFiles(
    new DefaultFilesOptions
    {
        FileProvider = frontend
    }
);

app.UseStaticFiles(
    new StaticFileOptions
    {
        FileProvider = frontend
    }
);


app.UseCors("Frontend");

app.UseAuthentication();

app.UseAuthorization();



app.MapControllers();



app.Lifetime.ApplicationStarted.Register(() =>
{
    var url = app.Urls.FirstOrDefault()
        ?? "http://localhost:5000";

    try
    {
        Process.Start(
            new ProcessStartInfo(url)
            {
                UseShellExecute = true
            }
        );
    }
    catch
    {
        // Le navigateur ne peut pas être ouvert.
    }
});

// ==========================================
// 14. DEMARRAGE
// ==========================================

app.Run();
