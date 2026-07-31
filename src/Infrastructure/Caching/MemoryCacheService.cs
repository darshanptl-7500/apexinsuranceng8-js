using System;
using System.Runtime.Caching;
using Apex.Common.Constants;

namespace Apex.Infrastructure.Caching
{
    public class MemoryCacheService : ICacheService
    {
        private static readonly ObjectCache Cache = MemoryCache.Default;
        private readonly TimeSpan _defaultExpiry = TimeSpan.FromMinutes(15);

        public T Get<T>(string key)
        {
            var fullKey = AppConstants.CacheKeyPrefix + key;
            var value = Cache.Get(fullKey);
            if (value == null)
            {
                return default(T);
            }

            return (T)value;
        }

        public void Set<T>(string key, T value, TimeSpan? expiry = null)
        {
            var fullKey = AppConstants.CacheKeyPrefix + key;
            Cache.Set(fullKey, value, DateTimeOffset.UtcNow.Add(expiry ?? _defaultExpiry));
        }

        public void Remove(string key)
        {
            Cache.Remove(AppConstants.CacheKeyPrefix + key);
        }

        public bool Exists(string key)
        {
            return Cache.Contains(AppConstants.CacheKeyPrefix + key);
        }
    }
}
