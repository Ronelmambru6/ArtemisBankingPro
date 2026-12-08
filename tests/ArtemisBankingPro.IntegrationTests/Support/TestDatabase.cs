using ArtemisBankingPro.Infrastructure.Persistence.Contexts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ArtemisBankingPro.IntegrationTests.Support;

/// <summary>
/// Base de datos SQLite en memoria con el esquema real de EF Core (índices únicos, llaves foráneas y
/// restricciones CHECK). La conexión se mantiene abierta mientras vive el objeto; cada prueba crea el suyo.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<ApplicationContext> _options;

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<ApplicationContext>().UseSqlite(_connection).Options;

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    /// <summary>Contexto nuevo sobre la misma base. Usar uno distinto para verificar demuestra que los datos se persistieron.</summary>
    public ApplicationContext CreateContext() => new SqliteApplicationContext(_options);

    /// <summary>Guarda las entidades con un contexto propio y las deja listas (con Id) para las pruebas.</summary>
    public void Seed(params object[] entities)
    {
        using var context = CreateContext();
        context.AddRange(entities);
        context.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();
}

/// <summary>
/// SQLite no puede ordenar ni sumar columnas decimal (las guarda como texto). En las pruebas los montos se
/// guardan como double; el modelo, las relaciones y las restricciones son exactamente los de producción.
/// </summary>
public sealed class SqliteApplicationContext(DbContextOptions<ApplicationContext> options) : ApplicationContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<decimal>().HaveConversion<double>();
    }
}
