using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Restaurant.Desktop.Models.Dashboard;

namespace Restaurant.Desktop.ViewModels;

public sealed class OrdersViewModel : ViewModelBase
{
    private string _searchText = string.Empty;
    private string _selectedStatus = "All statuses";

    private readonly List<OrderSummaryRowModel> _allOrders;

    public OrdersViewModel()
    {
        ClearOrderFiltersCommand = new RelayCommand<object>(_ =>
        {
            SearchText = string.Empty;
            SelectedStatus = "All statuses";
        });

        StatusOptions = new ObservableCollection<string>
        {
            "All statuses",
            "Confirmed",
            "Preparing",
            "Completed",
            "Cancelled"
        };

        _allOrders = new List<OrderSummaryRowModel>
        {
            new("#1049", "Nadia Mansour", "Grilled Chicken Bowl, Mint Lemonade", "2m ago", "$42.50", "Preparing"),
            new("#1048", "Omar Hassan", "Smoked Brisket Burger, Fries", "11m ago", "$29.00", "Confirmed"),
            new("#1047", "Salma Khaled", "Truffle Pasta, Garlic Bread", "24m ago", "$36.00", "Completed"),
            new("#1046", "Karim Adel", "Citrus Salmon Salad", "38m ago", "$19.50", "Completed"),
            new("#1045", "Hana Mostafa", "Smoked Brisket Burger", "52m ago", "$21.00", "Cancelled")
        };

        FilteredOrders = new ObservableCollection<OrderSummaryRowModel>(_allOrders);
    }

    public ICommand ClearOrderFiltersCommand { get; }

    public ObservableCollection<string> StatusOptions { get; }
    public ObservableCollection<OrderSummaryRowModel> FilteredOrders { get; }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                ApplyOrderFilters();
            }
        }
    }

    public string SelectedStatus
    {
        get => _selectedStatus;
        set
        {
            if (SetProperty(ref _selectedStatus, value ?? "All statuses"))
            {
                ApplyOrderFilters();
            }
        }
    }

    public bool HasNoFilteredOrders => FilteredOrders.Count == 0;

    public string OrdersEmptyMessage =>
        string.IsNullOrWhiteSpace(SearchText) && SelectedStatus == "All statuses"
            ? "No orders recorded yet."
            : "Try clearing the search query or changing the status filter.";

    private void ApplyOrderFilters()
    {
        var query = SearchText.Trim();
        var matches = _allOrders.Where(o =>
        {
            bool statusOk = SelectedStatus == "All statuses" ||
                            string.Equals(o.Status, SelectedStatus, StringComparison.OrdinalIgnoreCase);

            bool searchOk = string.IsNullOrEmpty(query) ||
                            o.Number.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                            o.Customer.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                            o.Items.Contains(query, StringComparison.OrdinalIgnoreCase);

            return statusOk && searchOk;
        }).ToList();

        FilteredOrders.Clear();
        foreach (var item in matches)
        {
            FilteredOrders.Add(item);
        }

        OnPropertyChanged(nameof(HasNoFilteredOrders));
        OnPropertyChanged(nameof(OrdersEmptyMessage));
    }
}