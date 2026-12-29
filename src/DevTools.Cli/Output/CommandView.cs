using System.CommandLine;
using DevTools.Cli.Grammar;

namespace DevTools.Cli.Output;

internal sealed record CommandView(string Name, string Description, string[] Positionals, OptionView[] Options)
{
    public string Effect { get; init; } = "static";
    public string[] Formats => ["auto", "plain", "json"];
    public string[] Exclusions => Name == "verify"
        ? ["json:no-color", "json:no-motion", "plan:expect-selection", "fast:expect-selection"]
        : ["json:no-color", "json:no-motion"];

    internal static CommandView From(CommandRoute route, IEnumerable<Option> common)
    {
        string[] positions = route.Purpose switch
        {
            InspectionPurpose.Verify => ["capability"],
            InspectionPurpose.Audit => ["audit"],
            InspectionPurpose.Build => ["profile"],
            InspectionPurpose.Test => ["suite"],
            InspectionPurpose.Compare => ["membership"],
            InspectionPurpose.Completion => ["script|query", "shell"],
            InspectionPurpose.Explain => ["operation", "subject"],
            InspectionPurpose.Doctor => ["operation?", "subject?"],
            InspectionPurpose.Describe => ["kind", "id?"],
            InspectionPurpose.List => ["collection?"],
            _ => [],
        };
        return new CommandView(
            Name: route.Command.Name,
            Description: route.Command.Description ?? throw new InvalidOperationException(),
            Positionals: positions,
            Options: [.. common.Concat(route.Command.Options).Select(option =>
                new OptionView(Name: option.Name, Type: option is Option<bool> ? "flag" : "string",
                    Required: false) { Requires = route.Requires(option)?.Name })])
        {
            Effect = route.Purpose is InspectionPurpose.Audit or InspectionPurpose.Build or InspectionPurpose.Compare or InspectionPurpose.Test or InspectionPurpose.Verify
                ? route.Command.Name : "static",
        };
    }
}
