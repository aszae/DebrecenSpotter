using DebrecenSpotter.Api.Services.Enums;
namespace DebrecenSpotter.Api.Services.Interfaces
{
    public interface IFileService
    {
        Task<string> SaveImageAsync(IFormFile file, ImageType folder);
        void DeleteImage(string imagePath);
    }
}