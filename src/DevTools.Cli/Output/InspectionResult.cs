using System.Text.Json.Serialization;
using DevTools.Cli.Grammar;

namespace DevTools.Cli.Output;

/// <summary>Wire-only projection. No process verdict, native payload or input paths enter discovery.</summary>
internal sealed record InspectionResult(InspectionPurpose Intent)
{
    [JsonIgnore]
    internal ExitCode Exit { get; init; }
    [JsonIgnore]
    public InspectionPurpose Intent { get; init; } = Intent;
    public int SchemaVersion => 1;
    public string Purpose => SafeProjection.Code(Intent);
    public string Outcome => Exit == ExitCode.Success ? "success" : "refused";
    public string Authority { get; init; } = "none";
    public bool Complete => NextCursor is null;
    public int OperationsStarted => 0;
    public string[] Reasons { get; init; } = [];
    public NextAction[] NextActions { get; init; } = [];
    public string? Version { get; init; }
    public string? Repository { get; init; }
    public string? Generation { get; init; }
    public string? PolicyGeneration { get; init; }
    public string? Operation { get; init; }
    public string? Scope { get; init; }
    public string? Strength { get; init; }
    public string? Readiness { get; init; }
    public string? BlockedConfiguration { get; init; }
    public string? SelectionRef { get; init; }
    public string? NextCursor { get; init; }
    public string? Collection { get; init; }
    public bool? Ambiguous { get; init; }
    public bool? SuggestionsOmitted { get; init; }
    public int? RequiredObservations { get; init; }
    public LimitView? Limits { get; init; }
    public CommandView[]? Commands { get; init; }
    public string[]? Kinds { get; init; }
    public string[]? Candidates { get; init; }
    public ResourceView[]? Resources { get; init; }
    public RowView[]? Combinations { get; init; }
    public RowView[]? RequiredRows { get; init; }
    public ConflictView[]? Rejected { get; init; }
    public FactView[]? Facts { get; init; }
    public EdgeView[]? Edges { get; init; }
    public OwnerView[]? Owners { get; init; }
    public string[]? Effects { get; init; }
    public string[]? Exclusions { get; init; }

    internal InspectionResult Refuse(Refusal reason) => this with
    {
        Exit = reason switch
        {
            Refusal.InvalidRequest or Refusal.InvalidCursor or Refusal.UnknownResource => ExitCode.Usage,
            Refusal.Cancelled => ExitCode.Cancelled,
            Refusal.Infrastructure => ExitCode.Infrastructure,
            _ => ExitCode.Unavailable,
        },
        Reasons = [SafeProjection.Code(reason)],
        NextActions = [new(reason == Refusal.InvalidRequest ? "help" : "inspect-inputs")],
    };
}
