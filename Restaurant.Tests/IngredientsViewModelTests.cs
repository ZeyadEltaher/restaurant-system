using Restaurant.BLL.Common;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Interfaces;
using Restaurant.DAL.Entities;
using Restaurant.Desktop.ViewModels;

namespace Restaurant.Tests;

public class IngredientsViewModelTests
{
    [Fact]
    public async Task LoadAsync_ShouldPopulateIngredients()
    {
        var service = new FakeIngredientService();
        service.Ingredients =
        [
            CreateIngredient(1, "Flour"),
            CreateIngredient(2, "Sugar")
        ];

        var viewModel = new IngredientsViewModel(service, new FakeUnitService());

        await viewModel.LoadAsync();

        Assert.Equal(2, viewModel.Ingredients.Count);
        Assert.Equal("Flour", viewModel.Ingredients[0].Name);
        Assert.Equal("Sugar", viewModel.Ingredients[1].Name);
        Assert.False(viewModel.IsLoading);
        Assert.Null(viewModel.ErrorMessage);
    }

    [Fact]
    public void SelectingIngredient_ShouldLoadItsDetails()
    {
        var service = new FakeIngredientService
        {
            Details = CreateDetails(1, "Flour")
        };

        var viewModel = new IngredientsViewModel(service, new FakeUnitService());

        viewModel.SelectedIngredient = CreateIngredient(1, "Flour");

        Assert.NotNull(viewModel.SelectedIngredientDetails);
        Assert.Equal(1, viewModel.SelectedIngredientDetails.Id);
        Assert.Equal("Flour", viewModel.SelectedIngredientDetails.Name);
        Assert.Equal(1, service.GetByIdCallCount);
    }

    [Fact]
    public async Task LoadAsync_ShouldPreserveSelectionAndRefreshDetails()
    {
        var service = new FakeIngredientService
        {
            Details = CreateDetails(1, "Flour"),
            Ingredients = [CreateIngredient(1, "Flour")]
        };

        var viewModel = new IngredientsViewModel(service, new FakeUnitService());

        viewModel.SelectedIngredient = CreateIngredient(1, "Flour");
        var originalSelection = viewModel.SelectedIngredient;

        await viewModel.LoadAsync();

        Assert.NotNull(viewModel.SelectedIngredient);
        Assert.NotSame(originalSelection, viewModel.SelectedIngredient);
        Assert.Equal(1, viewModel.SelectedIngredient.Id);
        Assert.NotNull(viewModel.SelectedIngredientDetails);
        Assert.Equal(2, service.GetByIdCallCount);
    }

