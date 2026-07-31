using System;
using Apex.Common.Constants;
using StackExchange.Redis;

namespace Apex.Infrastructure.Caching
{
    public class RedisCacheService : ICacheService
    {
        private readonly IDatabase _database;
        private readonly TimeSpan _defaultExpiry = TimeSpan.FromMinutes(30);

        public RedisCacheService(string connectionString)
        {
            // TODO(2020): connection multiplexer should be singleton
            var mux = ConnectionMultiplexer.Connect(connectionString ?? "localhost:6379");
            _database = mux.GetDatabase();
        }

        public T Get<T>(string key)
        {
            var value = _database.StringGet(AppConstants.CacheKeyPrefix + key);
            if (value.IsNullOrEmpty)
            {
                return default(T);
            }

            return Newtonsoft.Json.JsonConvert.DeserializeObject<T>(value);
        }

        public void Set<T>(string key, T value, TimeSpan? expiry = null)
        {
            var serialized = Newtonsoft.Json.JsonConvert.SerializeObject(value);
            _database.StringSet(AppConstants.CacheKeyPrefix + key, serialized, expiry ?? _defaultExpiry);
        }

        public void Remove(string key)
        {
            _database.KeyDelete(AppConstants.CacheKeyPrefix + key);
        }

        public bool Exists(string key)
        {
            return _database.KeyExists(AppConstants.CacheKeyPrefix + key);
        }
    }
}
