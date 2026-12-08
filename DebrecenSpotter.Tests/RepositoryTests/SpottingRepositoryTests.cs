using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Api.Repositories;
using DebrecenSpotter.Api.Data;

namespace DebrecenSpotter.Tests.RepositoryTests
{
    public class SpottingRepositoryTests
    {
        [Fact]
        public async Task CreateUpdateAndDeleteSpotting_PersistsChanges()
        {
            await using var database = await TestDatabase.CreateAsync();
            var user = await SeedUserAsync(database.Context, "spotter", "spotter@example.com");
            var repository = new SpottingRepository(database.Context);
            var spotting = CreateSpotting(user.Id, "before.webp", DateTime.UtcNow);

            await repository.CreateSpottingAsync(spotting);
            database.Context.ChangeTracker.Clear();
            Assert.Equal("spotter", (await repository.GetSpottingByIdAsync(spotting.Id))?.User.UserName);

            spotting.Description = "Updated description";
            database.Context.ChangeTracker.Clear();
            await repository.UpdateSpottingAsync(spotting);
            database.Context.ChangeTracker.Clear();
            Assert.Equal("Updated description", (await repository.GetSpottingByIdAsync(spotting.Id))?.Description);

            await repository.DeleteSpottingByIdAsync(spotting.Id);
            await repository.DeleteSpottingByIdAsync(999); // Edge case: nem létező ID
            database.Context.ChangeTracker.Clear();
            Assert.Null(await repository.GetSpottingByIdAsync(spotting.Id));
        }

        [Fact]
        public async Task GetSpottingByIdAsync_ReturnsNull_WhenNotFound()
        {
            await using var database = await TestDatabase.CreateAsync();
            var repository = new SpottingRepository(database.Context);

            Assert.Null(await repository.GetSpottingByIdAsync(999));
        }

        [Fact]
        public async Task Queries_FilterByDateUserAndLikes()
        {
            await using var database = await TestDatabase.CreateAsync();
            var context = database.Context;
            var user = await SeedUserAsync(context, "spotter", "spotter@example.com");
            var otherUser = await SeedUserAsync(context, "other", "other@example.com");

            var today = DateTime.UtcNow.Date;
            var yesterday = CreateSpotting(user.Id, "yesterday.webp", today.AddSeconds(-1)); // Határeset: tegnap 23:59:59
            var firstToday = CreateSpotting(user.Id, "today-1.webp", today.AddHours(1));
            var popularToday = CreateSpotting(otherUser.Id, "today-2.webp", today.AddHours(2));
            var tomorrow = CreateSpotting(user.Id, "tomorrow.webp", today.AddDays(1));       // Határeset: holnap 00:00:00
            context.Spottings.AddRange(yesterday, firstToday, popularToday, tomorrow);
            await context.SaveChangesAsync();

            context.SpottingLikes.AddRange(
                new SpottingLike { UserId = user.Id, SpottingId = firstToday.Id },
                new SpottingLike { UserId = user.Id, SpottingId = popularToday.Id },
                new SpottingLike { UserId = otherUser.Id, SpottingId = popularToday.Id });
            await context.SaveChangesAsync();

            var repository = new SpottingRepository(context);

            Assert.Equal(4, (await repository.GetAllSpottingsAsync()).Count());
            Assert.Equal(new[] { firstToday.Id, popularToday.Id }.Order(),
                (await repository.GetTodaysSpottingsAsync()).Select(s => s.Id).Order());
            Assert.Equal(new[] { popularToday.Id },
                (await repository.GetTodaysTopSpottingsByLikesAsync(1)).Select(s => s.Id));
            Assert.Equal(new[] { tomorrow.Id, popularToday.Id },
                (await repository.GetRecentSpottingsAsync(2)).Select(s => s.Id));
            Assert.Equal(new[] { yesterday.Id, firstToday.Id, tomorrow.Id }.Order(),
                (await repository.GetSpottingsByUserIdAsync(user.Id)).Select(s => s.Id).Order());
            Assert.Equal(new[] { firstToday.Id, popularToday.Id }.Order(),
                (await repository.GetLikedSpottingsByUserIdAsync(user.Id)).Select(s => s.Id).Order());
            Assert.Equal(new[] { popularToday.Id },
                (await repository.GetTopSpottingsByLikesAsync(1)).Select(s => s.Id));
        }

