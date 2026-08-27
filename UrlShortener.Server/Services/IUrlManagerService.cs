namespace UrlShortener.Server.Services
{
    public interface IUrlManagerService
    {
        Task<string> ShortenUrlAsync(string longUrl);
        Task<string?> GetOriginalUrlAsync(string shortHash);
    }
}