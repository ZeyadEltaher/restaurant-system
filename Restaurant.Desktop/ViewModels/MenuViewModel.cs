using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Interfaces;
using Restaurant.DAL.Entities;

namespace Restaurant.Desktop.ViewModels;

public sealed class MenuViewModel : ViewModelBase
{
    private readonly IMenuService _menu;
    private readonly IIngredientService _ingredients;
    private string _name="",_description="",_price="",_error="",_success="",_yield="1",_instructions="",_scale="1",_imagePath="";
    private Bitmap? _imagePreview;
    private MenuItemDto? _selected;
    private bool _active=true,_busy;
    private decimal _cost;
    private int _savedYield;
    private int _recipeLoadVersion;
    public ObservableCollection<MenuItemDto> Items { get; }=[];
    public bool HasItems => Items.Count > 0;
    public bool HasSelection => Selected is not null;
    public ObservableCollection<IngredientListDto> AvailableIngredients { get; }=[];
    public ObservableCollection<RecipeIngredientRowViewModel> RecipeLines { get; }=[];
    public string Name {get=>_name;set=>SetProperty(ref _name,value);}
    public string Description {get=>_description;set=>SetProperty(ref _description,value);}
    public string ImagePath {get=>_imagePath;private set=>SetProperty(ref _imagePath,value);}
    public Bitmap? ImagePreview {get=>_imagePreview;private set=>SetProperty(ref _imagePreview,value);}
    public bool HasImage => ImagePreview is not null;
    public string Price {get=>_price;set=>SetProperty(ref _price,value);}
    public string Error {get=>_error;private set=>SetProperty(ref _error,value);}
    public string Success {get=>_success;private set=>SetProperty(ref _success,value);}
    public bool IsBusy {get=>_busy;private set=>SetProperty(ref _busy,value);}
    public bool IsActive {get=>_active;set=>SetProperty(ref _active,value);}
    public string RecipeYield {get=>_yield;set{if(SetProperty(ref _yield,value))RefreshScalePreview();}}
    public string Instructions {get=>_instructions;set=>SetProperty(ref _instructions,value);}
    public string ScaleServings {get=>_scale;set{if(SetProperty(ref _scale,value))RefreshScalePreview();}}
    public decimal RecipeCostMinorUnits {get=>_cost;private set{if(SetProperty(ref _cost,value)){OnPropertyChanged(nameof(RecipeCostDisplay));OnPropertyChanged(nameof(CostPerServingDisplay));}}}
    public int SavedYield {get=>_savedYield;private set{if(SetProperty(ref _savedYield,value))OnPropertyChanged(nameof(CostPerServingDisplay));}}
    public string RecipeCostDisplay => Selected?.RecipeId.HasValue == true ? $"{RecipeCostMinorUnits/100m:0.00} EGP (current-stock estimate)" : "No recipe saved";
    public string CostPerServingDisplay => SavedYield>0?$"{RecipeCostMinorUnits/100m/SavedYield:0.00} EGP":"No recipe saved";
    public string ScalePreview {get;private set;}="Enter target servings to preview quantities.";
    public IAsyncRelayCommand LoadCommand {get;}
    public IAsyncRelayCommand SaveCommand {get;}
    public IRelayCommand NewCommand {get;}
    public IRelayCommand ClearImageCommand {get;}
    public IRelayCommand AddRecipeLineCommand {get;}
    public IRelayCommand<RecipeIngredientRowViewModel> RemoveRecipeLineCommand {get;}
    public IAsyncRelayCommand SaveRecipeCommand {get;}
    public IAsyncRelayCommand ReloadRecipeCommand {get;}
    public MenuItemDto? Selected
    {
        get => _selected;
        set
        {
            if (!SetProperty(ref _selected, value)) return;
            OnPropertyChanged(nameof(HasSelection));
            Name = value?.Name ?? "";
            Description = value?.Description ?? "";
            Price = value is null ? "" : (value.PriceMinorUnits / 100m).ToString("0.00", CultureInfo.InvariantCulture);
            IsActive = value?.IsActive ?? true;
            SetImagePath(value?.ImagePath);
            RecipeCostMinorUnits = value?.RecipeCostMinorUnits ?? 0;
            SavedYield = value?.RecipeYieldServings ?? 0;
            _ = LoadSelectedRecipeAsync();
        }
    }
    public MenuViewModel(IMenuService menu,IIngredientService ingredients){_menu=menu;_ingredients=ingredients;LoadCommand=new AsyncRelayCommand(LoadAsync);SaveCommand=new AsyncRelayCommand(SaveAsync);NewCommand=new RelayCommand(NewItem);ClearImageCommand=new RelayCommand(()=>SetImagePath(null));AddRecipeLineCommand=new RelayCommand(AddRecipeLine);RemoveRecipeLineCommand=new RelayCommand<RecipeIngredientRowViewModel>(x=>{if(x!=null)RecipeLines.Remove(x);RefreshScalePreview();});SaveRecipeCommand=new AsyncRelayCommand(SaveRecipeAsync);ReloadRecipeCommand=new AsyncRelayCommand(LoadSelectedRecipeAsync);_=LoadAsync();}
    public async Task LoadAsync(){IsBusy=true;Error="";try{var id=Selected?.Id;var r=await _menu.GetMenuAsync();if(!r.IsSuccess){Error=r.Message??"Menu load failed.";return;}Items.Clear();foreach(var x in r.Data??[])Items.Add(x);OnPropertyChanged(nameof(HasItems));var ir=await _ingredients.GetAllAsync();if(!ir.IsSuccess){Error=ir.Message??"Ingredient load failed.";return;}AvailableIngredients.Clear();foreach(var x in ir.Data??[])if(x.IsActive)AvailableIngredients.Add(x);if(id.HasValue)Selected=Items.FirstOrDefault(x=>x.Id==id);if(Selected is null&&Items.Count>0)Selected=Items[0];}catch(Exception e){Error=e.Message;}finally{IsBusy=false;}}
    public void SetImagePath(string? path){ImagePath=path??"";try{ImagePreview?.Dispose();ImagePreview=!string.IsNullOrWhiteSpace(path)&&System.IO.File.Exists(path)?new Bitmap(path):null;}catch{ImagePreview=null;}OnPropertyChanged(nameof(HasImage));}
    private void NewItem(){Selected=null;Name=Description=Price="";IsActive=true;SetImagePath(null);RecipeLines.Clear();RecipeYield="1";Instructions="";RecipeCostMinorUnits=0;SavedYield=0;Error=Success="";}
    private async Task SaveAsync(){Error=Success="";if(string.IsNullOrWhiteSpace(Name)){Error="Menu item name is required.";return;}if(!decimal.TryParse(Price,NumberStyles.Number,CultureInfo.InvariantCulture,out var p)||p<0||p*100!=decimal.Truncate(p*100)||p>long.MaxValue/100m){Error="Enter a non-negative EGP price with up to two decimals.";return;}IsBusy=true;try{var r=await _menu.SaveMenuItemAsync(new SaveMenuItemDto{Id=Selected?.Id,Name=Name,Description=Description,ImagePath=ImagePath,PriceMinorUnits=checked((long)(p*100)),IsActive=IsActive});if(!r.IsSuccess){Error=r.Message??"Save failed.";return;}Success=r.Message??"Saved.";var id=r.Data?.Id;await LoadAsync();Selected=Items.FirstOrDefault(x=>x.Id==id);}catch(Exception e){Error=e.Message;}finally{IsBusy=false;}}
    private void AddRecipeLine(){if(Selected is null){Error="Save and select a menu item first.";return;}var row=new RecipeIngredientRowViewModel();AttachRow(row);RecipeLines.Add(row);}
    private void AttachRow(RecipeIngredientRowViewModel row)
    {
        row.IngredientChanged += async (_, _) => await LoadUnitsAsync(row);
        row.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(RecipeIngredientRowViewModel.Quantity)
                or nameof(RecipeIngredientRowViewModel.SelectedUnit)
                or nameof(RecipeIngredientRowViewModel.IsOptional))
                RefreshScalePreview();
        };
    }

    private async Task LoadSelectedRecipeAsync(){var version=++_recipeLoadVersion;var selectedId=Selected?.Id;RecipeLines.Clear();Instructions="";RecipeYield="1";if(selectedId is null)return;try{var r=await _menu.GetRecipeAsync(selectedId.Value);if(version!=_recipeLoadVersion||Selected?.Id!=selectedId)return;if(!r.IsSuccess)return;var d=r.Data!;RecipeYield=d.YieldServings.ToString(CultureInfo.InvariantCulture);Instructions=d.Instructions??"";foreach(var l in d.Ingredients){var row=new RecipeIngredientRowViewModel{Quantity=(l.QuantityScaled/(decimal)InventoryPrecision.QuantityScale).ToString("0.######",CultureInfo.InvariantCulture),IsOptional=l.IsOptional,PreparationNote=l.PreparationNote??""};row.SelectedIngredient=AvailableIngredients.FirstOrDefault(x=>x.Id==l.IngredientId);AttachRow(row);await LoadUnitsAsync(row,l.IngredientUnitId);if(version!=_recipeLoadVersion||Selected?.Id!=selectedId)return;RecipeLines.Add(row);}RefreshScalePreview();}catch(Exception e){Error=e.Message;}}
    private async Task LoadUnitsAsync(RecipeIngredientRowViewModel row,int? preferred=null){var version=++row.UnitLoadVersion;row.Units.Clear();row.SelectedUnit=null;if(row.SelectedIngredient is null)return;var ingredientId=row.SelectedIngredient.Id;var r=await _ingredients.GetByIdAsync(ingredientId);if(version!=row.UnitLoadVersion||row.SelectedIngredient?.Id!=ingredientId)return;if(!r.IsSuccess){Error=r.Message??"Could not load units.";return;}foreach(var u in r.Data!.Units.Where(x=>!x.IsPackaging))row.Units.Add(u);row.SelectedUnit=row.Units.FirstOrDefault(x=>x.IngredientUnitId==preferred)??row.Units.FirstOrDefault();RefreshScalePreview();}
    private async Task SaveRecipeAsync(){Error=Success="";if(Selected is null){Error="Save and select a menu item first.";return;}if(!int.TryParse(RecipeYield,NumberStyles.None,CultureInfo.InvariantCulture,out var y)||y<=0){Error="Yield must be a positive whole number.";return;}if(RecipeLines.Count==0){Error="Add at least one ingredient.";return;}var lines=new List<RecipeIngredientInputDto>();foreach(var x in RecipeLines){if(x.SelectedIngredient is null||x.SelectedUnit is null){Error="Select an ingredient and measurement unit on every line.";return;}if(!decimal.TryParse(x.Quantity,NumberStyles.Number,CultureInfo.InvariantCulture,out var q)||q<=0||q*InventoryPrecision.QuantityScale!=decimal.Truncate(q*InventoryPrecision.QuantityScale)){Error="Quantities must be positive, up to 6 decimals.";return;}lines.Add(new RecipeIngredientInputDto{IngredientId=x.SelectedIngredient.Id,IngredientUnitId=x.SelectedUnit.IngredientUnitId,QuantityScaled=checked((long)(q*InventoryPrecision.QuantityScale)),IsOptional=x.IsOptional,PreparationNote=x.PreparationNote});}IsBusy=true;try{var id=Selected.Id;var r=await _menu.SaveRecipeAsync(new SaveRecipeDto{MenuItemId=id,YieldServings=y,Instructions=Instructions,Ingredients=lines});if(!r.IsSuccess){Error=r.Message??"Recipe save failed.";return;}Success=r.Message??"Recipe saved.";await LoadAsync();Selected=Items.FirstOrDefault(x=>x.Id==id);}catch(Exception e){Error=e.Message;}finally{IsBusy=false;}}
    private void RefreshScalePreview(){if(!int.TryParse(RecipeYield,NumberStyles.None,CultureInfo.InvariantCulture,out var y)||y<=0||!decimal.TryParse(ScaleServings,NumberStyles.Number,CultureInfo.InvariantCulture,out var target)||target<=0){ScalePreview="Enter valid yield and target servings.";OnPropertyChanged(nameof(ScalePreview));return;}var f=target/y;ScalePreview=string.Join(Environment.NewLine,RecipeLines.Select(x=>$"{x.SelectedIngredient?.Name??"Ingredient"}: {(decimal.TryParse(x.Quantity,NumberStyles.Number,CultureInfo.InvariantCulture,out var q)?q*f:0):0.######} {x.SelectedUnit?.UnitSymbol??""}{(x.IsOptional?" (optional)":"")}"));OnPropertyChanged(nameof(ScalePreview));}
}