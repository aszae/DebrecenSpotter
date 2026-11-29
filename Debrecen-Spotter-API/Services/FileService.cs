using DebrecenSpotter.Api.Services.Enums;
using DebrecenSpotter.Api.Services.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;

namespace DebrecenSpotter.Api.Services
{
    public class FileService : IFileService
    {
        private readonly IWebHostEnvironment _env;
        private readonly string[] _allowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
        private const long MaxFileSizeInBytes = 10 * 1024 * 1024;
        private const int MaxImageWidth = 1920;

        public FileService(IWebHostEnvironment env)
        {
            _env = env;
        }

        public async Task<string> SaveImageAsync(IFormFile file, ImageType type)
        {
            if (file is null || file.Length == 0)
                throw new ArgumentException("The uploaded file is empty!");

            if (file.Length > MaxFileSizeInBytes)
                throw new ArgumentException("The file size cannot exceed 10 MB!");

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!_allowedExtensions.Contains(extension))
                throw new ArgumentException("Only .jpg, .jpeg, .png and .webp files are allowed!");

            var folderName = type switch
            {
                ImageType.Spotting => "spottings",
                ImageType.Sight => "sights",
                _ => throw new ArgumentOutOfRangeException(nameof(type), "Invalid image type.")
            };

            var webRoot = Path.Combine(_env.ContentRootPath, "wwwroot");
            var uploadsFolder = Path.Combine(webRoot, "images", folderName);
            Directory.CreateDirectory(uploadsFolder);

            var uniqueFileName = $"{Guid.NewGuid()}.webp";
            var absolutePath = Path.Combine(uploadsFolder, uniqueFileName);
            try
            {
                await using var inputStream = file.OpenReadStream();
                using var image = await Image.LoadAsync(inputStream);

                image.Mutate(x => x.AutoOrient());
                image.Metadata.ExifProfile = null;

                if (image.Width > MaxImageWidth)
                {
                    image.Mutate(x => x.Resize(MaxImageWidth, 0));
                }

                await image.SaveAsWebpAsync(absolutePath);
            }
            catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException)
            {
                throw new ArgumentException("The uploaded file is not a valid or supported image!");
            }

            return $"/images/{folderName}/{uniqueFileName}";
        }

        public void DeleteImage(string imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl)) return;

            var webRoot = Path.Combine(_env.ContentRootPath, "wwwroot");
            var absolutePath = Path.Combine(webRoot, imageUrl.TrimStart('/'));

            if (File.Exists(absolutePath))
            {
                File.Delete(absolutePath);
            }
        }
    }
}