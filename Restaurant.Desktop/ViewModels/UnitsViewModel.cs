using System;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Interfaces;

namespace Restaurant.Desktop.ViewModels;

public sealed class UnitsViewModel : ViewModelBase
{
    private readonly IUnitService _unitService;

    private bool _isLoading;
    private bool _isBusy;
    private string? _errorMessage;
    private string? _successMessage;
    private string _createName = string.Empty;
    private string _createSymbol = string.Empty;

    public UnitsViewModel(IUnitService unitService)
    {
        _unitService = unitService;

        LoadCommand = new AsyncRelayCommand(LoadAsync);
        CreateCommand = new AsyncRelayCommand(CreateAsync);
    }

    public ObservableCollection<UnitListDto> Units { get; } = [];

    public IAsyncRelayCommand LoadCommand { get; }
    public IAsyncRelayCommand CreateCommand { get; }

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public string? SuccessMessage
    {
        get => _successMessage;
        private set => SetProperty(ref _successMessage, value);
    }

    public string CreateName
    {
        get => _createName;
        set => SetProperty(ref _createName, value);
    }

    public string CreateSymbol
    {
        get => _createSymbol;
        set => SetProperty(ref _createSymbol, value);
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            Console.WriteLine("[Units] Loading started.");

            var result = await _unitService.GetAllAsync();

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                Console.WriteLine($"[Units] Failed: {result.Message}");
                return;
            }

            Units.Clear();

            foreach (var unit in result.Data ?? [])
                Units.Add(unit);

            Console.WriteLine($"[Units] Loaded {Units.Count} units.");
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            Console.WriteLine($"[Units] Exception: {ex}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task CreateAsync()
    {
        ErrorMessage = null;
        SuccessMessage = null;

        IsBusy = true;

        try
        {
            var result = await _unitService.CreateAsync(
                new CreateUnitDto
                {
                    Name = CreateName,
                    Symbol = CreateSymbol
                });

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            CreateName = string.Empty;
            CreateSymbol = string.Empty;

            await LoadAsync();

            if (ErrorMessage is null)
                SuccessMessage = result.Message;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            Console.WriteLine($"[Units] Create exception: {ex}");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
