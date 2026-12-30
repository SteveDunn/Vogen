#nullable disable
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using LinqToDB;
using LinqToDB.Data;
using LinqToDB.DataProvider.SQLite;
using LinqToDB.Mapping;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vogen.IntegrationTests.TestTypes.StructVos;
using NewtonsoftJsonSerializer = Newtonsoft.Json.JsonConvert;
using SystemTextJsonSerializer = System.Text.Json.JsonSerializer;

namespace Vogen.IntegrationTests.SerializationAndConversionTests.StructVos;

public class ULongVoTests
{
    private const ulong TestValue = 12_000_000_000_000_000_000ul;

    [Fact]
    public void CanRoundTrip_WithNewtonsoftJsonProvider()
    {
        var vo = NewtonsoftJsonULongVo.From(TestValue);

        string serializedVo = NewtonsoftJsonSerializer.SerializeObject(vo);
        string serializedPrimitive = NewtonsoftJsonSerializer.SerializeObject(vo.Value);

        Assert.Equal(serializedPrimitive, serializedVo);

        var deserializedVo = NewtonsoftJsonSerializer.DeserializeObject<NewtonsoftJsonULongVo>(serializedVo);
        Assert.Equal(vo, deserializedVo);
    }

    [Fact]
    public void CanRoundTrip_WithSystemTextJsonProvider()
    {
        var vo = SystemTextJsonULongVo.From(TestValue);

        string serializedVo = SystemTextJsonSerializer.Serialize(vo);
        string serializedPrimitive = SystemTextJsonSerializer.Serialize(vo.Value);

        Assert.Equal(serializedPrimitive, serializedVo);

        var deserializedVo = SystemTextJsonSerializer.Deserialize<SystemTextJsonULongVo>(serializedVo);
        Assert.Equal(vo, deserializedVo);
    }

    [Fact]
    public void CanRoundTripAsDictionaryKey_WithSystemTextJsonProvider()
    {
        var dict = new Dictionary<SystemTextJsonULongVo, string> { [SystemTextJsonULongVo.From(TestValue)] = "huge" };

        string json = SystemTextJsonSerializer.Serialize(dict);
        var deserialized = SystemTextJsonSerializer.Deserialize<Dictionary<SystemTextJsonULongVo, string>>(json);

        Assert.Equal(dict, deserialized);
    }

    [Fact]
    public void WhenEfCoreValueConverterUsesValueConverter()
    {
        Assert.Equal(typeof(ulong), new EfCoreULongVo.EfCoreValueConverter().ProviderClrType);

        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite(connection)
            .Options;

        var original = new EfCoreTestEntity { Id = EfCoreULongVo.From(TestValue) };
        using (var context = new TestDbContext(options))
        {
            context.Database.EnsureCreated();
            context.Entities.Add(original);
            context.SaveChanges();
        }
        using (var context = new TestDbContext(options))
        {
            var retrieved = Assert.Single(context.Entities.ToList());
            Assert.Equal(original.Id, retrieved.Id);
        }
    }

    [Fact]
    public async Task WhenDapperValueConverterUsesValueConverter()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var value = Assert.Single(await connection.QueryAsync<DapperULongVo>("SELECT 42"));
        Assert.Equal(DapperULongVo.From(42ul), value);
    }

    [Fact]
    public void DapperTypeHandler_ThrowsOnNegativeValue()
    {
        var handler = new DapperULongVo.DapperTypeHandler();
        Assert.Throws<InvalidCastException>(() => handler.Parse(-1L));
        Assert.Throws<InvalidCastException>(() => handler.Parse(-1));
    }

    [Fact]
    public void WhenLinqToDbValueConverterUsesValueConverter()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        // SQLite INTEGER is signed 64-bit, so use a value <= long.MaxValue for SQLite round-trip.
        var original = new LinqToDbTestEntity { Id = LinqToDbULongVo.From(5_000_000_000ul) };
        using (var context = new DataConnection(
                   SQLiteTools.GetDataProvider("SQLite.MS"),
                   connection,
                   disposeConnection: false))
        {
            context.CreateTable<LinqToDbTestEntity>();
            context.Insert(original);
        }
        using (var context = new DataConnection(
                   SQLiteTools.GetDataProvider("SQLite.MS"),
                   connection,
                   disposeConnection: false))
        {
            var retrieved = Assert.Single(context.GetTable<LinqToDbTestEntity>().ToList());
            Assert.Equal(original.Id, retrieved.Id);
        }
    }

    [Theory]
    [InlineData(12_000_000_000_000_000_000ul)]
    [InlineData("12000000000000000000")]
    public void TypeConverter_CanConvertToAndFrom(object value)
    {
        var converter = TypeDescriptor.GetConverter(typeof(NoJsonULongVo));
        var id = converter.ConvertFrom(value);
        Assert.IsType<NoJsonULongVo>(id);
        Assert.Equal(NoJsonULongVo.From(TestValue), id);

        var reconverted = converter.ConvertTo(id, value.GetType());
        Assert.Equal(value, reconverted);
    }

    public class TestDbContext : DbContext
    {
        public DbSet<EfCoreTestEntity> Entities { get; set; }

        public TestDbContext(DbContextOptions options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder
                .Entity<EfCoreTestEntity>(builder =>
                {
                    builder
                        .Property(x => x.Id)
                        .HasConversion(new EfCoreULongVo.EfCoreValueConverter())
                        .ValueGeneratedNever();
                });
        }
    }

    public class EfCoreTestEntity
    {
        public required EfCoreULongVo Id { get; set; }
    }

    public class LinqToDbTestEntity
    {
        [Column(DataType = DataType.UInt64)]
        [ValueConverter(ConverterType = typeof(LinqToDbULongVo.LinqToDbValueConverter))]
        public required LinqToDbULongVo Id { get; set; }
    }
}
