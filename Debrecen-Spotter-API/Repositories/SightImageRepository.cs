using DebrecenSpotter.Api.Data;
using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DebrecenSpotter.Api.Repositories
{
    public class SightImageRepository : ISightImageRepository
    {
        private readonly AppDbContext _dbContext;

        public SightImageRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task CreateSightImageAsync(SightImage sightImage)
        {
            await _dbContext.SightImages.AddAsync(sightImage);
            await _dbContext.SaveChangesAsync();
        }

        public async Task DeleteSightImageAsync(SightImage sightImage)
        {
            _dbContext.SightImages.Remove(sightImage);
            await _dbContext.SaveChangesAsync();
        }

        public async Task DeleteSightImageByIdAsync(int id)
        {
            await _dbContext.SightImages
                .Where(sg => sg.Id == id)
                .ExecuteDeleteAsync();
        }

        public async Task UpdateSightImageAsync(SightImage sightImage)
        {
            _dbContext.SightImages.Update(sightImage);
            await _dbContext.SaveChangesAsync();
        }

        public async Task<SightImage?> GetSightImageByIdAsync(int id)
        {
            return await _dbContext.SightImages.FindAsync(id);
        }

        public async Task<IEnumerable<SightImage>> GetAllPicturesBySightIdAsync(int sightId)
        {
            return await _dbContext.SightImages
                .Where(sg => sg.SightId == sightId)
                .ToListAsync();
        }

        public async Task<IEnumerable<SightImage>> GetLatestPicturesAsync(int count)
        {
            return await _dbContext.SightImages
                .OrderByDescending(sg => sg.TimeOfCreation)
                .Take(count)
                .ToListAsync();
        }
        public async Task<IEnumerable<SightImage>> GetLatestPicturesBySightIdAsync(int count, int sightId)
        {
            return await _dbContext.SightImages
                .Where(sg => sg.SightId == sightId)
                .OrderByDescending(sg => sg.TimeOfCreation)
                .Take(count)
                .ToListAsync();
        }
    }
}