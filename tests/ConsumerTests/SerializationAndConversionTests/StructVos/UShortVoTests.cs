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

public class UShortVoTests
{
    [Fact]
    public void CanRoundTrip_WithNewtonsoftJsonProvider()
    {
        var vo = NewtonsoftJsonUShortVo.From(50000);

        string serializedVo = NewtonsoftJsonSerializer.SerializeObject(vo);
        string serializedPrimitive = NewtonsoftJsonSerializer.SerializeObject(vo.Value);

        Assert.Equal(serializedPrimitive, serializedVo);

        var deserializedVo = NewtonsoftJsonSerializer.DeserializeObject<NewtonsoftJsonUShortVo>(serializedVo);
        Assert.Equal(vo, deserializedVo);
    }

    [Fact]
    public void CanRoundTrip_WithSystemTextJsonProvider()
    {
        var vo = SystemTextJsonUShortVo.From(50000);

        string serializedVo = SystemTextJsonSerializer.Serialize(vo);
        string serializedPrimitive = SystemTextJsonSerializer.Serialize(vo.Value);

        Assert.Equal(serializedPrimitive, serializedVo);

        var deserializedVo = SystemTextJsonSerializer.Deserialize<SystemTextJsonUShortVo>(serializedVo);
        Assert.Equal(vo, deserializedVo);
    }

    [Fact]
    public void CanRoundTripAsDictionaryKey_WithSystemTextJsonProvider()
    {
        var dict = new Dictionary<SystemTextJsonUShortVo, string> { [SystemTextJsonUShortVo.From(50000)] = "port" };

        string json = SystemTextJsonSerializer.Serialize(dict);
        var deserialized = SystemTextJsonSerializer.Deserialize<Dictionary<SystemTextJsonUShortVo, string>>(json);

        Assert.Equal(dict, deserialized);
    }

    [Fact]
    public void WhenEfCoreValueConverterUsesValueConverter()
    {
        Assert.Equal(typeof(ushort), new EfCoreUShortVo.EfCoreValueConverter().ProviderClrType);

        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite(connection)
            .Options;

        var original = new EfCoreTestEntity { Id = EfCoreUShortVo.From(50000) };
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

        var value = Assert.Single(await connection.QueryAsync<DapperUShortVo>("SELECT 50000"));
        Assert.Equal(DapperUShortVo.From(50000), value);
    }

    [Fact]
    public void DapperTypeHandler_ThrowsOnOutOfRangeValue()
    {
        var handler = new DapperUShortVo.DapperTypeHandler();
        Assert.Throws<InvalidCastException>(() => handler.Parse(-1));
        Assert.Throws<InvalidCastException>(() => handler.Parse(70000));
    }

    [Fact]
    public void WhenLinqToDbValueConverterUsesValueConverter()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var original = new LinqToDbTestEntity { Id = LinqToDbUShortVo.From(50000) };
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
    [InlineData((ushort)50000)]
    [InlineData("50000")]
    public void TypeConverter_CanConvertToAndFrom(object value)
    {
        var converter = TypeDescriptor.GetConverter(typeof(NoJsonUShortVo));
        var id = converter.ConvertFrom(value);
        Assert.IsType<NoJsonUShortVo>(id);
        Assert.Equal(NoJsonUShortVo.From(50000), id);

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
                        .HasConversion(new EfCoreUShortVo.EfCoreValueConverter())
                        .ValueGeneratedNever();
                });
        }
    }

    public class EfCoreTestEntity
    {
        public required EfCoreUShortVo Id { get; set; }
    }

    public class LinqToDbTestEntity
    {
        [Column(DataType = DataType.UInt16)]
        [ValueConverter(ConverterType = typeof(LinqToDbUShortVo.LinqToDbValueConverter))]
        public required LinqToDbUShortVo Id { get; set; }
    }
}
