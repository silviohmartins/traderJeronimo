using SPTarkov.Server.Core.Models.Spt.Mod;

namespace traderJeronimo;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.jero.traderJeronimo";
    public string Name { get; init; } = "Trader Jeronimo";
    public string Author { get; init; } = "jero";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("2.0.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~5.0.0");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "MIT";
    public bool HasPrepatcher { get; init; } = false;
}
