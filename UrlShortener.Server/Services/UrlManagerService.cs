using UrlShortener.Server.Repository;

namespace UrlShortener.Server.Services
{
    public class UrlManagerService(IRedisBloomService redisBloomService, IUrlRepository urlRepository) : IUrlManagerService
    {
        private readonly IRedisBloomService _bloomService = redisBloomService;
        private readonly IUrlRepository _urlRepository = urlRepository;

        public async Task<string> ShortenUrlAsync(string longUrl)
        {
            string candidateHash = UrlHasher.Generate7CharHash(longUrl);
            int attempts = 0;

            while (attempts < 5)
            {
                bool isFree = await _bloomService.CheckAndAddHashAsync(candidateHash);

                if (isFree)
                {
                    await _urlRepository.AddUrlAsync(longUrl, candidateHash);
                    return candidateHash;
                }

                attempts++;
                string saltedUrl = $"{longUrl}_{attempts}";
                candidateHash = UrlHasher.Generate7CharHash(saltedUrl);
            }

            throw new Exception("Cannot generate unique hash after multiple attempts.");
        }

        public async Task<string?> GetOriginalUrlAsync(string shortHash)
        {
            return await _urlRepository.GetUrlByShortHashAsync(shortHash);
        }

    }
}
