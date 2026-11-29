using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Interfaces;

namespace Restaurant.Desktop.ViewModels;

public sealed class OrdersViewModel : ViewModelBase
{
    private readonly IOrderService _orders;
    private readonly IMenuService _menu;
    private string _notes = "", _quantity = "1", _error = "", _success = "", _search = "";
    private int _type;
    private long? _editingOrderId;
    private MenuItemDto? _selectedMenuItem;
    private OrderDto? _selectedOrder;
    private OrderCartLineViewModel? _selectedCartLine;
    private bool _busy, _needsShortageConfirmation;

    public ObservableCollection<MenuItemDto> MenuItems { get; } = [];
    public ObservableCollection<OrderDto> Items { get; } = [];
    public ObservableCollection<OrderDto> FilteredItems { get; } = [];
    public bool HasOrders => FilteredItems.Count > 0;
    public bool HasSelectedOrder => SelectedOrder is not null;
    public ObservableCollection<OrderCartLineViewModel> Cart { get; } = [];
    public string Notes { get => _notes; set => SetProperty(ref _notes, value); }
    public string Quantity { get => _quantity; set => SetProperty(ref _quantity, value); }
    public string Search { get => _search; set { if (SetProperty(ref _search, value)) ApplyFilter(); } }
    public string Error { get => _error; private set => SetProperty(ref _error, value); }
    public string Success { get => _success; private set => SetProperty(ref _success, value); }
    public int Type { get => _type; set => SetProperty(ref _type, value); }
    public bool IsBusy { get => _busy; private set => SetProperty(ref _busy, value); }
    public bool NeedsShortageConfirmation { get => _needsShortageConfirmation; private set => SetProperty(ref _needsShortageConfirmation, value); }
    public long CartTotalMinorUnits => Cart.Sum(x => (long)x.Quantity * x.UnitPriceMinorUnits);
    public string CartTotalDisplay => $"{CartTotalMinorUnits / 100m:0.00} EGP";
    public MenuItemDto? SelectedMenuItem { get => _selectedMenuItem; set => SetProperty(ref _selectedMenuItem, value); }
    public OrderCartLineViewModel? SelectedCartLine { get => _selectedCartLine; set => SetProperty(ref _selectedCartLine, value); }
    public OrderDto? SelectedOrder
    {
        get => _selectedOrder;
        set
        {
            if (SetProperty(ref _selectedOrder, value))
                OnPropertyChanged(nameof(HasSelectedOrder));
        }
    }
    public IAsyncRelayCommand LoadCommand { get; }
    public IRelayCommand AddLineCommand { get; }
    public IRelayCommand RemoveCartCommand { get; }
    public IRelayCommand EditSelectedCommand { get; }
    public IRelayCommand NewDraftCommand { get; }
    public IAsyncRelayCommand SaveCommand { get; }
    public IAsyncRelayCommand ConfirmCommand { get; }
    public IAsyncRelayCommand ConfirmWithShortageCommand { get; }
    public IAsyncRelayCommand PrepareCommand { get; }
    public IAsyncRelayCommand ReadyCommand { get; }
    public IAsyncRelayCommand CompleteCommand { get; }
    public IAsyncRelayCommand CancelCommand { get; }

    public OrdersViewModel(IOrderService orders, IMenuService menu)
    {
        _orders = orders; _menu = menu;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
        AddLineCommand = new RelayCommand(AddLine);
        RemoveCartCommand = new RelayCommand(RemoveCart);
        EditSelectedCommand = new RelayCommand(EditSelected);
        NewDraftCommand = new RelayCommand(NewDraft);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        ConfirmCommand = Transition("Confirmed");
        ConfirmWithShortageCommand = Transition("Confirmed", true);
        PrepareCommand = Transition("Preparing");
        ReadyCommand = Transition("Ready");
        CompleteCommand = Transition("Completed");
        CancelCommand = Transition("Cancelled");
        _ = LoadAsync();
    }

