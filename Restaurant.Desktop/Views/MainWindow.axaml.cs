using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Restaurant.Desktop.ViewModels;

namespace Restaurant.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private async void SelectMenuImage_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Choose menu item image",
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new FilePickerFileType("Image files")
                    {
                        Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp"]
                    }
                ]
            });
            if (files.Count == 0 || DataContext is not MainViewModel vm)
                return;

            var source = files[0].TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(source) || !File.Exists(source))
                return;

            var info = new FileInfo(source);
            if (info.Length == 0 || info.Length > 5 * 1024 * 1024)
                return;

            var extension = Path.GetExtension(source).ToLowerInvariant();
            if (extension is not (".png" or ".jpg" or ".jpeg" or ".webp"))
                return;

            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Restaurant", "MenuImages");
            Directory.CreateDirectory(directory);
            var destination = Path.Combine(directory, $"{Guid.NewGuid():N}{extension}");
            File.Copy(source, destination, false);
            vm.Menu.SetImagePath(destination);
        }
        catch
        {
            // The user can retry image selection; the current menu item remains unchanged.
        }
    }
}