namespace Restaurant.DAL.Database;

public static class RestaurantDatabasePath
{
    public static string GetPath()
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "Restaurant");

        Directory.CreateDirectory(directory);

        return Path.Combine(directory, "restaurant.db");
    }
}
