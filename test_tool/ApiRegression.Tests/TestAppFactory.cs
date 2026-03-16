using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ApiRegression.Tests;

public sealed class TestAppFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // chạy Production => không có DeveloperExceptionPage => console sạch
        builder.UseEnvironment("Production");
    }
}