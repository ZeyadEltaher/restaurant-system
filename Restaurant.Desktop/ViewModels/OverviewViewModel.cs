using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Restaurant.Desktop.Models.Dashboard;

namespace Restaurant.Desktop.ViewModels;

public sealed class OverviewViewModel : ViewModelBase
{
    private const double MaxChartBarHeight = 164.0;

    private string _selectedPeriod = "Week";
    private string _revenueValue = "$18,420.00";
    private string _revenueChange = "+12.4%";
    private string _ordersValue = "498";

    public OverviewViewModel()
    {
        SelectPeriodCommand = new RelayCommand<string>(SetPeriod);

        PopularItems = new ObservableCollection<MenuPerformanceModel>
        {
            new("Grilled Chicken Bowl", "142 orders", "$2,556.00"),
            new("Smoked Brisket Burger", "118 orders", "$2,124.00"),
            new("Truffle Pasta", "94 orders", "$1,692.00"),
            new("Citrus Salmon Salad", "76 orders", "$1,216.00")
        };

        RevenueBars = new ObservableCollection<ChartBarModel>();
        LoadPeriodData("Week");
    }

    public ICommand SelectPeriodCommand { get; }

    public ObservableCollection<MenuPerformanceModel> PopularItems { get; }
    public ObservableCollection<ChartBarModel> RevenueBars { get; }

    public string SelectedPeriod
    {
        get => _selectedPeriod;
        set
        {
            if (SetProperty(ref _selectedPeriod, value))
            {
                OnPropertyChanged(nameof(IsDaySelected));
                OnPropertyChanged(nameof(IsWeekSelected));
                OnPropertyChanged(nameof(IsMonthSelected));
                OnPropertyChanged(nameof(IsYearSelected));
                LoadPeriodData(value);
            }
        }
    }

    public bool IsDaySelected => SelectedPeriod == "Today";
    public bool IsWeekSelected => SelectedPeriod == "Week";
    public bool IsMonthSelected => SelectedPeriod == "Month";
    public bool IsYearSelected => SelectedPeriod == "Year";

    public string RevenueValue
    {
        get => _revenueValue;
        set => SetProperty(ref _revenueValue, value);
    }

    public string RevenueChange
    {
        get => _revenueChange;
        set => SetProperty(ref _revenueChange, value);
    }

    public string OrdersValue
    {
        get => _ordersValue;
        set => SetProperty(ref _ordersValue, value);
    }

    private void SetPeriod(string? period)
    {
        if (!string.IsNullOrWhiteSpace(period))
        {
            SelectedPeriod = period;
        }
    }

    private void LoadPeriodData(string period)
    {
        (string revenue, string change, string orders, string[] labels, int[] values) = period switch
        {
            "Today" => ("$2,840.00", "+6.1%", "76",
                new[] { "9a", "10a", "11a", "12p", "1p", "2p", "3p", "4p", "5p", "6p", "7p", "8p" },
                new[] { 800, 1100, 1650, 2900, 3400, 2600, 1900, 1500, 2200, 3100, 3650, 2400 }),
            "Month" => ("$74,920.00", "+15.8%", "2,014",
                new[] { "W1", "W2", "W3", "W4", "W5", "W6", "W7", "W8", "W9", "W10", "W11", "W12" },
                new[] { 2400, 2850, 3100, 2950, 3400, 3700, 3350, 3900, 3600, 3850, 3950, 3500 }),
            "Year" => ("$892,400.00", "+19.2%", "24,180",
                new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" },
                new[] { 2100, 2350, 2700, 2900, 3200, 3550, 3800, 3650, 3400, 3750, 3950, 3300 }),
            _ => ("$18,420.00", "+12.4%", "498",
                new[] { "01", "02", "03", "04", "05", "06", "07", "08", "09", "10", "11", "12" },
                new[] { 2200, 2650, 2400, 3100, 3550, 2900, 3350, 3850, 2750, 3200, 3650, 3150 })
        };

        RevenueValue = revenue;
        RevenueChange = change;
        OrdersValue = orders;

        const int axisMax = 4000;
        RevenueBars.Clear();
        for (int i = 0; i < labels.Length; i++)
        {
            int clamped = Math.Clamp(values[i], 0, axisMax);
            double height = Math.Max(6.0, ((double)clamped / axisMax) * MaxChartBarHeight);
            RevenueBars.Add(new ChartBarModel(labels[i], height, clamped));
        }
    }
}