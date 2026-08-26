using StackExchange.Redis;
using NRedisStack;
using NRedisStack.RedisStackCommands;

namespace UrlShortener.Server.Services
{
    public class RedisBloomService(IConnectionMultiplexer connection) : IRedisBloomService
    {
        private readonly IDatabase _db = connection.GetDatabase();
        private const string FilterName = "short_hashes_filter";

        public async Task InitializeFilterAsync()
        {
            IBloomCommandsAsync bf = _db.BF();

            bool exists = await _db.KeyExistsAsync(FilterName);
            if (!exists)
            {
                await bf.ReserveAsync(FilterName, 0.001, 10_000_000);
                Console.WriteLine($"Bloom Filter '{FilterName}' created successfully.");
            }
        }

        public async Task<bool> CheckAndAddHashAsync(string shortHash)
        {
            IBloomCommandsAsync bf = _db.BF();

            bool mightExist = await bf.ExistsAsync(FilterName, shortHash);

            if (!mightExist)
            {
                await bf.AddAsync(FilterName, shortHash);

                return true;
            }

            return false;
        }
    }
}
