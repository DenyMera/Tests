var builder = DistributedApplication.CreateBuilder(args);

builder.AddSqlServer("bdserver-test").WithLifetime(ContainerLifetime.Persistent).AddDatabase("bd");

builder.Build().Run();
