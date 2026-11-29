using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Interfaces;

namespace Restaurant.Desktop.ViewModels;

public sealed class MenuViewModel : ViewModelBase
{
    private readonly IMenuService _menu;
    private string _name=string.Empty, _description=string.Empty, _price=string.Empty, _error=string.Empty, _success=string.Empty;
    private MenuItemDto? _selected;
    private bool _busy;
    public ObservableCollection<MenuItemDto> Items { get; }=[];
    public string Name {get=>_name;set=>SetProperty(ref _name,value);}
    public string Description {get=>_description;set=>SetProperty(ref _description,value);}
    public string Price {get=>_price;set=>SetProperty(ref _price,value);}
    public string Error {get=>_error;private set=>SetProperty(ref _error,value);}
    public string Success {get=>_success;private set=>SetProperty(ref _success,value);}
    public bool IsBusy {get=>_busy;private set=>SetProperty(ref _busy,value);}
    public MenuItemDto? Selected {get=>_selected;set{if(SetProperty(ref _selected,value)){Name=value?.Name??string.Empty;Description=value?.Description??string.Empty;Price=value is null?string.Empty:(value.PriceMinorUnits/100m).ToString("0.00");}}}
    public IAsyncRelayCommand LoadCommand {get;}
    public IAsyncRelayCommand SaveCommand {get;}
    public IRelayCommand NewCommand {get;}
    public MenuViewModel(IMenuService menu){_menu=menu;LoadCommand=new AsyncRelayCommand(LoadAsync);SaveCommand=new AsyncRelayCommand(SaveAsync);NewCommand=new RelayCommand(()=>Selected=null);_ = LoadAsync();}
    public async Task LoadAsync(){IsBusy=true;Error=Success=string.Empty;try{var r=await _menu.GetMenuAsync();if(!r.IsSuccess){Error=r.Message??"Failed loading menu.";return;}Items.Clear();foreach(var item in r.Data??[])Items.Add(item);}catch(Exception ex){Error=ex.Message;}finally{IsBusy=false;}}
    private async Task SaveAsync(){Error=Success=string.Empty;if(string.IsNullOrWhiteSpace(Name)){Error="Menu item name is required.";return;}if(!decimal.TryParse(Price,out var amount)||amount<0||amount*100!=decimal.Truncate(amount*100)){Error="Enter a valid price (up to two decimal places).";return;}IsBusy=true;try{var r=await _menu.SaveMenuItemAsync(new SaveMenuItemDto{Id=Selected?.Id,Name=Name,Description=Description,PriceMinorUnits=checked((long)(amount*100)),IsActive=true});if(!r.IsSuccess){Error=r.Message??"Save failed.";return;}Success=r.Message??"Saved.";await LoadAsync();Selected=Items.FirstOrDefault(x=>x.Id==r.Data?.Id);}catch(Exception ex){Error=ex.Message;}finally{IsBusy=false;}}
}