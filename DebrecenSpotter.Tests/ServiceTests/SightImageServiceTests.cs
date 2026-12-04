using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Api.Exceptions;
using DebrecenSpotter.Api.Mappings;
using DebrecenSpotter.Api.Repositories.Interfaces;
using DebrecenSpotter.Api.Services;
using DebrecenSpotter.Api.Services.Enums;
using DebrecenSpotter.Api.Services.Interfaces;
using DebrecenSpotter.Shared.Dtos;
using Microsoft.AspNetCore.Http;
using Moq;

namespace DebrecenSpotter.Tests.ServiceTests
{
    public class SightImageServiceTests
    {
        [Fact]
        public async Task UploadPictureAsync_SavesImageAndPersistsMappedPicture()
        {
            var sightRepo = new Mock<ISightRepository>();
            sightRepo.Setup(x => x.GetSightByIdAsync(3)).ReturnsAsync(new Sight { Id = 3, Name = "Castle" });
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(x => x.FindUserByIdAsync(7)).ReturnsAsync(new User { Id = 7, UserName = "spotter" });
            var fileService = new Mock<IFileService>();
            fileService.Setup(x => x.SaveImageAsync(It.IsAny<IFormFile>(), ImageType.Sight))
                .ReturnsAsync("/images/sights/image.webp");

            SightImage? savedImage = null;
            var imageRepo = new Mock<ISightImageRepository>();
            imageRepo.Setup(x => x.CreateSightImageAsync(It.IsAny<SightImage>()))
                .Callback<SightImage>(image =>
                {
                    image.Id = 11;
                    savedImage = image;
                })
                .Returns(Task.CompletedTask);

            var service = CreateService(imageRepo, fileService, sightRepo, userRepo);

            var response = await service.UploadPictureAsync(
                3,
                new CreateSightImageDto { Description = "Entrance" },
                Mock.Of<IFormFile>(),
                7);

            Assert.NotNull(savedImage);
            Assert.Equal(3, savedImage.SightId);
            Assert.Equal(7, savedImage.UserId);
            Assert.Equal("/images/sights/image.webp", savedImage.ImagePath);
            Assert.Equal("Entrance", response.Description);
            Assert.Equal(11, response.Id);
            fileService.Verify(x => x.SaveImageAsync(It.IsAny<IFormFile>(), ImageType.Sight), Times.Once);
        }

        [Theory]
        [InlineData(false, true)]
        [InlineData(true, false)]
        public async Task UploadPictureAsync_ThrowsKeyNotFoundAndSkipsFileSave_WhenSightOrUserMissing(
            bool sightExists,
            bool userExists)
        {
            var sightRepo = new Mock<ISightRepository>();
            sightRepo.Setup(x => x.GetSightByIdAsync(3))
                .ReturnsAsync(sightExists ? new Sight { Id = 3 } : null);
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(x => x.FindUserByIdAsync(7))
                .ReturnsAsync(userExists ? new User { Id = 7 } : null);
            var fileService = new Mock<IFileService>();
            var service = CreateService(new Mock<ISightImageRepository>(), fileService, sightRepo, userRepo);

            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.UploadPictureAsync(3, new CreateSightImageDto(), Mock.Of<IFormFile>(), 7));

            fileService.Verify(x => x.SaveImageAsync(It.IsAny<IFormFile>(), It.IsAny<ImageType>()), Times.Never);
        }

        [Fact]
        public async Task UploadPictureAsync_CleansSavedImage_WhenRepositoryFails()
        {
            var sightRepo = new Mock<ISightRepository>();
            sightRepo.Setup(x => x.GetSightByIdAsync(3)).ReturnsAsync(new Sight { Id = 3 });
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(x => x.FindUserByIdAsync(7)).ReturnsAsync(new User { Id = 7 });
            var fileService = new Mock<IFileService>();
            fileService.Setup(x => x.SaveImageAsync(It.IsAny<IFormFile>(), ImageType.Sight))
                .ReturnsAsync("/images/sights/image.webp");
            var failure = new InvalidOperationException("database failure");
            var imageRepo = new Mock<ISightImageRepository>();
            imageRepo.Setup(x => x.CreateSightImageAsync(It.IsAny<SightImage>())).ThrowsAsync(failure);

            var service = CreateService(imageRepo, fileService, sightRepo, userRepo);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.UploadPictureAsync(3, new CreateSightImageDto(), Mock.Of<IFormFile>(), 7));

