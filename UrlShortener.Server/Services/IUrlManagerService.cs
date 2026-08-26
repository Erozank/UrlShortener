namespace UrlShortener.Server.Services
{
    public interface IUrlManagerService
    {
        Task<string> ShortenUrlAsync(string longUrl);
    }
}