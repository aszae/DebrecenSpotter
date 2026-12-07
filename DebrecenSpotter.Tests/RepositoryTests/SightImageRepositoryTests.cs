using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Api.Repositories;
using DebrecenSpotter.Api.Data;

namespace DebrecenSpotter.Tests.RepositoryTests
{
    public class SightImageRepositoryTests
    {
        [Fact]
        public async Task CreateAndGetById_PersistsSightImage()
        {
            await using var database = await TestDatabase.CreateAsync();
            var (user, sight) = await SeedUserAndSightAsync(database.Context);
            var repository = new SightImageRepository(database.Context);
            var image = CreateImage(sight.Id, user.Id, "castle.webp", DateTime.UtcNow);

            await repository.CreateSightImageAsync(image);
            database.Context.ChangeTracker.Clear();

            var loaded = await repository.GetSightImageByIdAsync(image.Id);

            Assert.NotNull(loaded);
            Assert.Equal("castle.webp", loaded.ImagePath);
        }

        [Fact]
        public async Task GetSightImageByIdAsync_ReturnsNull_WhenNotFound()
        {
            await using var database = await TestDatabase.CreateAsync();
            var repository = new SightImageRepository(database.Context);

            var result = await repository.GetSightImageByIdAsync(999);

            Assert.Null(result);
        }

        [Fact]
        public async Task Queries_FilterBySightAndOrderLatestFirst()
        {
            await using var database = await TestDatabase.CreateAsync();
            var context = database.Context;
            var (user, sight) = await SeedUserAndSightAsync(context);
            var otherSight = new Sight { Name = "Museum" };
            context.Sights.Add(otherSight);
            await context.SaveChangesAsync();

            var oldest = CreateImage(sight.Id, user.Id, "old.webp", DateTime.UtcNow.AddDays(-2));
            var newest = CreateImage(sight.Id, user.Id, "new.webp", DateTime.UtcNow);
            var unrelated = CreateImage(otherSight.Id, user.Id, "other.webp", DateTime.UtcNow.AddDays(1));
            context.SightImages.AddRange(oldest, newest, unrelated);
            await context.SaveChangesAsync();

            var repository = new SightImageRepository(context);

            var bySight = await repository.GetAllPicturesBySightIdAsync(sight.Id);
            var latest = await repository.GetLatestPicturesAsync(2);
            var latestForSight = await repository.GetLatestPicturesBySightIdAsync(sight.Id, 1);

            Assert.Equal(new[] { oldest.Id, newest.Id }.Order(), bySight.Select(i => i.Id).Order());
            Assert.Equal(new[] { unrelated.Id, newest.Id }, latest.Select(i => i.Id));
            Assert.Equal(new[] { newest.Id }, latestForSight.Select(i => i.Id));
        }

        [Fact]
        public async Task GetAllPicturesBySightIdAsync_ReturnsEmpty_WhenSightHasNoImages()
        {
            await using var database = await TestDatabase.CreateAsync();
            var repository = new SightImageRepository(database.Context);

            var result = await repository.GetAllPicturesBySightIdAsync(999);

            Assert.Empty(result);
        }

        [Fact]
        public async Task UpdateSightImageAsync_PersistsChanges()
        {
            await using var database = await TestDatabase.CreateAsync();
            var (user, sight) = await SeedUserAndSightAsync(database.Context);
            var image = CreateImage(sight.Id, user.Id, "before.webp", DateTime.UtcNow);
            database.Context.SightImages.Add(image);
            await database.Context.SaveChangesAsync();

            var repository = new SightImageRepository(database.Context);
            image.Description = "Updated description";
            await repository.UpdateSightImageAsync(image);
            database.Context.ChangeTracker.Clear();

            var updated = await repository.GetSightImageByIdAsync(image.Id);
            Assert.Equal("Updated description", updated?.Description);
        }

        [Fact]
        public async Task DeleteOperations_RemovePictureAndIgnoreMissingId()
        {
            await using var database = await TestDatabase.CreateAsync();
            var (user, sight) = await SeedUserAndSightAsync(database.Context);
            var first = CreateImage(sight.Id, user.Id, "first.webp", DateTime.UtcNow);
            var second = CreateImage(sight.Id, user.Id, "second.webp", DateTime.UtcNow);
            database.Context.SightImages.AddRange(first, second);
            await database.Context.SaveChangesAsync();

            var repository = new SightImageRepository(database.Context);

            await repository.DeleteSightImageAsync(first);
            await repository.DeleteSightImageByIdAsync(second.Id);
            await repository.DeleteSightImageByIdAsync(999); // Edge case: nem létező ID nem dob kivételt
            database.Context.ChangeTracker.Clear();

            Assert.Null(await repository.GetSightImageByIdAsync(first.Id));
            Assert.Null(await repository.GetSightImageByIdAsync(second.Id));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(5, 2)]
        public async Task GetLatestPicturesAsync_RespectsRequestedCount(int count, int expectedCount)
        {
            await using var database = await TestDatabase.CreateAsync();
            var (user, sight) = await SeedUserAndSightAsync(database.Context);
            database.Context.SightImages.AddRange(
                CreateImage(sight.Id, user.Id, "first.webp", DateTime.UtcNow.AddMinutes(-2)),
                CreateImage(sight.Id, user.Id, "second.webp", DateTime.UtcNow.AddMinutes(-1)));
            await database.Context.SaveChangesAsync();

            var pictures = await new SightImageRepository(database.Context).GetLatestPicturesAsync(count);

            Assert.Equal(expectedCount, pictures.Count());
        }

        private static async Task<(User User, Sight Sight)> SeedUserAndSightAsync(AppDbContext context)
        {
            var user = new User { UserName = "spotter", Email = "spotter@example.com" };
            var sight = new Sight { Name = "Castle" };
            context.AddRange(user, sight);
            await context.SaveChangesAsync();
            return (user, sight);
        }

        private static SightImage CreateImage(int sightId, int userId, string path, DateTime createdAt) =>
            new()
            {
                SightId = sightId,
                UserId = userId,
                ImagePath = path,
                Description = path,
                TimeOfCreation = createdAt
            };
    }
}