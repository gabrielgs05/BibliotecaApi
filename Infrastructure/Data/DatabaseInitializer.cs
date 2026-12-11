using Dapper;

namespace BibliotecaApi.Infrastructure.Data;


// Aplica, de forma idempotente, os ajustes de schema exigidos pela aplicação.
// Roda na inicialização, então funciona mesmo com um Biblioteca.db antigo.

public static class DatabaseInitializer
{
    public static void Initialize(ILogger logger)
    {
        using var session = new DbSession(ConfigurationHelper.GetConfiguration());
        var connection = session.Connection;

        // Marcação de atraso ativo do usuário (desafio 6)
        var colunas = connection.Query<string>("SELECT name FROM pragma_table_info('Usuarios')").ToList();
        if (!colunas.Contains("possui_atraso", StringComparer.OrdinalIgnoreCase))
        {
            connection.Execute("ALTER TABLE Usuarios ADD COLUMN possui_atraso INTEGER NOT NULL DEFAULT 0");
            logger.LogInformation("Coluna Usuarios.possui_atraso criada.");
        }

        // Garante unicidade de CPF no banco (a checagem da aplicação sozinha tem corrida)
        try
        {
            connection.Execute("CREATE UNIQUE INDEX IF NOT EXISTS ux_usuarios_cpf ON Usuarios(cpf)");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Não foi possível criar o índice único de CPF (há CPFs duplicados na base?).");
        }
    }
}
