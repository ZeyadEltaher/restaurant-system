namespace Restaurant.BLL.DTOs;

public sealed class SetCurrentStockPackageResultDto
{
    public long CurrentStockPackageId { get; set; }

    public List<StockPackageDto> OtherOpenedPackages { get; set; } = [];
}
