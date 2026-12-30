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

public class UIntVoTests
{
    [Fact]
    public void CanRoundTrip_WithNewtonsoftJsonProvider()
    {
        var vo = NewtonsoftJsonUIntVo.From(3_000_000_000u);

        string serializedVo = NewtonsoftJsonSerializer.SerializeObject(vo);
        string serializedPrimitive = NewtonsoftJsonSerializer.SerializeObject(vo.Value);

        Assert.Equal(serializedPrimitive, serializedVo);

        var deserializedVo = NewtonsoftJsonSerializer.DeserializeObject<NewtonsoftJsonUIntVo>(serializedVo);
        Assert.Equal(vo, deserializedVo);
    }

    [Fact]
    public void CanRoundTrip_WithSystemTextJsonProvider()
    {
        var vo = SystemTextJsonUIntVo.From(3_000_000_000u);

        string serializedVo = SystemTextJsonSerializer.Serialize(vo);
        string serializedPrimitive = SystemTextJsonSerializer.Serialize(vo.Value);

        Assert.Equal(serializedPrimitive, serializedVo);

        var deserializedVo = SystemTextJsonSerializer.Deserialize<SystemTextJsonUIntVo>(serializedVo);
        Assert.Equal(vo, deserializedVo);
    }

    [Fact]
    public void CanRoundTripAsDictionaryKey_WithSystemTextJsonProvider()
    {
        var dict = new Dictionary<SystemTextJsonUIntVo, string> { [SystemTextJsonUIntVo.From(3_000_000_000u)] = "big" };

        string json = SystemTextJsonSerializer.Serialize(dict);
        var deserialized = SystemTextJsonSerializer.Deserialize<Dictionary<SystemTextJsonUIntVo, string>>(json);

        Assert.Equal(dict, deserialized);
    }

    [Fact]
    public void WhenEfCoreValueConverterUsesValueConverter()
    {
        Assert.Equal(typeof(uint), new EfCoreUIntVo.EfCoreValueConverter().ProviderClrType);

        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite(connection)
            .Options;

        var original = new EfCoreTestEntity { Id = EfCoreUIntVo.From(3_000_000_000u) };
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

        var value = Assert.Single(await connection.QueryAsync<DapperUIntVo>("SELECT 3000000000"));
        Assert.Equal(DapperUIntVo.From(3_000_000_000u), value);
    }

    [Fact]
    public void DapperTypeHandler_ThrowsOnOutOfRangeValue()
    {
        var handler = new DapperUIntVo.DapperTypeHandler();
        Assert.Throws<InvalidCastException>(() => handler.Parse(-1));
        Assert.Throws<InvalidCastException>(() => handler.Parse((long)uint.MaxValue + 1));
    }

    [Fact]
    public void WhenLinqToDbValueConverterUsesValueConverter()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var original = new LinqToDbTestEntity { Id = LinqToDbUIntVo.From(3_000_000_000u) };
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
    [InlineData(3_000_000_000u)]
    [InlineData("3000000000")]
    public void TypeConverter_CanConvertToAndFrom(object value)
    {
        var converter = TypeDescriptor.GetConverter(typeof(NoJsonUIntVo));
        var id = converter.ConvertFrom(value);
        Assert.IsType<NoJsonUIntVo>(id);
        Assert.Equal(NoJsonUIntVo.From(3_000_000_000u), id);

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
                        .HasConversion(new EfCoreUIntVo.EfCoreValueConverter())
                        .ValueGeneratedNever();
                });
        }
    }

    public class EfCoreTestEntity
    {
        public required EfCoreUIntVo Id { get; set; }
    }

    public class LinqToDbTestEntity
    {
        [Column(DataType = DataType.UInt32)]
        [ValueConverter(ConverterType = typeof(LinqToDbUIntVo.LinqToDbValueConverter))]
        public required LinqToDbUIntVo Id { get; set; }
    }
}
