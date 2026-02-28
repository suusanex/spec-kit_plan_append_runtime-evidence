using Dapper;
using Microsoft.Data.Sqlite;
using System.Globalization;
using System.IO;
using WpfSqliteSample.Models;

namespace WpfSqliteSample.Repositories;

public class SqliteItemRepository : IItemRepository
{
    private readonly string _connectionString;

    public SqliteItemRepository(string? databasePath = null)
    {
        var dbPath = databasePath ?? GetDefaultDatabasePath();
        var appDirectory = Path.GetDirectoryName(dbPath)
            ?? throw new InvalidOperationException("Database directory could not be determined.");
        Directory.CreateDirectory(appDirectory);

        _connectionString = $"Data Source={dbPath};Pooling=False";

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        connection.Execute(
            """
            CREATE TABLE IF NOT EXISTS Items (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                Memo TEXT,
                CreatedAt TEXT NOT NULL
            );
            """);
    }

    public async Task<IReadOnlyList<Item>> GetAllAsync()
    {
        const string sql =
            """
            SELECT Id, Title, Memo, CreatedAt
            FROM Items
            ORDER BY CreatedAt DESC;
            """;

        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync().ConfigureAwait(false);
        var rows = await connection.QueryAsync<ItemRow>(sql).ConfigureAwait(false);

        return rows.Select(MapFromRow).ToList();
    }

    public async Task<Item> AddAsync(Item item)
    {
        const string sql =
            """
            INSERT INTO Items (Title, Memo, CreatedAt)
            VALUES (@Title, @Memo, @CreatedAt);
            SELECT last_insert_rowid();
            """;

        var createdAtUtc = item.CreatedAt == default ? DateTime.UtcNow : item.CreatedAt.ToUniversalTime();

        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync().ConfigureAwait(false);
        var id = await connection.ExecuteScalarAsync<long>(sql, new
        {
            item.Title,
            item.Memo,
            CreatedAt = createdAtUtc.ToString("O", CultureInfo.InvariantCulture)
        }).ConfigureAwait(false);

        return new Item
        {
            Id = (int)id,
            Title = item.Title,
            Memo = item.Memo,
            CreatedAt = createdAtUtc
        };
    }

    public async Task DeleteAsync(int id)
    {
        const string sql = "DELETE FROM Items WHERE Id = @id;";

        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync(sql, new { id }).ConfigureAwait(false);
    }

    private static string GetDefaultDatabasePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var appDirectory = Path.Combine(appData, "WpfSqliteSample");
        return Path.Combine(appDirectory, "data.db");
    }

    private static Item MapFromRow(ItemRow row)
    {
        return new Item
        {
            Id = row.Id,
            Title = row.Title,
            Memo = row.Memo,
            CreatedAt = DateTime.Parse(row.CreatedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
        };
    }

    private sealed class ItemRow
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? Memo { get; set; }

        public string CreatedAt { get; set; } = string.Empty;
    }
}