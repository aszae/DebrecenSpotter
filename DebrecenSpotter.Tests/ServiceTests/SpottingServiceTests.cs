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
    public class SpottingServiceTests
    {
        [Fact]
        public async Task CreateSpottingAsync_SavesImageAndPersistsSpotting()
        {
            var user = new User { Id = 7, UserName = "spotter" };
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(x => x.FindUserByIdAsync(7)).ReturnsAsync(user);
            var fileService = new Mock<IFileService>();
            fileService.Setup(x => x.SaveImageAsync(It.IsAny<IFormFile>(), ImageType.Spotting))
                .ReturnsAsync("/images/spottings/image.webp");

            Spotting? savedSpotting = null;
            var spottingRepo = new Mock<ISpottingRepository>();
            spottingRepo.Setup(x => x.CreateSpottingAsync(It.IsAny<Spotting>()))
                .Callback<Spotting>(spotting =>
                {
                    spotting.Id = 11;
                    savedSpotting = spotting;
                })
                .Returns(Task.CompletedTask);

            var service = CreateService(spottingRepo, userRepo, fileService);

            var response = await service.CreateSpottingAsync(
                new CreateSpottingDto { Longitude = 21.5, Latitude = 47.5, Description = "Bird" },
                Mock.Of<IFormFile>(),
                7);

            Assert.NotNull(savedSpotting);
            Assert.Same(user, savedSpotting.User);
            Assert.Equal(7, savedSpotting.UserId);
            Assert.Equal("/images/spottings/image.webp", savedSpotting.ImagePath);
            Assert.Equal("spotter", response.UserName);
            Assert.Equal(11, response.Id);
            Assert.InRange(savedSpotting.TimeOfCreation, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow);
        }

        [Fact]
        public async Task CreateSpottingAsync_ThrowsKeyNotFoundAndSkipsFileSave_WhenUserMissing()
        {
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(x => x.FindUserByIdAsync(7)).ReturnsAsync((User?)null);
            var fileService = new Mock<IFileService>();
            var service = CreateService(new Mock<ISpottingRepository>(), userRepo, fileService);

            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.CreateSpottingAsync(new CreateSpottingDto(), Mock.Of<IFormFile>(), 7));

            fileService.Verify(x => x.SaveImageAsync(It.IsAny<IFormFile>(), It.IsAny<ImageType>()), Times.Never);
        }

        [Fact]
        public async Task CreateSpottingAsync_CleansUploadedImage_WhenRepositoryFails()
        {
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(x => x.FindUserByIdAsync(7)).ReturnsAsync(new User { Id = 7 });
            var fileService = new Mock<IFileService>();
            fileService.Setup(x => x.SaveImageAsync(It.IsAny<IFormFile>(), ImageType.Spotting))
                .ReturnsAsync("/images/spottings/image.webp");
            var failure = new InvalidOperationException("save failed");
            var spottingRepo = new Mock<ISpottingRepository>();
            spottingRepo.Setup(x => x.CreateSpottingAsync(It.IsAny<Spotting>())).ThrowsAsync(failure);

            var service = CreateService(spottingRepo, userRepo, fileService);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.CreateSpottingAsync(new CreateSpottingDto(), Mock.Of<IFormFile>(), 7));

            Assert.Same(failure, exception);
            fileService.Verify(x => x.DeleteImage("/images/spottings/image.webp"), Times.Once);
        }

        [Theory]
        [InlineData(7, false)]
        [InlineData(99, true)]
        public async Task DeleteSpottingAsync_DeletesSpottingAndImage_ForOwnerOrAdmin(int currentUserId, bool isAdmin)
        {
            var spotting = new Spotting { Id = 5, UserId = 7, ImagePath = "/images/spottings/image.webp" };
            var repository = new Mock<ISpottingRepository>();
            repository.Setup(x => x.GetSpottingByIdAsync(5)).ReturnsAsync(spotting);
            repository.Setup(x => x.DeleteSpottingAsync(spotting)).Returns(Task.CompletedTask);
            var fileService = new Mock<IFileService>();
            var service = CreateService(repository, fileService: fileService);

            await service.DeleteSpottingAsync(5, currentUserId, isAdmin);

            repository.Verify(x => x.DeleteSpottingAsync(spotting), Times.Once);
            fileService.Verify(x => x.DeleteImage(spotting.ImagePath), Times.Once);
        }

        [Fact]
        public async Task DeleteSpottingAsync_ThrowsKeyNotFound_WhenSpottingMissing()
        {
            var repository = new Mock<ISpottingRepository>();
            var fileService = new Mock<IFileService>();
            var service = CreateService(repository, fileService: fileService);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DeleteSpottingAsync(5, 7));

            repository.Verify(x => x.DeleteSpottingAsync(It.IsAny<Spotting>()), Times.Never);
            fileService.Verify(x => x.DeleteImage(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task DeleteSpottingAsync_ThrowsForbidden_WhenNonAdminDeletesOtherUsersSpotting()
        {
            var repository = new Mock<ISpottingRepository>();
            repository.Setup(x => x.GetSpottingByIdAsync(5)).ReturnsAsync(new Spotting { Id = 5, UserId = 8 });
            var fileService = new Mock<IFileService>();
            var service = CreateService(repository, fileService: fileService);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.DeleteSpottingAsync(5, 7));

            repository.Verify(x => x.DeleteSpottingAsync(It.IsAny<Spotting>()), Times.Never);
            fileService.Verify(x => x.DeleteImage(It.IsAny<string>()), Times.Never);
        }

        [Theory]
        [InlineData(8, true)]
        [InlineData(7, false)]
        [InlineData(null, false)]
        public async Task GetSpottingByIdAsync_MapsLikeCountAndCurrentUserLike(int? currentUserId, bool expectedLiked)
        {
            var spotting = new Spotting
            {
                Id = 5,
                UserId = 7,
                User = new User { UserName = "spotter" },
                ImagePath = "image.webp",
                SpottingLikes = [new SpottingLike { UserId = 8 }, new SpottingLike { UserId = 9 }]
            };
            var repository = new Mock<ISpottingRepository>();
            repository.Setup(x => x.GetSpottingByIdAsync(5)).ReturnsAsync(spotting);
            var service = CreateService(repository);

            var result = await service.GetSpottingByIdAsync(5, currentUserId);

            Assert.NotNull(result);
            Assert.Equal(2, result.LikesCount);
            Assert.Equal(expectedLiked, result.IsLikedByCurrentUser);
        }

        [Fact]
        public async Task GetSpottingByIdAsync_ReturnsNull_WhenSpottingMissing()
        {
            var service = CreateService(new Mock<ISpottingRepository>());

            Assert.Null(await service.GetSpottingByIdAsync(99));
        }

        [Theory]
        [InlineData(-1, false, 0)]
        [InlineData(0, false, 0)]
        [InlineData(1, true, 1)]
        [InlineData(100, true, 100)]
        [InlineData(150, true, 100)]
        public async Task CountLimitedQueries_RejectOrCapCount(
            int requestedCount,
            bool callsRepository,
            int expectedCount)
        {
            var repository = new Mock<ISpottingRepository>();
            repository.Setup(x => x.GetTopSpottingsByLikesAsync(It.IsAny<int>())).ReturnsAsync(Array.Empty<Spotting>());
            repository.Setup(x => x.GetTodaysTopSpottingsByLikesAsync(It.IsAny<int>())).ReturnsAsync(Array.Empty<Spotting>());
            repository.Setup(x => x.GetRecentSpottingsAsync(It.IsAny<int>())).ReturnsAsync(Array.Empty<Spotting>());
            var service = CreateService(repository);

            Assert.Empty(await service.GetTopSpottingsByLikesAsync(requestedCount));
            Assert.Empty(await service.GetTodaysTopSpottingsByLikesAsync(requestedCount));
            Assert.Empty(await service.GetRecentSpottingsAsync(requestedCount));

            if (callsRepository)
            {
                repository.Verify(x => x.GetTopSpottingsByLikesAsync(expectedCount), Times.Once);
                repository.Verify(x => x.GetTodaysTopSpottingsByLikesAsync(expectedCount), Times.Once);
                repository.Verify(x => x.GetRecentSpottingsAsync(expectedCount), Times.Once);
            }
            else
            {
                repository.Verify(x => x.GetTopSpottingsByLikesAsync(It.IsAny<int>()), Times.Never);
                repository.Verify(x => x.GetTodaysTopSpottingsByLikesAsync(It.IsAny<int>()), Times.Never);
                repository.Verify(x => x.GetRecentSpottingsAsync(It.IsAny<int>()), Times.Never);
            }
        }

        [Fact]
        public async Task AddLikeAsync_ThrowsKeyNotFound_WhenSpottingMissing()
        {
            var service = CreateService(new Mock<ISpottingRepository>());

            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.AddLikeAsync(2, 5));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task AddLikeAsync_OnlyPersistsWhenNotAlreadyLiked(bool alreadyLiked)
        {
            var spotting = new Spotting
            {
                Id = 5,
                SpottingLikes = alreadyLiked ? [new SpottingLike { UserId = 2 }] : []
            };
            var repository = new Mock<ISpottingRepository>();
            repository.Setup(x => x.GetSpottingByIdAsync(5)).ReturnsAsync(spotting);
            var service = CreateService(repository);

            await service.AddLikeAsync(2, 5);

            repository.Verify(x => x.AddLikeToSpottingAsync(2, 5), alreadyLiked ? Times.Never() : Times.Once());
        }

        [Fact]
        public async Task RemoveLikeAsync_DelegatesToRepository()
        {
            var repository = new Mock<ISpottingRepository>();
            var service = CreateService(repository);

            await service.RemoveLikeAsync(2, 5);

            repository.Verify(x => x.RemoveLikeFromSpottingAsync(2, 5), Times.Once);
        }

        private static SpottingService CreateService(
            Mock<ISpottingRepository> repository,
            Mock<IUserRepository>? userRepository = null,
            Mock<IFileService>? fileService = null) =>
            new(
                repository.Object,
                userRepository?.Object ?? Mock.Of<IUserRepository>(),
                fileService?.Object ?? Mock.Of<IFileService>(),
                new SpottingMapper());
    }
}