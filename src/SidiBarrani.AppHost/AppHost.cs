using System.IO;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;

// Development: server and app together, both with live reload. In operation the server hands out the app as well (Dockerfile, deploy/).
IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);
string sources = Path.Combine(builder.AppHostDirectory, "..", "..");

IResourceBuilder<DotnetProjectResource> server = builder.AddDotnetProject(
    "server",
    Path.Combine(sources, "src", "SidiBarrani.Server", "SidiBarrani.Server.csproj"));

builder.AddJavaScriptApp("app", Path.Combine(sources, "app"), "start")
    .WithNpm()
    .WithReference(server)
    .WaitFor(server)
    .WithHttpEndpoint(port: 4200, targetPort: 4200, isProxied: false)
    .WithExternalHttpEndpoints();

builder.Build().Run();
