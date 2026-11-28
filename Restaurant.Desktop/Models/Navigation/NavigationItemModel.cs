using System.Windows.Input;

namespace Restaurant.Desktop.Models.Navigation;

public sealed class NavigationItemModel
{
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string Group { get; init; }
    public required string Key { get; init; }
    public required ICommand Command { get; init; }
    public bool IsSelected { get; set; }
}
