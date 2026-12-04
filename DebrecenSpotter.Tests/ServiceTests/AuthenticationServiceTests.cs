using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Api.Exceptions;
using DebrecenSpotter.Api.Mappings;
using DebrecenSpotter.Api.Repositories.Interfaces;
using DebrecenSpotter.Api.Services;
using DebrecenSpotter.Shared.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Moq;

namespace DebrecenSpotter.Tests.ServiceTests
{
    public class AuthenticationServiceTests
    {
        private const string JwtKey = "a-test-signing-key-that-is-at-least-32-characters";
        private const string JwtIssuer = "DebrecenSpotter.Tests";
        private const string JwtAudience = "DebrecenSpotter.Client";

        [Fact]
        public async Task RegisterAsync_HashesPasswordAndReturnsValidJwt()
        {
            var repository = new Mock<IUserRepository>();
            User? persistedUser = null;
            repository.Setup(x => x.FindUserByNameAsync("spotter")).ReturnsAsync((User?)null);
            repository
                .Setup(x => x.CreateUserAsync(It.IsAny<User>()))
                .Callback<User>(user =>
                {
                    user.Id = 42;
                    persistedUser = user;
                })
                .Returns(Task.CompletedTask);

            var passwordHasher = new PasswordHasher<User>();
            var service = CreateService(repository.Object, passwordHasher);
            var request = new RegisterRequestDto
            {
                UserName = "spotter",
                Email = "spotter@example.com",
                Password = "correct-horse",
                ConfirmPassword = "correct-horse"
            };

            var response = await service.RegisterAsync(request);

            Assert.NotNull(persistedUser);
            Assert.NotEqual(request.Password, persistedUser.Password);
            Assert.Equal(
                PasswordVerificationResult.Success,
                passwordHasher.VerifyHashedPassword(persistedUser, persistedUser.Password, request.Password));
            repository.Verify(x => x.CreateUserAsync(persistedUser), Times.Once);
            Assert.Equal(42, response.UserId);
            Assert.Equal("spotter", response.UserName);
            AssertJwtIsValid(response.Token, 42, "spotter", "spotter@example.com", UserRole.StandardUser);
        }

        [Fact]
        public async Task RegisterAsync_ThrowsConflict_WhenUsernameIsAlreadyTaken()
        {
            var repository = new Mock<IUserRepository>();
            repository.Setup(x => x.FindUserByNameAsync("spotter")).ReturnsAsync(new User { Id = 4, UserName = "spotter" });
            var passwordHasher = new Mock<IPasswordHasher<User>>();
            var service = CreateService(repository.Object, passwordHasher.Object);

            await Assert.ThrowsAsync<ConflictException>(() => service.RegisterAsync(new RegisterRequestDto
            {
                UserName = "spotter",
                Email = "spotter@example.com",
                Password = "correct-horse",
                ConfirmPassword = "correct-horse"
            }));

            repository.Verify(x => x.CreateUserAsync(It.IsAny<User>()), Times.Never);
            passwordHasher.Verify(x => x.HashPassword(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
        }

        [Theory]
        [InlineData(UserRole.StandardUser)]
        [InlineData(UserRole.Admin)]
        public async Task LoginAsync_VerifiesPasswordAndReturnsValidJwtWithRole(UserRole role)
        {
            var passwordHasher = new PasswordHasher<User>();
            var user = new User
            {
                Id = 12,
                UserName = "spotter",
                Email = "spotter@example.com",
                Role = role
            };
            user.Password = passwordHasher.HashPassword(user, "correct-horse");

            var repository = new Mock<IUserRepository>();
            repository.Setup(x => x.FindUserByNameAsync("spotter")).ReturnsAsync(user);
            var service = CreateService(repository.Object, passwordHasher);

            var response = await service.LoginAsync(new LoginRequestDto
            {
                UserName = "spotter",
                Password = "correct-horse"
            });

            Assert.Equal(12, response.UserId);
            Assert.Equal("spotter", response.UserName);
            Assert.Equal(role.ToString(), response.Role);
            AssertJwtIsValid(response.Token, 12, "spotter", "spotter@example.com", role);
        }

        [Fact]
        public async Task LoginAsync_ThrowsUnauthorized_WhenUserDoesNotExist()
        {
            var repository = new Mock<IUserRepository>();
            repository.Setup(x => x.FindUserByNameAsync("missing")).ReturnsAsync((User?)null);
            var passwordHasher = new Mock<IPasswordHasher<User>>();
            var service = CreateService(repository.Object, passwordHasher.Object);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(new LoginRequestDto
            {
                UserName = "missing",
                Password = "correct-horse"
            }));

            passwordHasher.Verify(
                x => x.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task LoginAsync_ThrowsUnauthorized_WhenPasswordIsIncorrect()
        {
            var user = new User { Id = 12, UserName = "spotter", Password = "hashed-password" };
            var repository = new Mock<IUserRepository>();
            repository.Setup(x => x.FindUserByNameAsync("spotter")).ReturnsAsync(user);
            var passwordHasher = new Mock<IPasswordHasher<User>>();
            passwordHasher
                .Setup(x => x.VerifyHashedPassword(user, user.Password, "wrong-password"))
                .Returns(PasswordVerificationResult.Failed);
            var service = CreateService(repository.Object, passwordHasher.Object);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(new LoginRequestDto
            {
                UserName = "spotter",
                Password = "wrong-password"
            }));
        }

        [Fact]
        public async Task LoginAsync_ThrowsInvalidOperation_WhenJwtSigningKeyIsMissing()
        {
            var passwordHasher = new PasswordHasher<User>();
            var user = new User
            {
                Id = 12,
                UserName = "spotter",
                Email = "spotter@example.com",
                Password = passwordHasher.HashPassword(new User(), "correct-horse")
            };
            var repository = new Mock<IUserRepository>();
            repository.Setup(x => x.FindUserByNameAsync("spotter")).ReturnsAsync(user);
            var service = CreateService(repository.Object, passwordHasher, includeJwtKey: false);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.LoginAsync(new LoginRequestDto { UserName = "spotter", Password = "correct-horse" }));

            Assert.Equal("JWT Key is not configured.", exception.Message);
        }

        private static AuthenticationService CreateService(
            IUserRepository repository,
            IPasswordHasher<User> passwordHasher,
            bool includeJwtKey = true)
        {
            var settings = new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = JwtIssuer,
                ["Jwt:Audience"] = JwtAudience,
                ["Jwt:ExpirationInMinutes"] = "60"
            };
            if (includeJwtKey)
            {
                settings["Jwt:Key"] = JwtKey;
            }

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();

            return new AuthenticationService(
                repository,
                configuration,
                passwordHasher,
                new AuthenticationMapper());
        }

        private static void AssertJwtIsValid(
            string token,
            int userId,
            string userName,
            string email,
            UserRole role)
        {
            var principal = new JwtSecurityTokenHandler().ValidateToken(
                token,
                new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey)),
                    ValidateIssuer = true,
                    ValidIssuer = JwtIssuer,
                    ValidateAudience = true,
                    ValidAudience = JwtAudience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                },
                out var validatedToken);

            Assert.IsType<JwtSecurityToken>(validatedToken);
            Assert.Equal(userId.ToString(), principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            Assert.Equal(userName, principal.FindFirst(ClaimTypes.Name)?.Value);
            Assert.Equal(email, principal.FindFirst(ClaimTypes.Email)?.Value);
            Assert.Equal(role.ToString(), principal.FindFirst(ClaimTypes.Role)?.Value);
        }
    }
}