    [Fact]
    public async Task CreateCommand_ShouldCreateIngredientAndReloadList()
    {
        var service = new FakeIngredientService
        {
            Ingredients = [CreateIngredient(10, "Rice")]
        };

        var viewModel = new IngredientsViewModel(service, new FakeUnitService())
        {
            CreateName = "Rice",
            CreateBaseUnitId = 1
        };

        await viewModel.CreateCommand.ExecuteAsync(null);

        Assert.Equal("Rice", service.CreatedDto?.Name);
        Assert.Equal(1, service.CreatedDto?.BaseUnitId);
        Assert.Single(viewModel.Ingredients);
        Assert.Equal("Rice", viewModel.Ingredients[0].Name);
        Assert.Equal(string.Empty, viewModel.CreateName);
        Assert.Null(viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task AddUnitCommand_ShouldRefreshSelectedIngredientDetails()
    {
        var service = new FakeIngredientService
        {
            Details = CreateDetails(1, "Flour")
        };

        var unitService = new FakeUnitService
        {
            Units = [new UnitListDto { Id = 2, Name = "Box", Symbol = "Box" }]
        };
        var viewModel = new IngredientsViewModel(service, unitService)
        {
            AddUnitName = "Box",
            ConversionFactor = 25,
            IsPackaging = true
        };

        viewModel.SelectedIngredient = CreateIngredient(1, "Flour");
        var callsBeforeAdd = service.GetByIdCallCount;

        await viewModel.AddUnitCommand.ExecuteAsync(null);

        Assert.NotNull(service.AddedUnitDto);
        Assert.Equal(1, service.AddedUnitDto.IngredientId);
        Assert.Equal(2, service.AddedUnitDto.UnitId);
        Assert.Equal(0, unitService.CreateCallCount);
        Assert.Equal(25, service.AddedUnitDto.ConversionFactor);
        Assert.True(service.AddedUnitDto.IsPackaging);

        Assert.Equal(callsBeforeAdd + 1, service.GetByIdCallCount);
        Assert.NotNull(viewModel.SelectedIngredientDetails);
        Assert.Equal(1, viewModel.SelectedIngredientDetails.Id);
        Assert.Equal(1, viewModel.ConversionFactor);
        Assert.False(viewModel.IsPackaging);
        Assert.Null(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task AddUnitCommand_ShouldCreateCustomUnitWhenNameIsNotInCatalog()
    {
        var ingredientService = new FakeIngredientService
        {
            Details = CreateDetails(1, "Flour")
        };
        var unitService = new FakeUnitService();
        var viewModel = new IngredientsViewModel(ingredientService, unitService)
        {
            AddUnitName = "Large scoop",
            ConversionFactor = 50,
            IsPackaging = true
        };
        viewModel.SelectedIngredient = CreateIngredient(1, "Flour");

        await viewModel.AddUnitCommand.ExecuteAsync(null);

        Assert.Equal(1, unitService.CreateCallCount);
        Assert.Equal("Large scoop", unitService.CreatedDto?.Name);
        Assert.Equal("Large scoop", unitService.CreatedDto?.Symbol);
        Assert.Equal(99, ingredientService.AddedUnitDto?.UnitId);
        Assert.Equal("Large scoop", viewModel.AddUnitName);
        Assert.Null(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task CreateCommand_ShouldExposeServiceFailure()
    {
        var service = new FakeIngredientService
        {
            CreateResult = Result<int>.Failure("Ingredient name already exists.")
        };

        var viewModel = new IngredientsViewModel(service, new FakeUnitService())
        {
            CreateName = "Flour",
            CreateBaseUnitId = 1
        };

        await viewModel.CreateCommand.ExecuteAsync(null);

        Assert.Equal(
            "Ingredient name already exists.",
            viewModel.ErrorMessage);

        Assert.Empty(viewModel.Ingredients);
        Assert.Equal("Flour", viewModel.CreateName);
        Assert.False(viewModel.IsBusy);
    }

    private static IngredientListDto CreateIngredient(int id, string name)
    {
        return new IngredientListDto
        {
            Id = id,
            Name = name,
            BaseUnitName = "Gram",
            BaseUnitSymbol = "g",
            IsActive = true
        };
    }

    private static IngredientDetailsDto CreateDetails(int id, string name)
    {
        return new IngredientDetailsDto
        {
            Id = id,
            Name = name,
            BaseUnitId = 1,
            BaseUnitName = "Gram",
            BaseUnitSymbol = "g",
            IsActive = true
        };
    }

    private sealed class FakeUnitService : IUnitService
    {
        public List<UnitListDto> Units { get; set; } = [];
        public CreateUnitDto? CreatedDto { get; private set; }
        public int CreateCallCount { get; private set; }

        public Task<Result<int>> CreateAsync(CreateUnitDto dto)
        {
            CreateCallCount++;
            CreatedDto = dto;
            return Task.FromResult(Result<int>.Success(99));
        }

        public Task<Result<List<UnitListDto>>> GetAllAsync() =>
            Task.FromResult(Result<List<UnitListDto>>.Success(Units));

        public Task<Result<UnitDetailsDto>> GetByIdAsync(int id) =>
            Task.FromResult(Result<UnitDetailsDto>.Failure("Not implemented in test fake."));
    }

    private sealed class FakeIngredientService : IIngredientService
    {
        public List<IngredientListDto> Ingredients { get; set; } = [];

        public IngredientDetailsDto? Details { get; set; }

        public int GetByIdCallCount { get; private set; }

        public CreateIngredientDto? CreatedDto { get; private set; }

        public AddIngredientUnitDto? AddedUnitDto { get; private set; }

        public Result<int> CreateResult { get; set; } =
            Result<int>.Success(1);

        public Result GetAllResult { get; set; } =
            Result.Success();

        public Result DetailsResult { get; set; } =
            Result.Success();

        public Result UpdateResult { get; set; } =
            Result.Success();

        public Result SetActiveResult { get; set; } =
            Result.Success();

        public Result AddUnitResult { get; set; } =
            Result.Success();

        public Task<Result<int>> CreateAsync(CreateIngredientDto dto)
        {
            CreatedDto = dto;
            return Task.FromResult(CreateResult);
        }

        public Task<Result<List<IngredientListDto>>> GetAllAsync()
        {
            if (!GetAllResult.IsSuccess)
                return Task.FromResult(
                    Result<List<IngredientListDto>>.Failure(
                        GetAllResult.Message ?? "Failed to load ingredients."));

            return Task.FromResult(
                Result<List<IngredientListDto>>.Success(Ingredients));
        }

        public Task<Result<IngredientDetailsDto>> GetByIdAsync(int id)
        {
            GetByIdCallCount++;

            if (!DetailsResult.IsSuccess)
                return Task.FromResult(
                    Result<IngredientDetailsDto>.Failure(
                        DetailsResult.Message ?? "Failed to load details."));

            if (Details is null || Details.Id != id)
                return Task.FromResult(
                    Result<IngredientDetailsDto>.Failure(
                        "Ingredient not found."));

            return Task.FromResult(
                Result<IngredientDetailsDto>.Success(Details));
        }

        public Task<Result> UpdateAsync(UpdateIngredientDto dto)
        {
            return Task.FromResult(UpdateResult);
        }

        public Task<Result> SetActiveAsync(int id, bool isActive)
        {
            return Task.FromResult(SetActiveResult);
        }

        public Task<Result<SetCurrentStockPackageResultDto>>
            SetCurrentStockPackageAsync(SetCurrentStockPackageDto dto) =>
            Task.FromResult(
                Result<SetCurrentStockPackageResultDto>.Success(
                    new SetCurrentStockPackageResultDto
                    {
                        CurrentStockPackageId = dto.StockPackageId
                    }));

        public Task<Result> AddUnitAsync(AddIngredientUnitDto dto)
        {
            AddedUnitDto = dto;
            return Task.FromResult(AddUnitResult);
        }
    }
}
