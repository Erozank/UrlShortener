CREATE KEYSPACE IF NOT EXISTS url_shortener
WITH REPLICATION = { 'class' : 'SimpleStrategy', 'replication_factor' : 2 };

CREATE TABLE url_shortener.urls_by_hash (
    short_hash text,
    original_url text,
    created_at timestamp,
    PRIMARY KEY (short_hash)
);

CREATE TABLE url_shortener.urls_by_original_url (
    original_url_hash text,
    original_url text,
    short_hash text,
    PRIMARY KEY (original_url_hash)
);