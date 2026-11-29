using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Interfaces;

namespace Restaurant.Desktop.ViewModels;

public sealed class OrdersViewModel : ViewModelBase
{
    private readonly IOrderService _orders;
    private readonly IMenuService _menu;
    private string _notes = "", _quantity = "1", _error = "", _success = "";
    private int _type = 1;
    private MenuItemDto? _selectedMenuItem;
    private OrderDto? _selectedOrder;
    private bool _busy;

    public ObservableCollection<MenuItemDto> MenuItems { get; } = [];
    public ObservableCollection<OrderDto> Items { get; } = [];
    public ObservableCollection<SaveOrderLineDto> Cart { get; } = [];
    public string Notes { get => _notes; set => SetProperty(ref _notes, value); }
    public string Quantity { get => _quantity; set => SetProperty(ref _quantity, value); }
    public string Error { get => _error; private set => SetProperty(ref _error, value); }
    public string Success { get => _success; private set => SetProperty(ref _success, value); }
    public int Type { get => _type; set => SetProperty(ref _type, value); }
    public bool IsBusy { get => _busy; private set => SetProperty(ref _busy, value); }
    public MenuItemDto? SelectedMenuItem { get => _selectedMenuItem; set => SetProperty(ref _selectedMenuItem, value); }
    public OrderDto? SelectedOrder { get => _selectedOrder; set => SetProperty(ref _selectedOrder, value); }
    public IAsyncRelayCommand LoadCommand { get; }
    public IRelayCommand AddLineCommand { get; }
    public IRelayCommand RemoveCartCommand { get; }
    public IAsyncRelayCommand SaveCommand { get; }
    public IAsyncRelayCommand ConfirmCommand { get; }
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
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        ConfirmCommand = Transition("Confirmed");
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
        if (existing is null) Cart.Add(new SaveOrderLineDto { MenuItemId = SelectedMenuItem.Id, Quantity = count });
        else
        {
            try { existing.Quantity = checked(existing.Quantity + count); }
            catch (OverflowException) { Error = "Quantity is too large."; }
        }
        Quantity = "1";
    }

    private void RemoveCart()
    {
        if (SelectedMenuItem is not null)
        {
            var line = Cart.FirstOrDefault(x => x.MenuItemId == SelectedMenuItem.Id);
            if (line is not null) Cart.Remove(line);
        }
    }

    private async Task SaveAsync()
    {
        Error = Success = "";
        IsBusy = true;
        try
        {
            var result = await _orders.SaveDraftAsync(new SaveOrderDto { Type = Type + 1, Notes = Notes, Lines = Cart.ToList() });
            if (!result.IsSuccess) { Error = result.Message ?? "Order save failed."; return; }
            Success = $"Draft {result.Data!.OrderNumber} saved.";
            Cart.Clear(); Notes = ""; await LoadAsync();
            SelectedOrder = Items.FirstOrDefault(x => x.Id == result.Data.Id);
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
    }

    private IAsyncRelayCommand Transition(string status) => new AsyncRelayCommand(async () =>
    {
        if (SelectedOrder is null) { Error = "Select an order first."; return; }
        IsBusy = true; Error = Success = "";
        try
        {
            var result = await _orders.TransitionAsync(SelectedOrder.Id, status);
            if (!result.IsSuccess) Error = result.Message ?? "Status update failed.";
            else { Success = result.Message ?? "Order updated."; await LoadAsync(); SelectedOrder = Items.FirstOrDefault(x => x.Id == SelectedOrder.Id); }
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
    });
}