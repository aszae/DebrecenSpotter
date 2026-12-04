using System.Text.Json;
using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Api.Exceptions;
using DebrecenSpotter.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DebrecenSpotter.Tests
{
    public class GlobalExceptionHandlerTests
    {
        public static IEnumerable<object[]> ExceptionCases =>
        [
            [new ArgumentException("invalid input"), StatusCodes.Status400BadRequest, "Bad Request", "invalid input"],
            [new ConflictException("already exists"), StatusCodes.Status409Conflict, "Conflict", "already exists"],
            [new KeyNotFoundException("not found"), StatusCodes.Status404NotFound, "Not Found", "not found"],
            [new UnauthorizedAccessException("unauthorized"), StatusCodes.Status401Unauthorized, "Unauthorized", "unauthorized"],
            [new ForbiddenException("forbidden"), StatusCodes.Status403Forbidden, "Forbidden", "forbidden"],
            [new InvalidOperationException("internal detail"), StatusCodes.Status500InternalServerError, "Internal Server Error", "An unexpected error occurred."],
            [new DbUpdateException("database failure"), StatusCodes.Status500InternalServerError, "Internal Server Error", "An unexpected error occurred."]
        ];

        [Theory]
        [MemberData(nameof(ExceptionCases))]
        public async Task TryHandleAsync_WritesExpectedProblemDetails(
            Exception exception,
            int expectedStatus,
            string expectedTitle,
            string expectedDetail)
        {
            var (handled, context, problem) = await HandleAsync(exception);

            Assert.True(handled);
            Assert.Equal(expectedStatus, context.Response.StatusCode);
            Assert.StartsWith("application/json", context.Response.ContentType);
            Assert.Equal(expectedStatus, problem.Status);
            Assert.Equal(expectedTitle, problem.Title);
            Assert.Equal(expectedDetail, problem.Detail);
        }

        [Fact]
        public async Task TryHandleAsync_MapsSqliteUniqueConstraintViolationToConflict()
        {
            await using var database = await TestDatabase.CreateAsync();
            database.Context.Users.Add(new User { UserName = "duplicate", Email = "first@example.com" });
            await database.Context.SaveChangesAsync();
            database.Context.Users.Add(new User { UserName = "duplicate", Email = "second@example.com" });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => database.Context.SaveChangesAsync());
            var (handled, context, problem) = await HandleAsync(exception);

            Assert.True(handled);
            Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
            Assert.Equal("Conflict", problem.Title);
            Assert.Equal(exception.Message, problem.Detail);
        }

        [Fact]
        public async Task TryHandleAsync_MapsSqliteForeignKeyViolationToInternalServerError()
        {
            await using var database = await TestDatabase.CreateAsync();
            database.Context.Spottings.Add(new Spotting
            {
                UserId = 999, // Nem létező User -> SQLite FOREIGN KEY hiba (787), nem UNIQUE (2067)
                ImagePath = "img.webp",
                TimeOfCreation = DateTime.UtcNow
            });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => database.Context.SaveChangesAsync());
            var (handled, context, problem) = await HandleAsync(exception);

            Assert.True(handled);
            Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
            Assert.Equal("Internal Server Error", problem.Title);
            Assert.Equal("An unexpected error occurred.", problem.Detail);
        }

        private static async Task<(bool Handled, DefaultHttpContext Context, ProblemDetails Problem)> HandleAsync(
            Exception exception)
        {
            await using var body = new MemoryStream();
            var context = new DefaultHttpContext();
            context.Response.Body = body;

            var handled = await new GlobalExceptionHandler()
                .TryHandleAsync(context, exception, CancellationToken.None);

            body.Position = 0;
            var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
                body,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            Assert.NotNull(problem);
            return (handled, context, problem);
        }
    }
}