        [Fact]
        public async Task TopSpottings_ExcludeAdminOwnedSpottings()
        {
            await using var database = await TestDatabase.CreateAsync();
            var context = database.Context;
            var admin = await SeedUserAsync(context, "admin", "admin@example.com", UserRole.Admin);
            var owner = await SeedUserAsync(context, "spotter", "spotter@example.com");
            var firstLiker = await SeedUserAsync(context, "first", "first@example.com");
            var secondLiker = await SeedUserAsync(context, "second", "second@example.com");
            var today = DateTime.UtcNow;
            var adminSpotting = CreateSpotting(admin.Id, "admin.webp", today);
            var userSpotting = CreateSpotting(owner.Id, "user.webp", today);
            context.Spottings.AddRange(adminSpotting, userSpotting);
            await context.SaveChangesAsync();

            context.SpottingLikes.AddRange(
                new SpottingLike { UserId = firstLiker.Id, SpottingId = adminSpotting.Id },
                new SpottingLike { UserId = secondLiker.Id, SpottingId = adminSpotting.Id },
                new SpottingLike { UserId = firstLiker.Id, SpottingId = userSpotting.Id });
            await context.SaveChangesAsync();

            var repository = new SpottingRepository(context);

            Assert.Equal(new[] { userSpotting.Id }, (await repository.GetTopSpottingsByLikesAsync(1)).Select(s => s.Id));
            Assert.Equal(new[] { userSpotting.Id }, (await repository.GetTodaysTopSpottingsByLikesAsync(1)).Select(s => s.Id));
        }

        [Fact]
        public async Task LikeOperations_AddRemoveAndIgnoreMissing()
        {
            await using var database = await TestDatabase.CreateAsync();
            var context = database.Context;
            var owner = await SeedUserAsync(context, "spotter", "spotter@example.com");
            var liker = await SeedUserAsync(context, "other", "other@example.com");
            var spotting = CreateSpotting(owner.Id, "spotting.webp", DateTime.UtcNow);
            context.Spottings.Add(spotting);
            await context.SaveChangesAsync();

            var repository = new SpottingRepository(context);

            await repository.AddLikeToSpottingAsync(liker.Id, spotting.Id);
            context.ChangeTracker.Clear();
            Assert.Single((await repository.GetSpottingByIdAsync(spotting.Id))!.SpottingLikes);

            await repository.RemoveLikeFromSpottingAsync(liker.Id, spotting.Id);
            await repository.RemoveLikeFromSpottingAsync(liker.Id, spotting.Id); // Edge case: dupla eltávolítás
            context.ChangeTracker.Clear();
            Assert.Empty((await repository.GetSpottingByIdAsync(spotting.Id))!.SpottingLikes);
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(5, 2)]
        public async Task GetTopSpottingsByLikesAsync_RespectsCount(int count, int expectedCount)
        {
            await using var database = await TestDatabase.CreateAsync();
            var user = await SeedUserAsync(database.Context, "spotter", "spotter@example.com");
            database.Context.Spottings.AddRange(
                CreateSpotting(user.Id, "first.webp", DateTime.UtcNow.AddMinutes(-1)),
                CreateSpotting(user.Id, "second.webp", DateTime.UtcNow));
            await database.Context.SaveChangesAsync();

            var result = await new SpottingRepository(database.Context).GetTopSpottingsByLikesAsync(count);

            Assert.Equal(expectedCount, result.Count());
        }

        private static async Task<User> SeedUserAsync(
            AppDbContext context,
            string userName,
            string email,
            UserRole role = UserRole.StandardUser)
        {
            var user = new User { UserName = userName, Email = email, Role = role };
            context.Users.Add(user);
            await context.SaveChangesAsync();
            return user;
        }

        private static Spotting CreateSpotting(int userId, string path, DateTime createdAt) =>
            new()
            {
                UserId = userId,
                ImagePath = path,
                Description = path,
                TimeOfCreation = createdAt,
                Longitude = 21.5,
                Latitude = 47.5
            };
    }
}