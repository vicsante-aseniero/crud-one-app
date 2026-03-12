namespace BuildingBlocks.Common.Extensions;

public static class StringExtensions
{
    public static bool IsNullOrWhiteSpace(this string? value) 
        => string.IsNullOrWhiteSpace(value);

    public static string ToSlug(this string value)
        => value.ToLowerInvariant()
            .Replace(" ", "-")
            .Replace("_", "-");
}
