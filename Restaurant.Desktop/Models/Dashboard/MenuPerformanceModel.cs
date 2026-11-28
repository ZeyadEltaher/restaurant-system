using System;
using System.Linq;

namespace Restaurant.Desktop.Models.Dashboard;

public sealed class MenuPerformanceModel(string name, string orders, string revenue)
{
    public string Name { get; } = name;
    public string Orders { get; } = orders;
    public string Revenue { get; } = revenue;
    public string Initials => string.Concat(
        Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(part => char.ToUpperInvariant(part[0])));
}