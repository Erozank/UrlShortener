namespace UrlShortener.Server.Repository
{
    public interface IUrlRepository
    {
        Task AddUrlAsync(string originalUrl, string shortHash);
        Task<string?> GetUrlByShortHashAsync(string shortHash);
    }
}