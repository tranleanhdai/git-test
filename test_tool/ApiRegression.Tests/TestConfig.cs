using Microsoft.Extensions.Configuration;

namespace ApiRegression.Tests;

public static class TestConfig
{
    private static readonly IConfigurationRoot _config =
        new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();

    public static string BaseUrl => _config["Api:BaseUrl"]
        ?? throw new InvalidOperationException("Missing Api:BaseUrl in appsettings.json");
}