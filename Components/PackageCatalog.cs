using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace AndroidDebloater.Components;

public class Pack
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public bool Manufacturer { get; set; }
    public List<string> Groups { get; set; } = [];
}

public class PackageCatalog
{
    public List<Pack> Packs { get; set; } = [];
    public Dictionary<string, string> Risky { get; set; } = [];
    public Dictionary<string, List<string>> Groups { get; set; } = [];

    public static PackageCatalog Load()
    {
        using var stream = typeof(PackageCatalog).Assembly.GetManifestResourceStream("AndroidDebloater.Components.packages.json")!;
        return JsonSerializer.Deserialize<PackageCatalog>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }

    public IEnumerable<string> PackagesOf(Pack pack) => pack.Groups.SelectMany(g => Groups[g]).Distinct();

    public string? RiskOf(string package) => Risky.GetValueOrDefault(package);
}
