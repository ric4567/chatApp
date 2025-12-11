using ChatApp.Domain.Interfaces;
using ChatApp.Infrastructure.Data;
using ChatApp.Tests.Helpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ChatApp.Tests.Integration;

public class WebApplicationFactoryFixture : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings__DefaultConnection"] = "Host=localhost;Database=chatapp_test;Username=postgres;Password=postgres",
                ["ConnectionStrings__RabbitMQ"] = "amqp://guest:guest@localhost:5672/",
                ["Jwt__Secret"] = "TestSecretKeyForTestingOnly12345678901234567890",
                ["Jwt__Issuer"] = "ChatApp",
                ["Jwt__Audience"] = "ChatApp",
                ["SkipRabbitMQ"] = "true",
                ["SkipHealthChecks"] = "true",
                ["SkipHostedServices"] = "true",
                ["SkipDatabaseMigration"] = "true"
            });
        });

        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));

            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseInMemoryDatabase("TestDb");
            });

            var messageBusDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(IMessageBus));

            if (messageBusDescriptor != null)
            {
                services.Remove(messageBusDescriptor);
            }

            services.AddSingleton<IMessageBus, MockMessageBus>();

            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Database.EnsureCreated();
        });
    }
}