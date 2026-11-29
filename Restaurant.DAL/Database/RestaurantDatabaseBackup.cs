using Microsoft.Data.Sqlite;

namespace Restaurant.DAL.Database;

public static class RestaurantDatabaseBackup
{
    public static string? CreateStartupBackup(string databasePath)
    {
        if (!File.Exists(databasePath))
            return null;

        var backupDirectory = Path.Combine(
            Path.GetDirectoryName(databasePath)!,
            "backups");
        Directory.CreateDirectory(backupDirectory);

        var backupPath = Path.Combine(
            backupDirectory,
            $"restaurant-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}Z.db");

        using var source = new SqliteConnection(
            new SqliteConnectionStringBuilder
            {
                DataSource = databasePath,
                Mode = SqliteOpenMode.ReadOnly
            }.ToString());
        using var destination = new SqliteConnection(
            new SqliteConnectionStringBuilder
            {
                DataSource = backupPath
            }.ToString());

        source.Open();
        destination.Open();
        source.BackupDatabase(destination);

        foreach (var oldBackup in Directory.GetFiles(
                     backupDirectory, "restaurant-*.db")
                 .OrderByDescending(File.GetCreationTimeUtc)
                 .Skip(10))
        {
            File.Delete(oldBackup);
        }

        return backupPath;
    }
}
