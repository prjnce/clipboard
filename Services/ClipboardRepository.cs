using System.Text;
using System.Text.Json;
using ClipboardHistory.Models;
using Microsoft.Data.Sqlite;

namespace ClipboardHistory.Services;

public sealed class ClipboardRepository
{
    private readonly string _connectionString;

    public ClipboardRepository()
    {
        AppPaths.EnsureCreated();
        _connectionString = new SqliteConnectionStringBuilder { DataSource = AppPaths.DatabasePath }.ToString();
    }

    public void Initialize()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS clipboard_items (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                created_at TEXT NOT NULL,
                kind INTEGER NOT NULL,
                title BLOB NULL,
                text BLOB NULL,
                html BLOB NULL,
                image_bytes BLOB NULL,
                preview_text BLOB NULL,
                hash TEXT NOT NULL,
                is_pinned INTEGER NOT NULL DEFAULT 0,
                is_encrypted INTEGER NOT NULL DEFAULT 0
            );
            """;
        command.ExecuteNonQuery();
        EnsureColumns(connection);
        EnsureIndexes(connection);
        MigratePlaintextRows(connection);
    }

    public IReadOnlyList<ClipboardItem> GetRecent(string? query = null, int limit = 300, ClipboardKind? kind = null, bool pinnedOnly = false)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, created_at, kind, title, text, html, image_bytes, preview_text, hash, is_pinned, is_encrypted
            FROM clipboard_items
            ORDER BY is_pinned DESC, created_at DESC
            LIMIT $limit
            """;
        command.Parameters.AddWithValue("$limit", string.IsNullOrWhiteSpace(query) ? limit : Math.Max(limit, 1000));

        using var reader = command.ExecuteReader();
        var items = new List<ClipboardItem>();
        while (reader.Read())
        {
            var item = ReadItem(reader);
            if (kind is not null && item.Kind != kind)
            {
                continue;
            }

            if (pinnedOnly && !item.IsPinned)
            {
                continue;
            }

            if (!MatchesQuery(item, query))
            {
                continue;
            }

            items.Add(item);
            if (items.Count >= limit)
            {
                break;
            }
        }