    public async Task LoadAsync()
    {
        IsBusy = true; Error = "";
        try
        {
            var menu = await _menu.GetMenuAsync();
            if (!menu.IsSuccess) { Error = menu.Message ?? "Menu load failed."; return; }
            MenuItems.Clear();
            foreach (var item in menu.Data ?? []) if (item.IsActive) MenuItems.Add(item);
            var orders = await _orders.GetOrdersAsync();
            if (!orders.IsSuccess) { Error = orders.Message ?? "Orders load failed."; return; }
            Items.Clear();
            foreach (var order in orders.Data ?? []) Items.Add(order);
            ApplyFilter();
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
    }

    private void AddLine()
    {
        Error = "";
        if (SelectedMenuItem is null || !int.TryParse(Quantity, NumberStyles.None, CultureInfo.InvariantCulture, out var count) || count <= 0)
        { Error = "Choose an active menu item and enter a positive whole quantity."; return; }
        var existing = Cart.FirstOrDefault(x => x.MenuItemId == SelectedMenuItem.Id);
        if (existing is null) Cart.Add(new OrderCartLineViewModel(SelectedMenuItem.Id, SelectedMenuItem.Name, SelectedMenuItem.PriceMinorUnits, count));
        else
        {
            try { existing.Quantity = checked(existing.Quantity + count); }
            catch (OverflowException) { Error = "Quantity is too large."; return; }
        }
        OnPropertyChanged(nameof(CartTotalMinorUnits));
        OnPropertyChanged(nameof(CartTotalDisplay));
        Quantity = "1";
    }

    private void RemoveCart()
    {
        if (SelectedCartLine is not null) Cart.Remove(SelectedCartLine);
        SelectedCartLine = null;
        OnPropertyChanged(nameof(CartTotalMinorUnits));
        OnPropertyChanged(nameof(CartTotalDisplay));
    }

    private void EditSelected()
    {
        if (SelectedOrder is null || SelectedOrder.Status != "Draft") { Error = "Only a draft order can be edited."; return; }
        _editingOrderId = SelectedOrder.Id;
        Notes = SelectedOrder.Notes ?? "";
        Type = SelectedOrder.Type == "DineIn" ? 0 : 1;
        Cart.Clear();
        foreach (var line in SelectedOrder.Lines)
            Cart.Add(new OrderCartLineViewModel(line.MenuItemId, line.MenuItemName, line.UnitPriceMinorUnits, line.Quantity));
        Success = $"Editing {SelectedOrder.OrderNumber}.";
        Error = "";
        OnPropertyChanged(nameof(CartTotalMinorUnits));
        OnPropertyChanged(nameof(CartTotalDisplay));
    }

    private void NewDraft()
    {
        _editingOrderId = null; Cart.Clear(); Notes = ""; Type = 0; Success = ""; Error = "";
        OnPropertyChanged(nameof(CartTotalMinorUnits));
        OnPropertyChanged(nameof(CartTotalDisplay));
    }

    private void ApplyFilter()
    {
        var query = Search.Trim();
        FilteredItems.Clear();
        foreach (var order in Items.Where(x => string.IsNullOrWhiteSpace(query)
            || x.OrderNumber.Contains(query, StringComparison.OrdinalIgnoreCase)
            || x.Status.Contains(query, StringComparison.OrdinalIgnoreCase)
            || x.Type.Contains(query, StringComparison.OrdinalIgnoreCase)))
            FilteredItems.Add(order);
        OnPropertyChanged(nameof(HasOrders));
    }

    private async Task SaveAsync()
    {
        Error = Success = "";
        IsBusy = true;
        try
        {
            var result = await _orders.SaveDraftAsync(new SaveOrderDto
            {
                Id = _editingOrderId,
                Type = Type + 1,
                Notes = Notes,
                Lines = Cart.Select(x => new SaveOrderLineDto { MenuItemId = x.MenuItemId, Quantity = x.Quantity }).ToList()
            });
            if (!result.IsSuccess) { Error = result.Message ?? "Order save failed."; return; }
            Success = $"Draft {result.Data!.OrderNumber} saved.";
            _editingOrderId = null; Cart.Clear(); Notes = ""; await LoadAsync();
            SelectedOrder = Items.FirstOrDefault(x => x.Id == result.Data.Id);
            OnPropertyChanged(nameof(CartTotalMinorUnits));
            OnPropertyChanged(nameof(CartTotalDisplay));
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
    }

    private IAsyncRelayCommand Transition(string status, bool allowShortage = false) => new AsyncRelayCommand(async () =>
    {
        if (SelectedOrder is null) { Error = "Select an order first."; return; }
        IsBusy = true; Error = Success = "";
        try
        {
            var id = SelectedOrder.Id;
            var result = await _orders.TransitionAsync(id, status, allowShortage);
            if (!result.IsSuccess)
            {
                var message = result.Message ?? "Status update failed.";
                NeedsShortageConfirmation = status == "Confirmed" && message.StartsWith("SHORTAGE:", StringComparison.Ordinal);
                Error = NeedsShortageConfirmation ? message["SHORTAGE:".Length..].Trim() : message;
            }
            else
            {
                NeedsShortageConfirmation = false;
                Success = result.Message ?? "Order updated.";
                await LoadAsync();
                SelectedOrder = Items.FirstOrDefault(x => x.Id == id);
            }
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
    });
}

public sealed class OrderCartLineViewModel : ViewModelBase
{
    private int _quantity;
    public int MenuItemId { get; }
    public string MenuItemName { get; }
    public long UnitPriceMinorUnits { get; }
    public int Quantity { get => _quantity; set { if (SetProperty(ref _quantity, value)) { OnPropertyChanged(nameof(LineTotalMinorUnits)); OnPropertyChanged(nameof(LineTotalDisplay)); } } }
    public long LineTotalMinorUnits => (long)Quantity * UnitPriceMinorUnits;
    public string UnitPriceDisplay => $"{UnitPriceMinorUnits / 100m:0.00} EGP";
    public string LineTotalDisplay => $"{LineTotalMinorUnits / 100m:0.00} EGP";
    public OrderCartLineViewModel(int menuItemId, string name, long unitPriceMinorUnits, int quantity)
    { MenuItemId = menuItemId; MenuItemName = name; UnitPriceMinorUnits = unitPriceMinorUnits; _quantity = quantity; }
}