            Assert.Same(failure, exception);
            fileService.Verify(x => x.DeleteImage("/images/sights/image.webp"), Times.Once);
        }

        [Theory]
        [InlineData(7, false)]
        [InlineData(99, true)]
        public async Task DeletePictureAsync_DeletesPictureAndFile_ForOwnerOrAdmin(int currentUserId, bool isAdmin)
        {
            var picture = new SightImage { Id = 5, UserId = 7, ImagePath = "/images/sights/image.webp" };
            var imageRepo = new Mock<ISightImageRepository>();
            imageRepo.Setup(x => x.GetSightImageByIdAsync(5)).ReturnsAsync(picture);
            imageRepo.Setup(x => x.DeleteSightImageAsync(picture)).Returns(Task.CompletedTask);
            var fileService = new Mock<IFileService>();
            var service = CreateService(imageRepo, fileService);

            await service.DeletePictureAsync(5, currentUserId, isAdmin);

            imageRepo.Verify(x => x.DeleteSightImageAsync(picture), Times.Once);
            fileService.Verify(x => x.DeleteImage(picture.ImagePath), Times.Once);
        }

        [Fact]
        public async Task DeletePictureAsync_ThrowsKeyNotFound_WhenPictureDoesNotExist()
        {
            var imageRepo = new Mock<ISightImageRepository>();
            var fileService = new Mock<IFileService>();
            var service = CreateService(imageRepo, fileService);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DeletePictureAsync(1, 7, false));

            imageRepo.Verify(x => x.DeleteSightImageAsync(It.IsAny<SightImage>()), Times.Never);
            fileService.Verify(x => x.DeleteImage(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task DeletePictureAsync_ThrowsForbidden_WhenNonAdminDeletesOtherUsersPicture()
        {
            var imageRepo = new Mock<ISightImageRepository>();
            imageRepo.Setup(x => x.GetSightImageByIdAsync(2)).ReturnsAsync(new SightImage { Id = 2, UserId = 8 });
            var fileService = new Mock<IFileService>();
            var service = CreateService(imageRepo, fileService);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.DeletePictureAsync(2, 7, false));

            imageRepo.Verify(x => x.DeleteSightImageAsync(It.IsAny<SightImage>()), Times.Never);
            fileService.Verify(x => x.DeleteImage(It.IsAny<string>()), Times.Never);
        }

        [Theory]
        [InlineData(-1, false, 0)]
        [InlineData(0, false, 0)]
        [InlineData(1, true, 1)]
        [InlineData(100, true, 100)]
        [InlineData(150, true, 100)]
        public async Task GetLatestPicturesAsync_RejectsOrCapsCount(
            int requestedCount,
            bool callsRepository,
            int expectedCount)
        {
            var imageRepo = new Mock<ISightImageRepository>();
            imageRepo.Setup(x => x.GetLatestPicturesAsync(It.IsAny<int>()))
                .ReturnsAsync(Array.Empty<SightImage>());
            var service = CreateService(imageRepo);

            Assert.Empty(await service.GetLatestPicturesAsync(requestedCount));

            if (callsRepository)
            {
                imageRepo.Verify(x => x.GetLatestPicturesAsync(expectedCount), Times.Once);
            }
            else
            {
                imageRepo.Verify(x => x.GetLatestPicturesAsync(It.IsAny<int>()), Times.Never);
            }
        }

        private static SightImageService CreateService(
            Mock<ISightImageRepository> imageRepository,
            Mock<IFileService>? fileService = null,
            Mock<ISightRepository>? sightRepository = null,
            Mock<IUserRepository>? userRepository = null) =>
            new(
                imageRepository.Object,
                fileService?.Object ?? Mock.Of<IFileService>(),
                new SightImageMapper(),
                sightRepository?.Object ?? Mock.Of<ISightRepository>(),
                userRepository?.Object ?? Mock.Of<IUserRepository>());
    }
}