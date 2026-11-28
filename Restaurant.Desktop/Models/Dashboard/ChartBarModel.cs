namespace Restaurant.Desktop.Models.Dashboard;

public sealed class ChartBarModel(string label, double height, int value)
{
    public string Label { get; } = label;
    public double Height { get; } = height;
    public int Value { get; } = value;
}