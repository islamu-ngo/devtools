using System.CommandLine;
using DevTools.Cli.Grammar;

namespace DevTools.Cli.Output;

internal sealed record CommandView(string Name, string Description, string[] Positionals, OptionView[] Options)
{
    public string Effect { get; init; } = "static";
    public string[] Formats => ["auto", "plain", "json"];
    public string[] Exclusions => ["json:no-color", "json:no-motion"];

    internal static CommandView From(CommandRoute route, IEnumerable<Option> common)
    {
        string[] positions = route.Purpose switch
        {
            InspectionPurpose.Plan => ["capability"],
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
                    Required: route.Purpose == InspectionPurpose.Plan && option.Name == "--plan"))])
        {
            Effect = route.Purpose is InspectionPurpose.Audit or InspectionPurpose.Build or InspectionPurpose.Compare or InspectionPurpose.Test
                ? route.Command.Name : "static",
        };
    }
}
