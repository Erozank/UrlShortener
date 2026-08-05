using System;


namespace UrlShortener.Server.Repository
{
    public class UrlRepository
    {
        private readonly Cassandra.ISession _session;

        public UrlRepository(Cassandra.ISession session)
        {
            _session = session;
        }

        public async Task AddUrl(string originalUrlHash, string originalUrl, string shortHash)
        {
            var now = DateTimeOffset.UtcNow;

            var batch = new Cassandra.BatchStatement();

            // Prepare insert for urls_by_hash table
            var insertByHashQuery = @"INSERT INTO url_shortener.urls_by_hash 
                (short_hash, original_url, created_at) 
                VALUES (?, ?, ?)";
            batch.Add(_session.Prepare(insertByHashQuery)
                .Bind(shortHash, originalUrl, now));

            // Prepare insert for urls_by_original_url table
            var insertByOriginalUrlQuery = @"INSERT INTO url_shortener.urls_by_original_url 
                (original_url_hash, original_url, short_hash) 
                VALUES (?, ?, ?)";
            batch.Add(_session.Prepare(insertByOriginalUrlQuery)
                .Bind(originalUrlHash, originalUrl, shortHash));

            // Execute batch
            await _session.ExecuteAsync(batch);
        }

        public async Task<string?> GetUrlByShortHash(string shortHash)
        {
            var query = @"SELECT original_url FROM url_shortener.urls_by_hash 
                WHERE short_hash = ?";
            var preparedStatement = _session.Prepare(query);
            var result = await _session.ExecuteAsync(preparedStatement.Bind(shortHash));

            var row = result.FirstOrDefault();
            return row?.GetValue<string>("original_url");
        }

        public async Task<string?> GetShortHashByOriginalUrlHash(string originalUrlHash)
        {
            var query = @"SELECT short_hash FROM url_shortener.urls_by_original_url 
                WHERE original_url_hash = ?";
            var preparedStatement = _session.Prepare(query);
            var result = await _session.ExecuteAsync(preparedStatement.Bind(originalUrlHash));

            var row = result.FirstOrDefault();
            return row?.GetValue<string>("short_hash");
        }
    }
}
