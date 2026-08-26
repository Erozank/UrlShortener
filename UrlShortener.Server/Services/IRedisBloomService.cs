namespace UrlShortener.Server.Services
{
    public interface IRedisBloomService
    {
        Task<bool> CheckAndAddHashAsync(string shortHash);
        Task InitializeFilterAsync();
    }
}