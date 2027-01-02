using System.Diagnostics.CodeAnalysis;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vogen;

namespace EfCoreNativeAotSample;

public static class Program
{
    public static void Main()
    {
        var dbPath = Path.Combine(Environment.CurrentDirectory, "starsystems.db");

        // EnsureCreated() uses design-time model services which are unsupported under NativeAOT,
        // so create (or recreate) the schema directly via SQLite.
        using (var connection = new SqliteConnection($"Data Source={dbPath}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                DROP TABLE IF EXISTS StarSystems;
                CREATE TABLE StarSystems (
                    Id INTEGER NOT NULL PRIMARY KEY,
                    Name TEXT NOT NULL,
                    SectorId INTEGER NOT NULL,
                    SectorName TEXT NOT NULL
                );
                """;
            command.ExecuteNonQuery();
        }

        using (var db = new StarSystemDbContext(dbPath))
        {
            db.StarSystems.Add(new StarSystem
            {
                Id = StarSystemId.From(42),
                Name = StarSystemName.From("Sol"),
                SectorId = SectorId.From(7),
                SectorName = SectorName.From("Orion Arm"),
            });
            db.SaveChanges();
        }

        // Read the stored row back directly so you can see the persisted values immediately.
        using (var connection = new SqliteConnection($"Data Source={dbPath}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Name, SectorId, SectorName FROM StarSystems;";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                Console.WriteLine($"Row in SQLite: Id={reader.GetInt64(0)}, Name='{reader.GetString(1)}', SectorId={reader.GetInt64(2)}, SectorName='{reader.GetString(3)}'");
            }
        }

        SqliteConnection.ClearAllPools();

        Console.WriteLine($"Database kept at: {dbPath}");
    }
}

// Inner converters via Conversions.EfCoreValueConverter.
// For reference-type VOs wrapping a reference type (like string), use PrimitiveEqualityGeneration.GenerateMethods
// (or Omit) so EF Core's compiled-model null checks (`v == null`) don't hit CS9342 operator ambiguity.
[ValueObject<uint>(conversions: Conversions.EfCoreValueConverter)]
public partial record StarSystemId;

[ValueObject<string>(conversions: Conversions.EfCoreValueConverter, primitiveEqualityGeneration: PrimitiveEqualityGeneration.GenerateMethods)]
public partial record StarSystemName;

// Outer marker converters via [EfCoreConverter<T>].
[ValueObject<uint>(conversions: Conversions.None)]
public partial record SectorId;

[ValueObject<string>(conversions: Conversions.None, primitiveEqualityGeneration: PrimitiveEqualityGeneration.GenerateMethods)]
public partial record SectorName;

[EfCoreConverter<SectorId>]
[EfCoreConverter<SectorName>]
public partial class VogenEfCoreConversions;

public class StarSystem
{
    public required StarSystemId Id { get; set; }
    public required StarSystemName Name { get; set; }
    public required SectorId SectorId { get; set; }
    public required SectorName SectorName { get; set; }
}

public class StarSystemDbContext : DbContext
{
    private readonly string _dbPath;

    public StarSystemDbContext() : this("starsystems.db")
    {
    }

    [UnconditionalSuppressMessage("AOT", "IL3050:Calling members annotated with 'RequiresDynamicCodeAttribute' may break functionality when AOT compiling.", Justification = "EF Core DbContext uses a NativeAOT compiled model.")]
    [UnconditionalSuppressMessage("Trimming", "IL2026:Members annotated with 'RequiresUnreferencedCodeAttribute' require dynamic access otherwise can break functionality when trimming application code", Justification = "EF Core DbContext uses a NativeAOT compiled model.")]
    public StarSystemDbContext(string dbPath) => _dbPath = dbPath;

    public DbSet<StarSystem> StarSystems => Set<StarSystem>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.UseSqlite($"Data Source={_dbPath}");

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.RegisterAllInVogenEfCoreConversions();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StarSystem>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasVogenConversion();
            e.Property(x => x.Name).HasVogenConversion();
        });
    }
}
