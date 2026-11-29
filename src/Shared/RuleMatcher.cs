using System;
using System.Collections.Generic;
namespace CaseFlow;
public sealed class ItemFacts
{
    public string Id { get; set; } = "";
    public bool IsAmmo { get; set; }
    public string Caliber { get; set; } = "";
    public string Category { get; set; } = "";
}
public static class RuleMatcher
{
    // 1 = exact, 2 = generalized, 0 = no match. Never persist expanded results.
    public static int Rank(string candidate, IEnumerable<string> seeds, bool generalize, IReadOnlyDictionary<string, ItemFacts> index)
    {
        int best = 0;
        foreach (var seed in seeds)
        {
            if (string.Equals(candidate, seed, StringComparison.Ordinal)) return 1;
            if (!generalize || !index.TryGetValue(seed, out var source) || !index.TryGetValue(candidate, out var target)) continue;
            bool match = source.IsAmmo
                ? target.IsAmmo && !string.IsNullOrWhiteSpace(source.Caliber) && source.Caliber == target.Caliber
                : !string.IsNullOrWhiteSpace(source.Category) && source.Category == target.Category;
            if (match) best = 2;
        }
        return best;
    }
}
