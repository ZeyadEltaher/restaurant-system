using Restaurant.BLL.Common;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Interfaces;
using Restaurant.DAL.Entities;
using Restaurant.Desktop.ViewModels;

namespace Restaurant.Tests;

public class UnitsViewModelTests
{
    [Fact]
    public async Task LoadAsync_ShouldPopulateUnits()
    {
        var service = new FakeUnitService
        {
            Units =
            [
                CreateUnit(1, "Gram", "g"),
                CreateUnit(2, "Kilogram", "kg")
            ]
        };

        var viewModel = new UnitsViewModel(service);

        await viewModel.LoadAsync();

        Assert.Equal(2, viewModel.Units.Count);
        Assert.Equal("Gram", viewModel.Units[0].Name);
        Assert.Equal("Kilogram", viewModel.Units[1].Name);
        Assert.Null(viewModel.ErrorMessage);
        Assert.False(viewModel.IsLoading);
    }

    [Fact]
    public async Task LoadAsync_ShouldExposeServiceFailure()
    {
        var service = new FakeUnitService
        {
            GetAllResult = Result<List<UnitListDto>>.Failure(
                "Failed to load units.")
        };

        var viewModel = new UnitsViewModel(service);

        await viewModel.LoadAsync();

        Assert.Empty(viewModel.Units);
        Assert.Equal("Failed to load units.", viewModel.ErrorMessage);
        Assert.False(viewModel.IsLoading);
    }

    [Fact]
    public async Task LoadAsync_ShouldClearPreviousErrorOnSuccess()
    {
        var service = new FakeUnitService
        {
            GetAllResult = Result<List<UnitListDto>>.Failure(
                "Temporary error.")
        };

        var viewModel = new UnitsViewModel(service);

        await viewModel.LoadAsync();

        Assert.Equal("Temporary error.", viewModel.ErrorMessage);

        service.GetAllResult = Result<List<UnitListDto>>.Success(
            service.Units =
            [
                CreateUnit(1, "Gram", "g")
            ]);

        await viewModel.LoadAsync();

        Assert.Null(viewModel.ErrorMessage);
        Assert.Single(viewModel.Units);
        Assert.False(viewModel.IsLoading);
    }

    [Fact]
    public async Task CreateCommand_ShouldCreateUnitAndRefreshList()
    {
        var service = new FakeUnitService();
        var viewModel = new UnitsViewModel(service)
        {
            CreateName = "Bag",
            CreateSymbol = "bag"
        };

        await viewModel.CreateCommand.ExecuteAsync(null);

        Assert.NotNull(service.CreatedDto);
        Assert.Equal("Bag", service.CreatedDto.Name);
        Assert.Equal("bag", service.CreatedDto.Symbol);

        Assert.Single(viewModel.Units);
        Assert.Equal("Bag", viewModel.Units[0].Name);

        Assert.Equal("Unit created successfully.", viewModel.SuccessMessage);
        Assert.Null(viewModel.ErrorMessage);
        Assert.Empty(viewModel.CreateName);
        Assert.Empty(viewModel.CreateSymbol);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task CreateCommand_ShouldExposeServiceFailure()
    {
        var service = new FakeUnitService
        {
            CreateResult = Result<int>.Failure(
                "Unit name already exists.")
        };

        var viewModel = new UnitsViewModel(service)
        {
            CreateName = "Bag",
            CreateSymbol = "bag"
        };

        await viewModel.CreateCommand.ExecuteAsync(null);

        Assert.Equal("Unit name already exists.", viewModel.ErrorMessage);
        Assert.Empty(viewModel.Units);
        Assert.False(viewModel.IsBusy);
    }

    private static UnitListDto CreateUnit(
        int id,
        string name,
        string symbol)
    {
        return new UnitListDto
        {
            Id = id,
            Name = name,
            Symbol = symbol,
            Dimension = UnitDimension.Mass,
            IsSystem = true
        };
    }

    private sealed class FakeUnitService : IUnitService
    {
        public List<UnitListDto> Units { get; set; } = [];

        public CreateUnitDto? CreatedDto { get; private set; }

        public Result<List<UnitListDto>> GetAllResult { get; set; } =
            Result<List<UnitListDto>>.Success([]);

        public Result<int> CreateResult { get; set; } =
            Result<int>.Success(1, "Unit created successfully.");

        public Task<Result<List<UnitListDto>>> GetAllAsync()
        {
            return Task.FromResult(
                GetAllResult.IsSuccess
                    ? Result<List<UnitListDto>>.Success(Units)
                    : GetAllResult);
        }

        public Task<Result<int>> CreateAsync(CreateUnitDto dto)
        {
            CreatedDto = dto;

            if (CreateResult.IsSuccess)
            {
                Units.Add(new UnitListDto
                {
                    Id = CreateResult.Data,
                    Name = dto.Name.Trim(),
                    Symbol = dto.Symbol.Trim(),
                    Dimension = null,
                    IsSystem = false
                });
            }

            return Task.FromResult(CreateResult);
        }

        public Task<Result<UnitDetailsDto>> GetByIdAsync(int id)
        {
            throw new NotImplementedException();
        }
    }
}
