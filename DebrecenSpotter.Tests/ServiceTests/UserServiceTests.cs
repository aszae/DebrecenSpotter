using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Api.Exceptions;
using DebrecenSpotter.Api.Mappings;
using DebrecenSpotter.Api.Repositories.Interfaces;
using DebrecenSpotter.Api.Services;
using DebrecenSpotter.Api.Services.Interfaces;
using DebrecenSpotter.Shared.Dtos;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace DebrecenSpotter.Tests.ServiceTests
{
    public class UserServiceTests
    {
        [Fact]
        public async Task GetUserByIdAsync_MapsExistingUserAndReturnsNullWhenMissing()
        {
            var repository = new Mock<IUserRepository>();
            repository.Setup(x => x.FindUserByIdAsync(7)).ReturnsAsync(new User { Id = 7, UserName = "spotter", Email = "spotter@example.com" });
            repository.Setup(x => x.FindUserByIdAsync(8)).ReturnsAsync((User?)null);
            var service = CreateService(repository);

            var result = await service.GetUserByIdAsync(7);
            var missing = await service.GetUserByIdAsync(8);

            Assert.NotNull(result);
            Assert.Equal(7, result.Id);
            Assert.Equal("spotter", result.UserName);
            Assert.Null(missing);
        }

        [Theory]
        [InlineData(-1, false, 0)]
        [InlineData(0, false, 0)]
        [InlineData(1, true, 1)]
        [InlineData(100, true, 100)]
        [InlineData(150, true, 100)]
        public async Task GetTopUsersByReceivedLikesAsync_RejectsOrCapsCount(
            int requestedCount,
            bool callsRepository,
            int expectedCount)
        {
            var repository = new Mock<IUserRepository>();
            repository.Setup(x => x.GetTopUsersByReceivedLikesAsync(It.IsAny<int>()))
                .ReturnsAsync(Array.Empty<User>());
            var service = CreateService(repository);

            Assert.Empty(await service.GetTopUsersByReceivedLikesAsync(requestedCount));

            if (callsRepository)
            {
                repository.Verify(x => x.GetTopUsersByReceivedLikesAsync(expectedCount), Times.Once);
            }
            else
            {
                repository.Verify(x => x.GetTopUsersByReceivedLikesAsync(It.IsAny<int>()), Times.Never);
            }
        }

        [Theory]
        [InlineData(2, false)]
        [InlineData(1, true)]
        public async Task UpdateUserNameAsync_UpdatesTarget_ForOwnerOrAdmin(int currentUserId, bool isAdmin)
        {
            var repository = new Mock<IUserRepository>();
            var user = new User { Id = 2, UserName = "old-name" };
            repository.Setup(x => x.FindUserByIdAsync(2)).ReturnsAsync(user);
            repository.Setup(x => x.FindUserByNameAsync("new-name")).ReturnsAsync((User?)null);
            var service = CreateService(repository);

            await service.UpdateUserNameAsync(2, currentUserId, new UpdateUserNameDto { UserName = "new-name" }, isAdmin);

            Assert.Equal("new-name", user.UserName);
            repository.Verify(x => x.UpdateUserAsync(user), Times.Once);
        }

        [Fact]
        public async Task UpdateUserNameAsync_ThrowsForbidden_WhenNonAdminUpdatesOtherUser()
        {
            var repository = new Mock<IUserRepository>();
            var service = CreateService(repository);

            await Assert.ThrowsAsync<ForbiddenException>(() =>
                service.UpdateUserNameAsync(2, 1, new UpdateUserNameDto { UserName = "new-name" }));

            repository.Verify(x => x.FindUserByIdAsync(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public async Task UpdateUserNameAsync_ThrowsKeyNotFound_WhenUserMissing()
        {
            var repository = new Mock<IUserRepository>();
            repository.Setup(x => x.FindUserByIdAsync(4)).ReturnsAsync((User?)null);
            var service = CreateService(repository);

            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.UpdateUserNameAsync(4, 4, new UpdateUserNameDto { UserName = "new-name" }));
        }

        [Fact]
        public async Task UpdateUserNameAsync_ThrowsConflict_WhenUserNameIsTakenByAnotherUser()
        {
            var repository = new Mock<IUserRepository>();
            repository.Setup(x => x.FindUserByIdAsync(2)).ReturnsAsync(new User { Id = 2, UserName = "old-name" });
            repository.Setup(x => x.FindUserByNameAsync("new-name")).ReturnsAsync(new User { Id = 3, UserName = "new-name" });
            var service = CreateService(repository);

            await Assert.ThrowsAsync<ConflictException>(() =>
                service.UpdateUserNameAsync(2, 2, new UpdateUserNameDto { UserName = "new-name" }));

            repository.Verify(x => x.UpdateUserAsync(It.IsAny<User>()), Times.Never);
        }

        [Fact]
        public async Task UpdateUserPasswordAsync_VerifiesOldPasswordAndStoresNewHash()
        {
            var repository = new Mock<IUserRepository>();
            var user = new User { Id = 7, Password = "old-hash" };
            repository.Setup(x => x.FindUserByIdAsync(7)).ReturnsAsync(user);
            repository.Setup(x => x.UpdateUserAsync(user)).Returns(Task.CompletedTask);
            var hasher = new Mock<IPasswordHasher<User>>();
            hasher.Setup(x => x.VerifyHashedPassword(user, "old-hash", "old-password"))
                .Returns(PasswordVerificationResult.Success);
            hasher.Setup(x => x.HashPassword(user, "new-password"))
                .Returns("new-hash");
            var service = CreateService(repository, hasher);

            await service.UpdateUserPasswordAsync(7, 7, new ChangePasswordDto
            {
                CurrentPassword = "old-password",
                NewPassword = "new-password",
                ConfirmNewPassword = "new-password"
            });

            Assert.Equal("new-hash", user.Password);
            repository.Verify(x => x.UpdateUserAsync(user), Times.Once);
        }

        [Fact]
        public async Task UpdateUserPasswordAsync_ThrowsForbidden_WhenUpdatingOtherUsersPassword()
        {
            var repository = new Mock<IUserRepository>();
            var service = CreateService(repository);
            var dto = new ChangePasswordDto { CurrentPassword = "old", NewPassword = "new", ConfirmNewPassword = "new" };

            await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateUserPasswordAsync(7, 8, dto));

            repository.Verify(x => x.FindUserByIdAsync(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public async Task UpdateUserPasswordAsync_ThrowsKeyNotFound_WhenUserMissing()
        {
            var repository = new Mock<IUserRepository>();
            repository.Setup(x => x.FindUserByIdAsync(7)).ReturnsAsync((User?)null);
            var service = CreateService(repository);
            var dto = new ChangePasswordDto { CurrentPassword = "old", NewPassword = "new", ConfirmNewPassword = "new" };

            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateUserPasswordAsync(7, 7, dto));
        }

        [Fact]
        public async Task UpdateUserPasswordAsync_ThrowsUnauthorized_WhenCurrentPasswordIsWrong()
        {
            var repository = new Mock<IUserRepository>();
            var user = new User { Id = 7, Password = "stored-hash" };
            repository.Setup(x => x.FindUserByIdAsync(7)).ReturnsAsync(user);
            var hasher = new Mock<IPasswordHasher<User>>();
            hasher.Setup(x => x.VerifyHashedPassword(user, "stored-hash", "wrong"))
                .Returns(PasswordVerificationResult.Failed);
            var service = CreateService(repository, hasher);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                service.UpdateUserPasswordAsync(7, 7, new ChangePasswordDto
                {
                    CurrentPassword = "wrong",
                    NewPassword = "new-password",
                    ConfirmNewPassword = "new-password"
                }));

            repository.Verify(x => x.UpdateUserAsync(It.IsAny<User>()), Times.Never);
        }

        [Theory]
        [InlineData(7, false)]
        [InlineData(99, true)]
        public async Task DeleteUserAsync_DeletesUserAndDistinctNonEmptyImages_ForOwnerOrAdmin(
            int currentUserId,
            bool isAdmin)
        {
            var repository = new Mock<IUserRepository>();
            var fileService = new Mock<IFileService>();
            var user = new User
            {
                Id = 7,
                Spottings = [new Spotting { ImagePath = "/shared.webp" }, new Spotting { ImagePath = " " }],
                SightImages = [new SightImage { ImagePath = "/shared.webp" }, new SightImage { ImagePath = "/other.webp" }]
            };
            repository.Setup(x => x.FindUserByIdAsync(7)).ReturnsAsync(user);
            repository.Setup(x => x.DeleteUserAsync(user)).Returns(Task.CompletedTask);
            var service = CreateService(repository, fileService: fileService);

            await service.DeleteUserAsync(7, currentUserId, isAdmin);

            repository.Verify(x => x.DeleteUserAsync(user), Times.Once);
            fileService.Verify(x => x.DeleteImage("/shared.webp"), Times.Once);
            fileService.Verify(x => x.DeleteImage("/other.webp"), Times.Once);
            fileService.Verify(x => x.DeleteImage(It.IsAny<string>()), Times.Exactly(2));
        }

        [Fact]
        public async Task DeleteUserAsync_DoesNotDeleteFiles_WhenRepositoryDeleteFails()
        {
            var repository = new Mock<IUserRepository>();
            var fileService = new Mock<IFileService>();
            var user = new User
            {
                Id = 7,
                Spottings = [new Spotting { ImagePath = "/keep.webp" }]
            };
            repository.Setup(x => x.FindUserByIdAsync(7)).ReturnsAsync(user);
            repository.Setup(x => x.DeleteUserAsync(user)).ThrowsAsync(new InvalidOperationException("db error"));
            var service = CreateService(repository, fileService: fileService);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteUserAsync(7, 7));

            fileService.Verify(x => x.DeleteImage(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task DeleteUserAsync_ThrowsForbidden_WhenNonAdminDeletesOtherUser()
        {
            var repository = new Mock<IUserRepository>();
            var service = CreateService(repository);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.DeleteUserAsync(7, 8));

            repository.Verify(x => x.FindUserByIdAsync(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public async Task DeleteUserAsync_ThrowsKeyNotFound_WhenUserMissing()
        {
            var repository = new Mock<IUserRepository>();
            repository.Setup(x => x.FindUserByIdAsync(7)).ReturnsAsync((User?)null);
            var service = CreateService(repository);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DeleteUserAsync(7, 8, isAdmin: true));
        }

        private static UserService CreateService(
            Mock<IUserRepository> repository,
            Mock<IPasswordHasher<User>>? hasher = null,
            Mock<IFileService>? fileService = null) =>
            new(
                repository.Object,
                new UserMapper(),
                hasher?.Object ?? Mock.Of<IPasswordHasher<User>>(),
                fileService?.Object ?? Mock.Of<IFileService>());
    }
}