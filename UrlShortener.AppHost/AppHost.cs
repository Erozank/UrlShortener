var builder = DistributedApplication.CreateBuilder(args);

var bloomFilter = builder.AddRedis("bloom-filter")
    .WithDataVolume()
    .WithModule(RedisModules.BloomFilter);

var scylla = builder.AddContainer("scylla-node1", "scylladb/scylla", "latest")
    .WithArgs("--seeds=scylla-node1")
    .WithVolume("scylla_node1_data", "/var/lib/scylla")
    .WithEndpoint(port: 9042, targetPort: 9042, scheme: "cql", name: "scylladb")
    .WithContainerName("scylla-node1");

builder.AddContainer("ini-scylla", "nuvo/docker-cqlsh")
    .WithBindMount("./scylla-config/init.cql", "/init.cql")
    .WithBindMount("./scylla-config/entrypoint.sh", "/entrypoint.sh")
    .WithEntrypoint("/entrypoint.sh")
    .WaitFor(scylla);

var server = builder.AddProject<Projects.UrlShortener_Server>("server")
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints()
    .WithEnvironment("ScyllaDB__Host", scylla.GetEndpoint("scylladb").Property(EndpointProperty.Host))
    .WithEnvironment("ScyllaDB__Port", scylla.GetEndpoint("scylladb").Property(EndpointProperty.Port))
    .WaitFor(scylla)
    .WithReference(bloomFilter)
    .WaitFor(bloomFilter);

var webfrontend = builder.AddViteApp("webfrontend", "../frontend")
    .WithReference(server)
    .WaitFor(server);

server.PublishWithContainerFiles(webfrontend, "wwwroot");

builder.Build().Run();
