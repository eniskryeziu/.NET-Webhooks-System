var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddPostgres("postgres").WithDataVolume().WithPgAdmin().AddDatabase("webhook");

builder.AddProject<Projects.Webhooks>("webhooks")
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();
