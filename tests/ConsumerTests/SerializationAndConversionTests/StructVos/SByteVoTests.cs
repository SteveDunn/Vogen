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

public class SByteVoTests
{
    [Fact]
    public void CanRoundTrip_WithNewtonsoftJsonProvider()
    {
        var vo = NewtonsoftJsonSByteVo.From(-42);

        string serializedVo = NewtonsoftJsonSerializer.SerializeObject(vo);
        string serializedPrimitive = NewtonsoftJsonSerializer.SerializeObject(vo.Value);

        Assert.Equal(serializedPrimitive, serializedVo);

        var deserializedVo = NewtonsoftJsonSerializer.DeserializeObject<NewtonsoftJsonSByteVo>(serializedVo);
        Assert.Equal(vo, deserializedVo);
    }

    [Fact]
    public void CanRoundTrip_WithSystemTextJsonProvider()
    {
        var vo = SystemTextJsonSByteVo.From(-42);

        string serializedVo = SystemTextJsonSerializer.Serialize(vo);
        string serializedPrimitive = SystemTextJsonSerializer.Serialize(vo.Value);

        Assert.Equal(serializedPrimitive, serializedVo);

        var deserializedVo = SystemTextJsonSerializer.Deserialize<SystemTextJsonSByteVo>(serializedVo);
        Assert.Equal(vo, deserializedVo);
    }

    [Fact]
    public void CanRoundTripAsDictionaryKey_WithSystemTextJsonProvider()
    {
        var dict = new Dictionary<SystemTextJsonSByteVo, string> { [SystemTextJsonSByteVo.From(-42)] = "answer" };

        string json = SystemTextJsonSerializer.Serialize(dict);
        var deserialized = SystemTextJsonSerializer.Deserialize<Dictionary<SystemTextJsonSByteVo, string>>(json);

        Assert.Equal(dict, deserialized);
    }

    [Fact]
    public void WhenEfCoreValueConverterUsesValueConverter()
    {
        Assert.Equal(typeof(sbyte), new EfCoreSByteVo.EfCoreValueConverter().ProviderClrType);

        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite(connection)
            .Options;

        var original = new EfCoreTestEntity { Id = EfCoreSByteVo.From(-42) };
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

        var value = Assert.Single(await connection.QueryAsync<DapperSByteVo>("SELECT -42"));
        Assert.Equal(DapperSByteVo.From(-42), value);
    }

    [Fact]
    public void DapperTypeHandler_ThrowsOnOutOfRangeValue()
    {
        var handler = new DapperSByteVo.DapperTypeHandler();
        Assert.Throws<InvalidCastException>(() => handler.Parse(200));
        Assert.Throws<InvalidCastException>(() => handler.Parse(-200));
    }

    [Fact]
    public void WhenLinqToDbValueConverterUsesValueConverter()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        // Microsoft.Data.Sqlite reads sbyte via GetByte(), so use a non-negative value for SQLite round-trip.
        var original = new LinqToDbTestEntity { Id = LinqToDbSByteVo.From(42) };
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
    [InlineData((sbyte)-42)]
    [InlineData("-42")]
    public void TypeConverter_CanConvertToAndFrom(object value)
    {
        var converter = TypeDescriptor.GetConverter(typeof(NoJsonSByteVo));
        var id = converter.ConvertFrom(value);
        Assert.IsType<NoJsonSByteVo>(id);
        Assert.Equal(NoJsonSByteVo.From(-42), id);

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
                        .HasConversion(new EfCoreSByteVo.EfCoreValueConverter())
                        .ValueGeneratedNever();
                });
        }
    }

    public class EfCoreTestEntity
    {
        public required EfCoreSByteVo Id { get; set; }
    }

    public class LinqToDbTestEntity
    {
        [Column(DataType = DataType.SByte)]
        [ValueConverter(ConverterType = typeof(LinqToDbSByteVo.LinqToDbValueConverter))]
        public required LinqToDbSByteVo Id { get; set; }
    }
}
