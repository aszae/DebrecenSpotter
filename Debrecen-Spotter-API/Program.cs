using DebrecenSpotter.Api.Data;
using DebrecenSpotter.Api.Repositories;
using DebrecenSpotter.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using DebrecenSpotter.Api.Services;
using DebrecenSpotter.Api.Services.Interfaces;
using DebrecenSpotter.Api.Mappings;
using DebrecenSpotter.Api.Controllers;

namespace DebrecenSpotter.Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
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
            builder.Services.AddControllers();
            var app = builder.Build();

            app.UseHttpsRedirection();
            //app.UseHsts();
            app.UseStaticFiles();

            app.MapControllers();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            using (var scope = app.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                context.Database.EnsureCreated(); 
            }
            app.Run();
        }
    }
}