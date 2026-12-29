using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using SeedGenerator;
using Serilog;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var paths = ProjectPaths.Discover();
var services = new ServiceCollection();
services.AddSingleton(paths);
services.AddSingleton<ILogger>(_ => new LoggerConfiguration()
    .WriteTo.File(Path.Combine(paths.LogDirectory, "SeedGenerator-.log"),
        rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14, shared: true)
    .CreateLogger());
services.AddSingleton<DataGenerator>();
services.AddSingleton<SeedScript>();
services.AddSingleton<SeedDatabase>();
services.AddSingleton<DatabaseBrowser>();
services.AddSingleton<Application>();

await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
{
    ValidateOnBuild = true,
    ValidateScopes = true
});
return await provider.GetRequiredService<Application>().RunAsync(args);
