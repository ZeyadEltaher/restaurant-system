using Microsoft.Data.Sqlite;
using Restaurant.DAL.Database;

namespace Restaurant.Tests;

public class RestaurantDatabaseBackupTests
{
    [Fact]
    public void CreateStartupBackup_ShouldCopyDatabaseContentsAndCreateBackupFile()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        try
        {
            var databasePath = Path.Combine(directory, "restaurant.db");
            using (var connection = new SqliteConnection($"Data Source={databasePath}"))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "CREATE TABLE Sample (Value INTEGER); INSERT INTO Sample VALUES (42);";
                command.ExecuteNonQuery();
            }

            var backupPath = RestaurantDatabaseBackup.CreateStartupBackup(databasePath);

            Assert.NotNull(backupPath);
            Assert.True(File.Exists(backupPath));

            using var backup = new SqliteConnection($"Data Source={backupPath}");
            backup.Open();
            using var verify = backup.CreateCommand();
            verify.CommandText = "SELECT Value FROM Sample;";
            Assert.Equal(42L, (long)verify.ExecuteScalar()!);

            var restoredPath = Path.Combine(directory, "restored.db");
            File.Copy(backupPath, restoredPath);

            using var restored = new SqliteConnection($"Data Source={restoredPath}");
            restored.Open();
            using var restoreCheck = restored.CreateCommand();
            restoreCheck.CommandText = "SELECT Value FROM Sample;";
            Assert.Equal(42L, (long)restoreCheck.ExecuteScalar()!);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
