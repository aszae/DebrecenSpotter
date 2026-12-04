using DebrecenSpotter.Api.Data.Models;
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
    public class SightServiceTests
    {
        [Fact]
        public async Task CreateSightAsync_SavesCoverAndPersistsMappedSight()
        {
            var repository = new Mock<ISightRepository>();
            Sight? savedSight = null;
            repository.Setup(x => x.CreateSightAsync(It.IsAny<Sight>()))
                .Callback<Sight>(sight =>
                {
                    sight.Id = 9;
                    savedSight = sight;
                })
                .Returns(Task.CompletedTask);
            var fileService = new Mock<IFileService>();
            fileService.Setup(x => x.SaveImageAsync(It.IsAny<IFormFile>(), ImageType.Sight))
                .ReturnsAsync("/images/sights/cover.webp");
            var service = CreateService(repository, fileService);

            var response = await service.CreateSightAsync(
                new CreateSightDto
                {
                    Name = "Castle",
                    Description = "Historic building",
                    Longitude = 21.6,
                    Latitude = 47.5
                },
                Mock.Of<IFormFile>());

            Assert.NotNull(savedSight);
            Assert.Equal("/images/sights/cover.webp", savedSight.CoverImagePath);
            Assert.Equal("Castle", response.Name);
            Assert.Equal(9, response.Id);
        }

        [Fact]
        public async Task CreateSightAsync_DeletesUploadedCover_WhenRepositoryFails()
        {
            var repository = new Mock<ISightRepository>();
            var failure = new InvalidOperationException("save failed");
            repository.Setup(x => x.CreateSightAsync(It.IsAny<Sight>())).ThrowsAsync(failure);
            var fileService = new Mock<IFileService>();
            fileService.Setup(x => x.SaveImageAsync(It.IsAny<IFormFile>(), ImageType.Sight))
                .ReturnsAsync("/images/sights/cover.webp");
            var service = CreateService(repository, fileService);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.CreateSightAsync(new CreateSightDto(), Mock.Of<IFormFile>()));

            Assert.Same(failure, exception);
            fileService.Verify(x => x.DeleteImage("/images/sights/cover.webp"), Times.Once);
        }

        [Fact]
        public async Task UpdateSightAsync_ThrowsKeyNotFoundAndSkipsFileSave_WhenSightMissing()
        {
            var repository = new Mock<ISightRepository>();
            repository.Setup(x => x.GetSightByIdAsync(99)).ReturnsAsync((Sight?)null);
            var fileService = new Mock<IFileService>();
            var service = CreateService(repository, fileService);

            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.UpdateSightAsync(99, new UpdateSightDto { Name = "After" }, Mock.Of<IFormFile>()));

            fileService.Verify(x => x.SaveImageAsync(It.IsAny<IFormFile>(), It.IsAny<ImageType>()), Times.Never);
        }

        [Fact]
        public async Task UpdateSightAsync_ReplacesCoverAndDeletesOldImage_AfterSuccessfulSave()
        {
            var sight = new Sight { Id = 3, Name = "Before", CoverImagePath = "/old.webp" };
            var repository = new Mock<ISightRepository>();
            repository.Setup(x => x.GetSightByIdAsync(3)).ReturnsAsync(sight);
            repository.Setup(x => x.UpdateSightAsync(sight)).Returns(Task.CompletedTask);
            var fileService = new Mock<IFileService>();
            fileService.Setup(x => x.SaveImageAsync(It.IsAny<IFormFile>(), ImageType.Sight))
                .ReturnsAsync("/new.webp");
            var service = CreateService(repository, fileService);

            await service.UpdateSightAsync(
                3,
                new UpdateSightDto { Name = "After", Description = "Updated", Longitude = 21.7, Latitude = 47.6 },
                Mock.Of<IFormFile>());

            Assert.Equal("After", sight.Name);
            Assert.Equal("/new.webp", sight.CoverImagePath);
            fileService.Verify(x => x.DeleteImage("/old.webp"), Times.Once);
        }

        [Fact]
        public async Task UpdateSightAsync_CleansNewCoverAndPreservesOldCover_WhenSaveFails()
        {
            var sight = new Sight { Id = 3, CoverImagePath = "/old.webp" };
            var repository = new Mock<ISightRepository>();
            repository.Setup(x => x.GetSightByIdAsync(3)).ReturnsAsync(sight);
            var failure = new InvalidOperationException("update failed");
            repository.Setup(x => x.UpdateSightAsync(sight)).ThrowsAsync(failure);
            var fileService = new Mock<IFileService>();
            fileService.Setup(x => x.SaveImageAsync(It.IsAny<IFormFile>(), ImageType.Sight))
                .ReturnsAsync("/new.webp");
            var service = CreateService(repository, fileService);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.UpdateSightAsync(
                    3,
                    new UpdateSightDto { Name = "After", Description = "Updated", Longitude = 21.7, Latitude = 47.6 },
                    Mock.Of<IFormFile>()));

            Assert.Same(failure, exception);
            fileService.Verify(x => x.DeleteImage("/new.webp"), Times.Once);
            fileService.Verify(x => x.DeleteImage("/old.webp"), Times.Never);
        }

        [Fact]
        public async Task UpdateSightAsync_PreservesExistingCover_WhenNoNewImageProvided()
        {
            var sight = new Sight { Id = 3, CoverImagePath = "/old.webp" };
            var repository = new Mock<ISightRepository>();
            repository.Setup(x => x.GetSightByIdAsync(3)).ReturnsAsync(sight);
            repository.Setup(x => x.UpdateSightAsync(sight)).Returns(Task.CompletedTask);
            var fileService = new Mock<IFileService>();
            var service = CreateService(repository, fileService);

            await service.UpdateSightAsync(
                3,
                new UpdateSightDto { Name = "After", Description = "Updated", Longitude = 21.7, Latitude = 47.6 });

            Assert.Equal("/old.webp", sight.CoverImagePath);
            fileService.Verify(x => x.SaveImageAsync(It.IsAny<IFormFile>(), It.IsAny<ImageType>()), Times.Never);
            fileService.Verify(x => x.DeleteImage(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task DeleteSightByIdAsync_DeletesSightAndDistinctNonEmptyImages()
        {
            var sight = new Sight
            {
                Id = 3,
                CoverImagePath = "/cover.webp",
                SightImages =
                [
                    new SightImage { ImagePath = "/shared.webp" },
                    new SightImage { ImagePath = "/shared.webp" },
                    new SightImage { ImagePath = " " }
                ]
            };
            var repository = new Mock<ISightRepository>();
            repository.Setup(x => x.GetSightByIdAsync(3)).ReturnsAsync(sight);
            repository.Setup(x => x.DeleteSightAsync(sight)).Returns(Task.CompletedTask);
            var fileService = new Mock<IFileService>();
            var service = CreateService(repository, fileService);

            await service.DeleteSightByIdAsync(3);

            repository.Verify(x => x.DeleteSightAsync(sight), Times.Once);
            fileService.Verify(x => x.DeleteImage("/cover.webp"), Times.Once);
            fileService.Verify(x => x.DeleteImage("/shared.webp"), Times.Once);
            fileService.Verify(x => x.DeleteImage(It.IsAny<string>()), Times.Exactly(2));
        }

        [Fact]
        public async Task DeleteSightByIdAsync_ThrowsKeyNotFound_WhenSightMissing()
        {
            var repository = new Mock<ISightRepository>();
            var fileService = new Mock<IFileService>();
            var service = CreateService(repository, fileService);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DeleteSightByIdAsync(99));

            fileService.Verify(x => x.DeleteImage(It.IsAny<string>()), Times.Never);
        }

        [Theory]
        [InlineData(-1, false, 0)]
        [InlineData(0, false, 0)]
        [InlineData(1, true, 1)]
        [InlineData(100, true, 100)]
        [InlineData(150, true, 100)]
        public async Task GetTopSightsByLikesAsync_RejectsOrCapsCount(
            int requestedCount,
            bool callsRepository,
            int expectedCount)
        {
            var repository = new Mock<ISightRepository>();
            repository.Setup(x => x.GetTopSightsByLikesAsync(It.IsAny<int>()))
                .ReturnsAsync(Array.Empty<Sight>());
            var service = CreateService(repository);

            Assert.Empty(await service.GetTopSightsByLikesAsync(requestedCount));

            if (callsRepository)
            {
                repository.Verify(x => x.GetTopSightsByLikesAsync(expectedCount), Times.Once);
            }
            else
            {
                repository.Verify(x => x.GetTopSightsByLikesAsync(It.IsAny<int>()), Times.Never);
            }
        }

        [Fact]
        public async Task AddLikeAndVisit_ThrowKeyNotFound_WhenSightMissing()
        {
            var service = CreateService(new Mock<ISightRepository>());

            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.AddLikeAsync(2, 4));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.AddVisitAsync(2, 4));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task AddLikeAndVisit_OnlyPersistWhenNotAlreadyPresent(bool alreadyExists)
        {
            var sight = new Sight
            {
                Id = 4,
                SightLikes = alreadyExists ? [new SightLike { UserId = 2 }] : [],
                Visits = alreadyExists ? [new Visit { UserId = 2 }] : []
            };
            var repository = new Mock<ISightRepository>();
            repository.Setup(x => x.GetSightByIdAsync(4)).ReturnsAsync(sight);
            var service = CreateService(repository);

            await service.AddLikeAsync(2, 4);
            await service.AddVisitAsync(2, 4);

            var expectedTimes = alreadyExists ? Times.Never() : Times.Once();
            repository.Verify(x => x.AddLikeToSightAsync(2, 4), expectedTimes);
            repository.Verify(x => x.AddVisitAsync(2, 4), expectedTimes);
        }

        private static SightService CreateService(
            Mock<ISightRepository> repository,
            Mock<IFileService>? fileService = null) =>
            new(
                repository.Object,
                fileService?.Object ?? Mock.Of<IFileService>(),
                new SightMapper());
    }
}