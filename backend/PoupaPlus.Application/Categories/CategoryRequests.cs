namespace PoupaPlus.Application.Categories;

public sealed record CreateCategoryCommand(
    Guid? Id,
    string Name,
    string Color,
    Guid? HouseholdId);
