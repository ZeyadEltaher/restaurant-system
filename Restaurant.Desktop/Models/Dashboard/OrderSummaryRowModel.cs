namespace Restaurant.Desktop.Models.Dashboard;

public sealed class OrderSummaryRowModel(
    string number,
    string customer,
    string items,
    string time,
    string total,
    string status)
{
    public string Number { get; } = number;
    public string Customer { get; } = customer;
    public string Items { get; } = items;
    public string Time { get; } = time;
    public string Total { get; } = total;
    public string Status { get; } = status;

    public string StatusBackground => Status switch
    {
        "Completed" => "#EDF4EE",
        "Preparing" => "#FDF4E7",
        "Cancelled" => "#FBECEC",
        "Confirmed" => "#EDF4EE",
        _ => "#EEF1F6"
    };

    public string StatusForeground => Status switch
    {
        "Completed" => "#3E6B4A",
        "Preparing" => "#9A6B2F",
        "Cancelled" => "#9E3B3B",
        "Confirmed" => "#3E6B4A",
        _ => "#495A73"
    };
}