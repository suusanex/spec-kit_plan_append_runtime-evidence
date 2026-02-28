using Microsoft.Data.Sqlite;
using WpfSqliteSample.Models;
using WpfSqliteSample.Repositories;

namespace WpfSqliteSample.Tests.Repositories;

public class SqliteItemRepositoryTests : IDisposable
{
    private readonly string _tempDirectory;

    public SqliteItemRepositoryTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "WpfSqliteSampleTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDirectory);
    }

    [Fact]
    public async Task AddGetAllDelete_WorksAsExpected()
    {
        var dbPath = Path.Combine(_tempDirectory, "items.db");
        var repository = new SqliteItemRepository(dbPath);

        var first = await repository.AddAsync(new Item
        {
            Title = "first",
            Memo = "memo1",
            CreatedAt = new DateTime(2026, 2, 28, 0, 0, 0, DateTimeKind.Utc)
        });

        var second = await repository.AddAsync(new Item
        {
            Title = "second",
            Memo = "memo2",
            CreatedAt = new DateTime(2026, 2, 28, 0, 1, 0, DateTimeKind.Utc)
        });

        var all = await repository.GetAllAsync();

        Assert.Equal(2, all.Count);
        Assert.Equal(second.Id, all[0].Id);
        Assert.Equal(first.Id, all[1].Id);

        await repository.DeleteAsync(first.Id);
        var remaining = await repository.GetAllAsync();

        Assert.Single(remaining);
        Assert.Equal(second.Id, remaining[0].Id);
    }

    [Fact]
    public void Constructor_CreatesItemsTable()
    {
        var dbPath = Path.Combine(_tempDirectory, "init.db");
        _ = new SqliteItemRepository(dbPath);

        using var connection = new SqliteConnection($"Data Source={dbPath}");
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT COUNT(1) FROM sqlite_master WHERE type = 'table' AND name = 'Items';";

        var count = Convert.ToInt32(command.ExecuteScalar());
        Assert.Equal(1, count);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            try
            {
                Directory.Delete(_tempDirectory, recursive: true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}