        return items;
    }

    public IReadOnlyList<ClipboardItem> GetAllForBackup()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, created_at, kind, title, text, html, image_bytes, preview_text, hash, is_pinned, is_encrypted
            FROM clipboard_items
            ORDER BY is_pinned DESC, created_at DESC
            """;

        using var reader = command.ExecuteReader();
        var items = new List<ClipboardItem>();
        while (reader.Read())
        {
            items.Add(ReadItem(reader));
        }

        return items;
    }

    public ClipboardItem? GetById(long id)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, created_at, kind, title, text, html, image_bytes, preview_text, hash, is_pinned, is_encrypted
            FROM clipboard_items
            WHERE id = $id
            """;
        command.Parameters.AddWithValue("$id", id);

        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadItem(reader) : null;
    }

    public string? GetLatestHash()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT hash FROM clipboard_items ORDER BY created_at DESC LIMIT 1";
        return command.ExecuteScalar() as string;
    }

    public void Add(ClipboardItem item, int retentionLimit, int autoDeleteDays)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        Insert(connection, transaction, item);
        Cleanup(connection, transaction, retentionLimit, autoDeleteDays);
        transaction.Commit();
    }

    public void ImportItems(IEnumerable<ClipboardItem> items, int retentionLimit, int autoDeleteDays)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        foreach (var item in items)
        {
            Insert(connection, transaction, item);
        }

        Cleanup(connection, transaction, retentionLimit, autoDeleteDays);
        transaction.Commit();
    }

    public void UpdateTitle(long id, string title)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE clipboard_items SET title = $title WHERE id = $id";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.Add("$title", SqliteType.Blob).Value = (object?)ClipboardDataProtector.ProtectString(title.Trim()) ?? DBNull.Value;
        command.ExecuteNonQuery();
    }

    public void SetPinned(long id, bool isPinned)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE clipboard_items SET is_pinned = $is_pinned WHERE id = $id";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$is_pinned", isPinned ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public void Cleanup(int retentionLimit, int autoDeleteDays)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        Cleanup(connection, transaction, retentionLimit, autoDeleteDays);
        transaction.Commit();
    }

    public void Delete(long id)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM clipboard_items WHERE id = $id";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public void Clear()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM clipboard_items";
        command.ExecuteNonQuery();
    }

    public void ExportEncryptedBackup(string path)
    {
        var backup = new ClipboardBackup { Items = GetAllForBackup().ToList() };
        var json = JsonSerializer.Serialize(backup);
        var protectedBytes = ClipboardDataProtector.ProtectBytes(Encoding.UTF8.GetBytes(json)) ?? [];
        File.WriteAllBytes(path, protectedBytes);
    }

    public void ImportEncryptedBackup(string path, int retentionLimit, int autoDeleteDays)
    {
        var protectedBytes = File.ReadAllBytes(path);
        var json = Encoding.UTF8.GetString(ClipboardDataProtector.UnprotectBytes(protectedBytes));
        var backup = JsonSerializer.Deserialize<ClipboardBackup>(json);
        if (backup?.Items is { Count: > 0 })
        {
            ImportItems(backup.Items, retentionLimit, autoDeleteDays);
        }
    }

    private static void Insert(SqliteConnection connection, SqliteTransaction transaction, ClipboardItem item)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO clipboard_items (created_at, kind, title, text, html, image_bytes, preview_text, hash, is_pinned, is_encrypted)
            VALUES ($created_at, $kind, $title, $text, $html, $image_bytes, $preview_text, $hash, $is_pinned, 1)
            """;
        command.Parameters.AddWithValue("$created_at", item.CreatedAt.ToUniversalTime().ToString("O"));
        command.Parameters.AddWithValue("$kind", (int)item.Kind);
        command.Parameters.Add("$title", SqliteType.Blob).Value = (object?)ClipboardDataProtector.ProtectString(item.Title) ?? DBNull.Value;
        command.Parameters.Add("$text", SqliteType.Blob).Value = (object?)ClipboardDataProtector.ProtectString(item.Text) ?? DBNull.Value;
        command.Parameters.Add("$html", SqliteType.Blob).Value = (object?)ClipboardDataProtector.ProtectString(item.Html) ?? DBNull.Value;
        command.Parameters.Add("$image_bytes", SqliteType.Blob).Value = (object?)ClipboardDataProtector.ProtectBytes(item.ImageBytes) ?? DBNull.Value;
        command.Parameters.Add("$preview_text", SqliteType.Blob).Value = (object?)ClipboardDataProtector.ProtectString(item.PreviewText) ?? DBNull.Value;
        command.Parameters.AddWithValue("$hash", item.Hash);
        command.Parameters.AddWithValue("$is_pinned", item.IsPinned ? 1 : 0);
        command.ExecuteNonQuery();
    }

    private static void Cleanup(SqliteConnection connection, SqliteTransaction transaction, int retentionLimit, int autoDeleteDays)
    {
        if (autoDeleteDays > 0)
        {
            using var deleteOld = connection.CreateCommand();
            deleteOld.Transaction = transaction;
            deleteOld.CommandText = """
                DELETE FROM clipboard_items
                WHERE is_pinned = 0
                  AND created_at < $cutoff
                """;
            deleteOld.Parameters.AddWithValue("$cutoff", DateTime.UtcNow.AddDays(-autoDeleteDays).ToString("O"));
            deleteOld.ExecuteNonQuery();
        }

        using var cleanup = connection.CreateCommand();
        cleanup.Transaction = transaction;
        cleanup.CommandText = """
            DELETE FROM clipboard_items
            WHERE is_pinned = 0
              AND id NOT IN (
                  SELECT id FROM clipboard_items
                  WHERE is_pinned = 0
                  ORDER BY created_at DESC
                  LIMIT $limit
              )
            """;
        cleanup.Parameters.AddWithValue("$limit", Math.Max(1, retentionLimit));
        cleanup.ExecuteNonQuery();
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private static ClipboardItem ReadItem(SqliteDataReader reader)
    {
        var encrypted = !reader.IsDBNull(10) && reader.GetInt32(10) == 1;
        var title = ReadOptionalBytes(reader, 3);
        var text = ReadOptionalBytes(reader, 4);
        var html = ReadOptionalBytes(reader, 5);
        var imageBytes = ReadOptionalBytes(reader, 6);
        var previewText = ReadOptionalBytes(reader, 7);

        return new ClipboardItem
        {
            Id = reader.GetInt64(0),
            CreatedAt = DateTime.Parse(reader.GetString(1)).ToLocalTime(),
            Kind = (ClipboardKind)reader.GetInt32(2),
            Title = encrypted ? ClipboardDataProtector.UnprotectString(title) ?? string.Empty : BytesToString(title) ?? string.Empty,
            Text = encrypted ? ClipboardDataProtector.UnprotectString(text) : BytesToString(text),
            Html = encrypted ? ClipboardDataProtector.UnprotectString(html) : BytesToString(html),
            ImageBytes = encrypted && imageBytes is not null ? ClipboardDataProtector.UnprotectBytes(imageBytes) : imageBytes,
            PreviewText = encrypted ? ClipboardDataProtector.UnprotectString(previewText) ?? string.Empty : BytesToString(previewText) ?? string.Empty,
            Hash = reader.GetString(8),
            IsPinned = !reader.IsDBNull(9) && reader.GetInt32(9) == 1
        };
    }

    private static byte[]? ReadOptionalBytes(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetValue(ordinal) switch
        {
            byte[] bytes => bytes,
            string text => Encoding.UTF8.GetBytes(text),
            _ => null
        };
    }

    private static string? BytesToString(byte[]? bytes)
    {
        return bytes is null ? null : Encoding.UTF8.GetString(bytes);
    }

    private static bool MatchesQuery(ClipboardItem item, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        var value = query.Trim();
        return item.Title.Contains(value, StringComparison.OrdinalIgnoreCase)
            || item.PreviewText.Contains(value, StringComparison.OrdinalIgnoreCase)
            || (item.Text?.Contains(value, StringComparison.OrdinalIgnoreCase) ?? false);
    }

    private static void EnsureColumns(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info(clipboard_items)";

        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                columns.Add(reader.GetString(1));
            }
        }

        var additions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["title"] = "ALTER TABLE clipboard_items ADD COLUMN title BLOB NULL",
            ["is_pinned"] = "ALTER TABLE clipboard_items ADD COLUMN is_pinned INTEGER NOT NULL DEFAULT 0",
            ["is_encrypted"] = "ALTER TABLE clipboard_items ADD COLUMN is_encrypted INTEGER NOT NULL DEFAULT 0"
        };

        foreach (var addition in additions)
        {
            if (columns.Contains(addition.Key))
            {
                continue;
            }

            using var alter = connection.CreateCommand();
            alter.CommandText = addition.Value;
            alter.ExecuteNonQuery();
        }
    }

    private static void EnsureIndexes(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE INDEX IF NOT EXISTS ix_clipboard_items_created_at
            ON clipboard_items(created_at DESC);

            CREATE INDEX IF NOT EXISTS ix_clipboard_items_pinned_created
            ON clipboard_items(is_pinned DESC, created_at DESC);
            """;
        command.ExecuteNonQuery();
    }

    private static void MigratePlaintextRows(SqliteConnection connection)
    {
        using var select = connection.CreateCommand();
        select.CommandText = """
            SELECT id, title, text, html, image_bytes, preview_text
            FROM clipboard_items
            WHERE is_encrypted = 0
            """;

        var rows = new List<(long Id, byte[]? Title, byte[]? Text, byte[]? Html, byte[]? ImageBytes, byte[]? PreviewText)>();
        using (var reader = select.ExecuteReader())
        {
            while (reader.Read())
            {
                rows.Add((
                    reader.GetInt64(0),
                    ReadOptionalBytes(reader, 1),
                    ReadOptionalBytes(reader, 2),
                    ReadOptionalBytes(reader, 3),
                    ReadOptionalBytes(reader, 4),
                    ReadOptionalBytes(reader, 5)));
            }
        }

        using var transaction = connection.BeginTransaction();
        foreach (var row in rows)
        {
            using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = """
                UPDATE clipboard_items
                SET title = $title,
                    text = $text,
                    html = $html,
                    image_bytes = $image_bytes,
                    preview_text = $preview_text,
                    is_encrypted = 1
                WHERE id = $id
                """;
            update.Parameters.AddWithValue("$id", row.Id);
            update.Parameters.Add("$title", SqliteType.Blob).Value = (object?)ClipboardDataProtector.ProtectBytes(row.Title) ?? DBNull.Value;
            update.Parameters.Add("$text", SqliteType.Blob).Value = (object?)ClipboardDataProtector.ProtectBytes(row.Text) ?? DBNull.Value;
            update.Parameters.Add("$html", SqliteType.Blob).Value = (object?)ClipboardDataProtector.ProtectBytes(row.Html) ?? DBNull.Value;
            update.Parameters.Add("$image_bytes", SqliteType.Blob).Value = (object?)ClipboardDataProtector.ProtectBytes(row.ImageBytes) ?? DBNull.Value;
            update.Parameters.Add("$preview_text", SqliteType.Blob).Value = (object?)ClipboardDataProtector.ProtectBytes(row.PreviewText) ?? DBNull.Value;
            update.ExecuteNonQuery();
        }

        transaction.Commit();
    }
}
