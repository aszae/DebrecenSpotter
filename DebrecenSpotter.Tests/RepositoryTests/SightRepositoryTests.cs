using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DebrecenSpotter.Tests.RepositoryTests
{
    public class SightRepositoryTests
    {
        [Fact]
        public async Task CreateUpdateAndDeleteSight_PersistsChanges()
        {
            await using var database = await TestDatabase.CreateAsync();
            var repository = new SightRepository(database.Context);
            var sight = new Sight
            {
                Name = "Castle",
                Description = "Historic building",
                CoverImagePath = "/castle.webp"
            };

            await repository.CreateSightAsync(sight);
            database.Context.ChangeTracker.Clear();
            Assert.Equal("Castle", (await repository.GetSightByIdAsync(sight.Id))?.Name);

            sight.Name = "Old Castle";
            database.Context.ChangeTracker.Clear();
            await repository.UpdateSightAsync(sight);
            database.Context.ChangeTracker.Clear();
            Assert.Equal("Old Castle", (await repository.GetSightByIdAsync(sight.Id))?.Name);

            await repository.DeleteSightByIdAsync(sight.Id);
            await repository.DeleteSightByIdAsync(999); // Edge case: nem létező ID
            database.Context.ChangeTracker.Clear();
            Assert.Null(await repository.GetSightByIdAsync(sight.Id));
        }

        [Fact]
        public async Task GetSightByIdAsync_ReturnsNull_WhenNotFound()
        {
            await using var database = await TestDatabase.CreateAsync();
            var repository = new SightRepository(database.Context);

            Assert.Null(await repository.GetSightByIdAsync(999));
        }

        [Fact]
        public async Task DeleteSightAsync_CascadesToImagesLikesAndVisits()
        {
            await using var database = await TestDatabase.CreateAsync();
            var context = database.Context;
            var user = new User { UserName = "spotter", Email = "spotter@example.com" };
            var sight = new Sight { Name = "Castle" };
            context.AddRange(user, sight);
            await context.SaveChangesAsync();

            context.SightImages.Add(new SightImage
            {
                SightId = sight.Id,
                UserId = user.Id,
                ImagePath = "img.webp",
                TimeOfCreation = DateTime.UtcNow
            });
            context.SightLikes.Add(new SightLike { UserId = user.Id, SightId = sight.Id });
            context.Visits.Add(new Visit { UserId = user.Id, SightId = sight.Id });
            await context.SaveChangesAsync();

            var repository = new SightRepository(context);
            await repository.DeleteSightAsync(sight);
            context.ChangeTracker.Clear();

            Assert.Empty(await context.SightImages.ToListAsync());
            Assert.Empty(await context.SightLikes.ToListAsync());
            Assert.Empty(await context.Visits.ToListAsync());
        }

        [Fact]
        public async Task LikeAndVisitOperations_AddRemoveAndIgnoreMissing()
        {
            await using var database = await TestDatabase.CreateAsync();
            var context = database.Context;
            var user = new User { UserName = "spotter", Email = "spotter@example.com" };
            var sight = new Sight { Name = "Castle" };
            context.AddRange(user, sight);
            await context.SaveChangesAsync();

            var repository = new SightRepository(context);

            await repository.AddLikeToSightAsync(user.Id, sight.Id);
            await repository.AddVisitAsync(user.Id, sight.Id);
            context.ChangeTracker.Clear();

            var withRelations = await repository.GetSightByIdAsync(sight.Id);
            Assert.Single(withRelations!.SightLikes);
            Assert.Single(withRelations.Visits);

            await repository.RemoveLikeFromSightAsync(user.Id, sight.Id);
            await repository.RemoveVisitAsync(user.Id, sight.Id);
            // Edge case: már törölt like/visit újbóli törlése nem dob kivételt
            await repository.RemoveLikeFromSightAsync(user.Id, sight.Id);
            await repository.RemoveVisitAsync(user.Id, sight.Id);
            context.ChangeTracker.Clear();

            var withoutRelations = await repository.GetSightByIdAsync(sight.Id);
            Assert.Empty(withoutRelations!.SightLikes);
            Assert.Empty(withoutRelations.Visits);
        }

        [Fact]
        public async Task Queries_ReturnLikedVisitedAndTopSights()
        {
            await using var database = await TestDatabase.CreateAsync();
            var context = database.Context;
            var user = new User { UserName = "spotter", Email = "spotter@example.com" };
            var otherUser = new User { UserName = "other", Email = "other@example.com" };
            var liked = new Sight { Name = "Liked" };
            var visited = new Sight { Name = "Visited" };
            var popular = new Sight { Name = "Popular" };
            context.AddRange(user, otherUser, liked, visited, popular);
            await context.SaveChangesAsync();

            context.SightLikes.AddRange(
                new SightLike { UserId = user.Id, SightId = liked.Id },
                new SightLike { UserId = user.Id, SightId = popular.Id },
                new SightLike { UserId = otherUser.Id, SightId = popular.Id });
            context.Visits.Add(new Visit { UserId = user.Id, SightId = visited.Id });
            await context.SaveChangesAsync();

            var repository = new SightRepository(context);

            var all = await repository.GetAllSightsAsync();
            var likedSights = await repository.GetLikedSightsByUserIdAsync(user.Id);
            var visitedSights = await repository.GetVisitedSightsByUserIdAsync(user.Id);
            var top = await repository.GetTopSightsByLikesAsync(1);

            Assert.Equal(3, all.Count());
            Assert.Equal(new[] { liked.Id, popular.Id }.Order(), likedSights.Select(s => s.Id).Order());
            Assert.Equal(new[] { visited.Id }, visitedSights.Select(s => s.Id));
            Assert.Equal(new[] { popular.Id }, top.Select(s => s.Id));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(3, 2)]
        public async Task GetTopSightsByLikesAsync_RespectsCount(int count, int expectedCount)
        {
            await using var database = await TestDatabase.CreateAsync();
            database.Context.Sights.AddRange(new Sight { Name = "First" }, new Sight { Name = "Second" });
            await database.Context.SaveChangesAsync();

            var sights = await new SightRepository(database.Context).GetTopSightsByLikesAsync(count);

            Assert.Equal(expectedCount, sights.Count());
        }
    }
}