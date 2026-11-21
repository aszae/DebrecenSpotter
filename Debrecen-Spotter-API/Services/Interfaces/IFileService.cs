namespace DebrecenSpotter.Api.Services.Interfaces
{
    public interface IFileService
    {
        Task<string> SaveImageAsync(IFormFile file, string subFolder);
        void DeleteImage(string imagePath);
    }
}