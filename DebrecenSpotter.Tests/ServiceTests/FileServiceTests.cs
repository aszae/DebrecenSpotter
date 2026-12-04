using DebrecenSpotter.Api.Services;
using DebrecenSpotter.Api.Services.Enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace DebrecenSpotter.Tests.ServiceTests
{
    public class FileServiceTests : IDisposable
    {
        private readonly string _root;
        private readonly FileService _service;

        public FileServiceTests()
        {
            _root = Path.Combine(Path.GetTempPath(), $"debrecen-spotter-tests-{Guid.NewGuid():N}");
            Directory.CreateDirectory(_root);

            var environment = new Mock<IWebHostEnvironment>();
            environment.SetupGet(env => env.ContentRootPath).Returns(_root);
            _service = new FileService(environment.Object);
        }

        public void Dispose()
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, recursive: true);
            }
        }

        [Theory]
        [InlineData(ImageType.Sight, "sights", 2000, 1920)]
        [InlineData(ImageType.Spotting, "spottings", 800, 800)]
        public async Task SaveImageAsync_ConvertsToWebpStoresInFolderAndResizesOnlyWhenNeeded(
            ImageType type,
            string folder,
            int inputWidth,
            int expectedWidth)
        {
            await using var stream = await CreatePngStreamAsync(inputWidth, 100);
            var file = CreateFile(stream, "upload.png");

            var path = await _service.SaveImageAsync(file, type);

            Assert.StartsWith($"/images/{folder}/", path);
            Assert.EndsWith(".webp", path);
            var absolutePath = Path.Combine(_root, "wwwroot", path.TrimStart('/'));
            Assert.True(File.Exists(absolutePath));
            using var savedImage = await Image.LoadAsync(absolutePath);
            Assert.Equal(expectedWidth, savedImage.Width);
        }

        [Theory]
        [InlineData(".jpg")]
        [InlineData(".JPG")]
        [InlineData(".jpeg")]
        [InlineData(".png")]
        [InlineData(".webp")]
        public async Task SaveImageAsync_AcceptsSupportedExtensionsCaseInsensitively(string extension)
        {
            await using var stream = await CreatePngStreamAsync(1, 1);

            var path = await _service.SaveImageAsync(CreateFile(stream, $"upload{extension}"), ImageType.Sight);

            Assert.EndsWith(".webp", path);
        }

        [Theory]
        [InlineData("")]
        [InlineData(".gif")]
        [InlineData(".svg")]
        [InlineData(".txt")]
        public async Task SaveImageAsync_RejectsUnsupportedExtensions(string extension)
        {
            await using var stream = new MemoryStream([1, 2, 3]);

            var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
                _service.SaveImageAsync(CreateFile(stream, $"upload{extension}"), ImageType.Sight));

            Assert.Equal("Only .jpg, .jpeg, .png and .webp files are allowed!", exception.Message);
        }

        [Fact]
        public async Task SaveImageAsync_RejectsEmptyFile()
        {
            await using var emptyStream = new MemoryStream();

            var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
                _service.SaveImageAsync(CreateFile(emptyStream, "empty.jpg"), ImageType.Sight));

            Assert.Equal("The uploaded file is empty!", exception.Message);
        }

        [Fact]
        public async Task SaveImageAsync_RejectsOversizedFile()
        {
            var largeFile = new Mock<IFormFile>();
            largeFile.SetupGet(f => f.Length).Returns(10 * 1024 * 1024 + 1);
            largeFile.SetupGet(f => f.FileName).Returns("large.jpg");

            var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
                _service.SaveImageAsync(largeFile.Object, ImageType.Sight));

            Assert.Equal("The file size cannot exceed 10 MB!", exception.Message);
        }

        [Fact]
        public async Task SaveImageAsync_RejectsCorruptedOrSpoofedImageContent()
        {
            await using var invalidStream = new MemoryStream([1, 2, 3, 4]);

            var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
                _service.SaveImageAsync(CreateFile(invalidStream, "fake.jpg"), ImageType.Sight));

            Assert.Equal("The uploaded file is not a valid or supported image!", exception.Message);
        }

        [Fact]
        public async Task SaveImageAsync_RejectsInvalidImageType()
        {
            await using var stream = await CreatePngStreamAsync(1, 1);

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                _service.SaveImageAsync(CreateFile(stream, "valid.png"), (ImageType)99));
        }

        [Fact]
        public void DeleteImage_DeletesExistingFile()
        {
            var imagePath = Path.Combine(_root, "wwwroot", "images", "sights", "image.webp");
            Directory.CreateDirectory(Path.GetDirectoryName(imagePath)!);
            File.WriteAllText(imagePath, "image");

            _service.DeleteImage("/images/sights/image.webp");

            Assert.False(File.Exists(imagePath));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("/images/sights/does-not-exist.webp")]
        public void DeleteImage_IgnoresBlankOrMissingPaths(string path)
        {
            var exception = Record.Exception(() => _service.DeleteImage(path));

            Assert.Null(exception);
        }

        private static async Task<MemoryStream> CreatePngStreamAsync(int width, int height)
        {
            var stream = new MemoryStream();
            using (var image = new Image<Rgba32>(width, height))
            {
                await image.SaveAsPngAsync(stream);
            }
            stream.Position = 0;
            return stream;
        }

        private static IFormFile CreateFile(Stream stream, string fileName) =>
            new FormFile(stream, 0, stream.Length, "file", fileName)
            {
                Headers = new HeaderDictionary(),
                ContentType = "image/png"
            };
    }
}