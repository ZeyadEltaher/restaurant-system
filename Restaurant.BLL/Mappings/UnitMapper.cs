using Restaurant.BLL.DTOs;
using Restaurant.DAL.Entities;

namespace Restaurant.BLL.Mappings;

public static class UnitMapper
{
    public static UnitListDto ToListDto(Unit unit)
    {
        return new UnitListDto
        {
            Id = unit.Id,
            Name = unit.Name,
            Symbol = unit.Symbol,
            Dimension = unit.Dimension,
            IsSystem = unit.IsSystem
        };
    }

    public static UnitDetailsDto ToDetailsDto(Unit unit)
    {
        return new UnitDetailsDto
        {
            Id = unit.Id,
            Name = unit.Name,
            Symbol = unit.Symbol,
            Dimension = unit.Dimension,
            IsSystem = unit.IsSystem
        };
    }
}
