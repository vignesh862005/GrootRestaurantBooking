
using Microsoft.EntityFrameworkCore;
using GrootRestaurant.API.Data;
using GrootRestaurant.API.Middleware;
using GrootRestaurant.API.Auth;
using Serilog;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace GrootRestaurant.API
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // 1. Serilog Configuration
            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(builder.Configuration)
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .CreateLogger();

            builder.Host.UseSerilog();

            // 2. SQL Server Database Connection
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString(
                        "DefaultConnection"
                    )
                )
            );

            // 3. ASP.NET Identity Configuration
            builder.Services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager();

            // 4. JWT Authentication Configuration
            var jwtKey = builder.Configuration["Jwt:Key"]
                ?? throw new InvalidOperationException(
                    "Jwt:Key is not configured."
                );

            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme =
                    JwtBearerDefaults.AuthenticationScheme;

                options.DefaultChallengeScheme =
                    JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters =
                    new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,

                        ValidIssuer =
                            builder.Configuration["Jwt:Issuer"],

                        ValidAudience =
                            builder.Configuration["Jwt:Audience"],

                        IssuerSigningKey =
                            new SymmetricSecurityKey(
                                Encoding.UTF8.GetBytes(jwtKey)
                            )
                    };
            });

            // 5. Authorization
            builder.Services.AddAuthorization();

            // 6. CORS Configuration for Angular
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AngularPolicy", policy =>
                {
                    policy
                        .WithOrigins("http://localhost:4200")
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                });
            });

            // 7. Controllers Configuration
            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.ReferenceHandler =
                        System.Text.Json.Serialization.ReferenceHandler
                            .IgnoreCycles;
                });

            // 8. Swagger and OpenAPI
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
            builder.Services.AddOpenApi();

            // 9. Build Application
            var app = builder.Build();

            // 10. Test SQL Server Connection
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                try
                {
                    bool connected =
                        await db.Database.CanConnectAsync();

                    if (connected)
                    {
                        Console.WriteLine(
                            "SQL SERVER CONNECTED SUCCESSFULLY!"
                        );
                    }
                    else
                    {
                        Console.WriteLine(
                            "SQL SERVER CONNECTION FAILED!"
                        );
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(
                        ex,
                        "Database connection failed"
                    );

                    Console.WriteLine(
                        "DATABASE ERROR: " + ex.Message
                    );

                    throw;
                }
            }

            // 11. Seed Identity Data
            await IdentityDataSeeder.SeedAsync(app.Services);

            // 12. Global Exception Handling
            app.UseSerilogRequestLogging();

            app.UseMiddleware<GlobalExceptionMiddleware>();

            // 13. Development Configuration
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
                app.MapOpenApi();
            }

            // 14. HTTP Request Pipeline
            app.UseHttpsRedirection();

            // 15. Enable CORS
            app.UseCors("AngularPolicy");

            // 16. Authentication
            app.UseAuthentication();

            // 17. Authorization
            app.UseAuthorization();

            // 18. Map Controllers
            app.MapControllers();

            // 19. Run Application
            app.Run();
        }
    }
}
