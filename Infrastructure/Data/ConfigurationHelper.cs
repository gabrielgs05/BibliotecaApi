namespace BibliotecaApi.Infrastructure.Data;

public static class ConfigurationHelper
{
    public static IConfiguration GetConfiguration()
    {
        return new ConfigurationBuilder()
            .AddJsonFile("appsettings.json")
            .AddEnvironmentVariables() // permite sobrescrever ConnectionStrings__Database e Auth__ApiToken (ex.: Docker)
            .Build();
    }
}