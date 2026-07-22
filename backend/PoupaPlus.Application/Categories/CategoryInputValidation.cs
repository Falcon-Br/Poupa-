namespace PoupaPlus.Application.Categories;

internal static class CategoryInputValidation
{
    public static bool IsValidColor(string? color)
        => color is { Length: 7 }
            && color[0] == '#'
            && color.AsSpan(1).ToArray().All(Uri.IsHexDigit);
}
