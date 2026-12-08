using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Api.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DebrecenSpotter.Tests.RepositoryTests
{
    public class UserRepositoryTests
    {
        [Fact]
        public async Task CreateFindUpdateAndDeleteUser_PersistsChanges()
        {
            await using var database = await TestDatabase.CreateAsync();
            var repository = new UserRepository(database.Context);
            var user = new User
            {
                UserName = "spotter",
                Email = "spotter@example.com",
                Password = "hashed-password"
            };

            await repository.CreateUserAsync(user);
            database.Context.ChangeTracker.Clear();

            Assert.Equal(user.Id, (await repository.FindUserByNameAsync("spotter"))?.Id);
            Assert.Equal(user.Id, (await repository.GetUserByEmailAsync("spotter@example.com"))?.Id);
            Assert.Equal(user.Id, (await repository.FindUserByIdAsync(user.Id))?.Id);

            user.UserName = "updated";
            database.Context.ChangeTracker.Clear();
            await repository.UpdateUserAsync(user);
            database.Context.ChangeTracker.Clear();

            Assert.Null(await repository.FindUserByNameAsync("spotter"));
            Assert.Equal(user.Id, (await repository.FindUserByNameAsync("updated"))?.Id);

            await repository.DeleteUserByIdAsync(user.Id);
            await repository.DeleteUserByIdAsync(999); // Edge case: nem létező ID
            database.Context.ChangeTracker.Clear();
            Assert.Null(await repository.FindUserByIdAsync(user.Id));
        }

        [Fact]
        public async Task CreateUserAsync_ThrowsUniqueConstraint_WhenUserNameDuplicates()
        {
            await using var database = await TestDatabase.CreateAsync();
            var repository = new UserRepository(database.Context);
            await repository.CreateUserAsync(new User { UserName = "spotter", Email = "spotter@example.com" });

            var duplicateNameEx = await Assert.ThrowsAsync<DbUpdateException>(() =>
                repository.CreateUserAsync(new User { UserName = "spotter", Email = "other@example.com" }));
            Assert.Equal(2067, Assert.IsType<SqliteException>(duplicateNameEx.InnerException).SqliteExtendedErrorCode);
        }

        [Fact]
        public async Task DeleteUserAsync_CascadesToSpottingsAndSightImages()
        {
            await using var database = await TestDatabase.CreateAsync();
            var context = database.Context;
            var user = new User { UserName = "spotter", Email = "spotter@example.com" };
            var sight = new Sight { Name = "Castle" };
            context.AddRange(user, sight);
            await context.SaveChangesAsync();

            context.Spottings.Add(new Spotting { UserId = user.Id, ImagePath = "s.webp", TimeOfCreation = DateTime.UtcNow });
            context.SightImages.Add(new SightImage { UserId = user.Id, SightId = sight.Id, ImagePath = "i.webp", TimeOfCreation = DateTime.UtcNow });
            await context.SaveChangesAsync();

            var repository = new UserRepository(context);
            await repository.DeleteUserAsync(user);
            context.ChangeTracker.Clear();

            Assert.Empty(await context.Spottings.ToListAsync());
            Assert.Empty(await context.SightImages.ToListAsync());
        }

        [Fact]
        public async Task FindUserByIdAndGetAll_IncludeRelatedSpottingsAndImages()
        {
            await using var database = await TestDatabase.CreateAsync();
            var context = database.Context;
            var user = new User { UserName = "spotter", Email = "spotter@example.com" };
            context.Users.Add(user);
            await context.SaveChangesAsync();

            var spotting = new Spotting { UserId = user.Id, ImagePath = "spotting.webp", TimeOfCreation = DateTime.UtcNow };
            context.Spottings.Add(spotting);
            await context.SaveChangesAsync();

            context.SpottingLikes.Add(new SpottingLike { UserId = user.Id, SpottingId = spotting.Id });
            context.SightImages.Add(new SightImage
            {
                UserId = user.Id,
                Sight = new Sight { Name = "Castle" },
                ImagePath = "sight-image.webp",
                TimeOfCreation = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            var repository = new UserRepository(context);
            var loadedUser = await repository.FindUserByIdAsync(user.Id);
            var allUsers = await repository.GetAllUsersAsync();

            Assert.Single(loadedUser!.Spottings);
            Assert.Single(loadedUser.Spottings.Single().SpottingLikes);
            Assert.Single(loadedUser.SightImages);
            Assert.Single(allUsers);
            Assert.Single(allUsers.Single().Spottings);
        }

        [Fact]
        public async Task GetTopUsersByReceivedLikes_OrdersByLikeTotals()
        {
            await using var database = await TestDatabase.CreateAsync();
            var context = database.Context;
            var popular = new User { UserName = "popular", Email = "popular@example.com" };
            var lessPopular = new User { UserName = "less", Email = "less@example.com" };
            var liker = new User { UserName = "liker", Email = "liker@example.com" };
            var admin = new User { UserName = "admin", Email = "admin@example.com", Role = UserRole.Admin };
            context.AddRange(popular, lessPopular, liker, admin);
            await context.SaveChangesAsync();

            var popularFirst = new Spotting { UserId = popular.Id, ImagePath = "p1.webp", TimeOfCreation = DateTime.UtcNow };
            var popularSecond = new Spotting { UserId = popular.Id, ImagePath = "p2.webp", TimeOfCreation = DateTime.UtcNow };
            var lessSpotting = new Spotting { UserId = lessPopular.Id, ImagePath = "l1.webp", TimeOfCreation = DateTime.UtcNow };
            var adminSpotting = new Spotting { UserId = admin.Id, ImagePath = "a1.webp", TimeOfCreation = DateTime.UtcNow };
            context.Spottings.AddRange(popularFirst, popularSecond, lessSpotting, adminSpotting);
            await context.SaveChangesAsync();

            context.SpottingLikes.AddRange(
                new SpottingLike { UserId = liker.Id, SpottingId = popularFirst.Id },
                new SpottingLike { UserId = liker.Id, SpottingId = popularSecond.Id },
                new SpottingLike { UserId = liker.Id, SpottingId = lessSpotting.Id },
                new SpottingLike { UserId = popular.Id, SpottingId = adminSpotting.Id },
                new SpottingLike { UserId = lessPopular.Id, SpottingId = adminSpotting.Id },
                new SpottingLike { UserId = liker.Id, SpottingId = adminSpotting.Id });
            await context.SaveChangesAsync();

            var topTwo = await new UserRepository(context).GetTopUsersByReceivedLikesAsync(2);

            Assert.Equal(new[] { popular.Id, lessPopular.Id }, topTwo.Select(u => u.Id));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(3, 2)]
        public async Task GetTopUsersByReceivedLikes_RespectsCount(int count, int expectedCount)
        {
            await using var database = await TestDatabase.CreateAsync();
            database.Context.Users.AddRange(
                new User { UserName = "first", Email = "first@example.com" },
                new User { UserName = "second", Email = "second@example.com" });
            await database.Context.SaveChangesAsync();

            var result = await new UserRepository(database.Context).GetTopUsersByReceivedLikesAsync(count);

            Assert.Equal(expectedCount, result.Count());
        }
    }
}