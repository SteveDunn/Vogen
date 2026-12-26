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

public class TimeSpanVoTests
{
    private static readonly TimeSpan TestValue = new(1, 2, 3, 4, 567);

    [Fact]
    public void CanRoundTrip_WithNewtonsoftJsonProvider()
    {
        var vo = NewtonsoftJsonTimeSpanVo.From(TestValue);

        string serializedVo = NewtonsoftJsonSerializer.SerializeObject(vo);
        string serializedPrimitive = NewtonsoftJsonSerializer.SerializeObject(vo.Value);

        Assert.Equal(serializedPrimitive, serializedVo);

        var deserializedVo = NewtonsoftJsonSerializer.DeserializeObject<NewtonsoftJsonTimeSpanVo>(serializedVo);
        Assert.Equal(vo, deserializedVo);
    }

    [Fact]
    public void CanRoundTrip_WithSystemTextJsonProvider()
    {
        var vo = SystemTextJsonTimeSpanVo.From(TestValue);

        string serializedVo = SystemTextJsonSerializer.Serialize(vo);
        string serializedPrimitive = SystemTextJsonSerializer.Serialize(vo.Value);

        Assert.Equal(serializedPrimitive, serializedVo);

        var deserializedVo = SystemTextJsonSerializer.Deserialize<SystemTextJsonTimeSpanVo>(serializedVo);
        Assert.Equal(vo, deserializedVo);
    }

    [Fact]
    public void CanRoundTripAsDictionaryKey_WithSystemTextJsonProvider()
    {
        var dict = new Dictionary<SystemTextJsonTimeSpanVo, string> { [SystemTextJsonTimeSpanVo.From(TestValue)] = "duration" };

        string json = SystemTextJsonSerializer.Serialize(dict);
        var deserialized = SystemTextJsonSerializer.Deserialize<Dictionary<SystemTextJsonTimeSpanVo, string>>(json);

        Assert.Equal(dict, deserialized);
    }

    [Fact]
    public void WhenEfCoreValueConverterUsesValueConverter()
    {
        Assert.Equal(typeof(TimeSpan), new EfCoreTimeSpanVo.EfCoreValueConverter().ProviderClrType);

        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite(connection)
            .Options;

        var original = new EfCoreTestEntity { Id = EfCoreTimeSpanVo.From(TestValue) };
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

        var value = Assert.Single(await connection.QueryAsync<DapperTimeSpanVo>("SELECT '1.02:03:04.5670000'"));
        Assert.Equal(DapperTimeSpanVo.From(TestValue), value);
    }

    [Fact]
    public void WhenLinqToDbValueConverterUsesValueConverter()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var original = new LinqToDbTestEntity { Id = LinqToDbTimeSpanVo.From(TestValue) };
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

    [Fact]
    public void TypeConverter_CanConvertToAndFrom_TimeSpanAndString()
    {
        var converter = TypeDescriptor.GetConverter(typeof(NoJsonTimeSpanVo));

        var fromTs = converter.ConvertFrom(TestValue);
        Assert.IsType<NoJsonTimeSpanVo>(fromTs);
        Assert.Equal(NoJsonTimeSpanVo.From(TestValue), fromTs);
        Assert.Equal(TestValue, converter.ConvertTo(fromTs, typeof(TimeSpan)));

        const string text = "1.02:03:04.5670000";
        var fromString = converter.ConvertFrom(text);
        Assert.IsType<NoJsonTimeSpanVo>(fromString);
        Assert.Equal(NoJsonTimeSpanVo.From(TestValue), fromString);
        Assert.Equal(text, converter.ConvertTo(fromString, typeof(string)));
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
                        .HasConversion(new EfCoreTimeSpanVo.EfCoreValueConverter())
                        .ValueGeneratedNever();
                });
        }
    }

    public class EfCoreTestEntity
    {
        public required EfCoreTimeSpanVo Id { get; set; }
    }

    public class LinqToDbTestEntity
    {
        [Column(DataType = DataType.Int64)]
        [ValueConverter(ConverterType = typeof(LinqToDbTimeSpanVo.LinqToDbValueConverter))]
        public required LinqToDbTimeSpanVo Id { get; set; }
    }
}
