namespace UrlShortener.Server.Services
{
    public class RedisBloomInitializerHostedService : IHostedService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<RedisBloomInitializerHostedService> _logger;

        public RedisBloomInitializerHostedService(
            IServiceScopeFactory scopeFactory,
            ILogger<RedisBloomInitializerHostedService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Verifying and initializing Bloom Filter in Redis...");

            using (IServiceScope scope = _scopeFactory.CreateScope())
            {
                var bloomService = scope.ServiceProvider.GetRequiredService<IRedisBloomService>();
                await bloomService.InitializeFilterAsync();
            }

            _logger.LogInformation("Bloom Filter ready.");
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
