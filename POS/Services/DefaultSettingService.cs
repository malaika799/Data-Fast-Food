using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using POS.Data;
using POS.Models;

namespace POS.Services
{
    public interface IDefaultSettingService
    {
        Task<DefaultSetting> GetDefaultSettingAsync();
        Task RefreshDefaultSettingCacheAsync();
    }

    public class DefaultSettingService : IDefaultSettingService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMemoryCache _cache;
        private readonly ILogger<DefaultSettingService> _logger;
        private readonly IConfiguration _configuration;
        private readonly TimeSpan _cacheDuration;
        private const string DefaultSettingCacheKey = "DefaultSetting";

        public DefaultSettingService(
            ApplicationDbContext context,
            IMemoryCache cache,
            ILogger<DefaultSettingService> logger,
            IConfiguration configuration)
        {
            _context = context;
            _cache = cache;
            _logger = logger;
            _configuration = configuration;

            // Fetch cache duration from configuration
            _cacheDuration = TimeSpan.FromMinutes(_configuration.GetValue("AppSettings:DefaultSettingCacheDurationMinutes", 10));
        }

        public async Task<DefaultSetting> GetDefaultSettingAsync()
        {
            if (!_cache.TryGetValue(DefaultSettingCacheKey, out DefaultSetting? defaultSetting))
            {
                try
                {
                    // Fetch DefaultSetting from the database, including the related Currency entity
                    defaultSetting = await _context.DefaultSettings
                        .Include(ds => ds.Currency)
                        .Include(ds => ds.Customer)
                        .FirstOrDefaultAsync();

                    // Cache the data if it is found
                    if (defaultSetting != null)
                    {
                        _cache.Set(DefaultSettingCacheKey, defaultSetting, _cacheDuration);
                    }
                    else
                    {
                        _logger.LogWarning("DefaultSetting not found in the database.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error retrieving DefaultSetting from the database.");
                    throw; // Re-throw or handle as needed
                }
            }

            return defaultSetting;
        }


        public async Task RefreshDefaultSettingCacheAsync()
        {
            _cache.Remove(DefaultSettingCacheKey);  // Clear existing cache
            await GetDefaultSettingAsync(); // Re-fetch and cache the latest data
        }
    }
}
