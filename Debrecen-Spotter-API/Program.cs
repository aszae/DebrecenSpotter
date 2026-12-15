using System.Globalization;
using DebrecenSpotter.Api.Data;
using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Api.Repositories;
using DebrecenSpotter.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using DebrecenSpotter.Api.Services;
using DebrecenSpotter.Api.Services.Interfaces;
using DebrecenSpotter.Api.Mappings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using DebrecenSpotter.Api.Middleware;
using Microsoft.AspNetCore.Localization;
using Microsoft.OpenApi;
namespace DebrecenSpotter.Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var MyCorsPolicy = "MyCorsPolicy";
            var builder = WebApplication.CreateBuilder(args);

            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

            builder.Services.AddCors(
                options => options.AddPolicy(
                    name : MyCorsPolicy,
                    policy =>
                    {
                        policy.WithOrigins("https://localhost:7297", "http://localhost:5195")
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                    }
                )
            );

            builder.Services.AddEndpointsApiExplorer();

            builder.Services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "JWT token without the 'Bearer ' prefix."
                });

                options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });
            });

            builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

            builder.Services.AddScoped<ISightImageRepository, SightImageRepository>();
            builder.Services.AddScoped<ISightImageService, SightImageService>();
            builder.Services.AddScoped<ISightRepository, SightRepository>();
            builder.Services.AddScoped<ISpottingRepository, SpottingRepository>();
            builder.Services.AddScoped<ISpottingService, SpottingService>();
            builder.Services.AddScoped<IUserRepository, UserRepository>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<IFileService, FileService>();
            builder.Services.AddScoped<ISightService, SightService>();
            builder.Services.AddScoped<SightImageMapper>();
            builder.Services.AddScoped<SightMapper>();
            builder.Services.AddScoped<UserMapper>();
            builder.Services.AddScoped<SpottingMapper>();
            builder.Services.AddScoped<AuthenticationMapper>();
            builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
            builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.AddProblemDetails();

            builder.Services.AddControllers();

            builder.Services.AddAuthorization();
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(
                    options =>
                    {
                        var jwtSettings = builder.Configuration.GetSection("Jwt");
                        options.TokenValidationParameters = new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidateAudience = true,
                            ValidateLifetime = true,
                            ValidateIssuerSigningKey = true,
                            ValidIssuer = jwtSettings["Issuer"],
                            ValidAudience = jwtSettings["Audience"],
                            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]!))
                        };
                    }
            );
            var requireAuthPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
            
            builder.Services.AddAuthorizationBuilder()
                .SetFallbackPolicy(requireAuthPolicy);

            var app = builder.Build();

            app.UseRequestLocalization(new RequestLocalizationOptions
            {
                DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture),
                SupportedCultures = new List<CultureInfo> { CultureInfo.InvariantCulture },
                SupportedUICultures = new List<CultureInfo> { CultureInfo.InvariantCulture }
            });

            app.UseExceptionHandler();
            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseCors(MyCorsPolicy);

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            using (var scope = app.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                context.Database.EnsureCreated(); 
            }
            app.Run();
        }
    }
}