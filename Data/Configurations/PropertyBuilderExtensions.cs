using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoWorkingHub.Data.Configurations;

public static class PropertyBuilderExtensions
{
    // Compares items one by one so EF Core can detect changes to the list contents
    private static readonly ValueComparer<List<string>> StringListComparer = new(
        (a, b) => (a == null && b == null) || (a != null && b != null && a.SequenceEqual(b)),
        v => v.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
        v => v.ToList());

    // Stores a List<string> property as a JSON array in a text column: ["wifi","coffee"]
    public static PropertyBuilder<List<string>> HasJsonListConversion(this PropertyBuilder<List<string>> builder)
    {
        builder.HasConversion(
                v => JsonSerializer.Serialize(v, JsonSerializerOptions.Default),
                v => JsonSerializer.Deserialize<List<string>>(v, JsonSerializerOptions.Default) ?? new List<string>())
            .HasColumnType("text");

        builder.Metadata.SetValueComparer(StringListComparer);
        return builder;
    }
}
