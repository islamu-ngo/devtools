using System.Text;
using DevTools.Cli.Grammar;
using static System.Globalization.CultureInfo;

namespace DevTools.Cli.Output;

/// <summary>Render the same safe values as the wire document, not a second selection decision.</summary>
internal static class PlainText
{
    internal static byte[] Render(InspectionResult result)
    {
        var text = new StringBuilder();
        if (result.Exit != ExitCode.Success)
        {
            text.AppendLine(InvariantCulture, $"Request refused: {Join(result.Reasons)}");
        }
        else if (result.Version is string version)
        {
            text.AppendLine(InvariantCulture, $"ISLAMU DevTools {version}");
        }
        else if (result.Intent == InspectionPurpose.Help)
        {
            text.AppendLine("ISLAMU DevTools | Inspection, audit, build, membership comparison, testing and verification");
        }
        else
        {
            text.AppendLine($"{result.Repository} | {result.Purpose} {result.Operation} {result.Scope}".TrimEnd());
            if (result.Strength is string strength)
            {
                text.AppendLine(InvariantCulture, $"Requested strength: {strength} (not executed)");
            }
            if (result.Reasons.Length != 0)
            {
                text.AppendLine(InvariantCulture, $"Reason: {Join(result.Reasons)}");
            }
        }

        if (result.Repository is not null)
        {
            text.Append(InvariantCulture, $"Authority: {result.Authority}");
            if (result.Readiness is string readiness)
            {
                text.Append(InvariantCulture, $" | Readiness: {readiness}");
            }
            if (result.BlockedConfiguration is string blocked)
            {
                text.Append(InvariantCulture, $" | Blocked configuration: {blocked}");
            }
            text.AppendLine();
        }

        if (result.Commands is { } commands)
        {
            Help(text, commands);
        }
        if (result.Kinds is { } kinds)
        {
            text.AppendLine(InvariantCulture, $"Collections: {Join(kinds)}");
        }
        if (result.Ambiguous == true)
        {
            text.AppendLine("Multiple matches. Choose a qualified ID; none was selected.");
        }
        foreach (ResourceView resource in result.Resources ?? [])
        {
            Describe(text, resource);
        }
        if (result.Resources is [])
        {
            text.AppendLine("No matching resources.");
        }
        foreach (RowView row in result.RequiredRows ?? result.Combinations ?? [])
        {
            Row(text, row);
        }
        foreach (ConflictView conflict in result.Rejected ?? [])
        {
            text.AppendLine(InvariantCulture, $"Excluded {conflict.Combination.Id}: conflicting {Join(conflict.Fields)}");
        }
        foreach (var group in (result.Facts ?? []).GroupBy(fact => (fact.Source, fact.Origin)))
        {
            text.AppendLine(InvariantCulture, $"  {group.Key.Source} ({group.Key.Origin}): {Join(group.Select(fact => $"{fact.Kind}={fact.Id}"))}");
        }
        if (result.RequiredObservations is int count)
        {
            text.AppendLine(InvariantCulture, $"Required observations: {count} | Observed: unknown");
            foreach (OwnerView owner in result.Owners ?? [])
            {
                text.AppendLine(InvariantCulture, $"  {owner.Project} ({owner.Framework}, {owner.Profile}): {owner.Required} required");
            }
            Edges(text, result.Edges ?? []);
        }
        if (result.Effects is { } effects)
        {
            text.AppendLine(InvariantCulture, $"Planned effects: {Join(effects)}");
            text.AppendLine(InvariantCulture, $"Not covered: {Join(result.Exclusions ?? [])}");
        }
        if (result.Limits is LimitView limits)
        {
            text.AppendLine(InvariantCulture, $"Declared limits: {limits.MemoryMiB} MiB, {limits.TimeoutSeconds} seconds");
        }
        if (result.SelectionRef is string reference)
        {
            text.AppendLine(InvariantCulture, $"Selection (not authorization): {reference}");
        }
        if (result.NextCursor is string cursor)
        {
            text.AppendLine(InvariantCulture, $"Incomplete. Repeat this request with --cursor {cursor}");
        }
        foreach (NextAction action in result.NextActions)
        {
            text.AppendLine($"Next: {action.Operation} {action.Kind} {action.Id}".TrimEnd());
        }
        if (result.SuggestionsOmitted == true)
        {
            text.AppendLine("Additional suggestions omitted. Refine your request.");
        }
        text.Append("No operations started.");
        return Encoding.UTF8.GetBytes(text.ToString());
    }

    private static void Help(StringBuilder text, CommandView[] commands)
    {
        foreach (CommandView command in commands)
        {
            text.Append("  islamu ").Append(command.Name);
            foreach (string role in command.Positionals)
            {
                text.Append(command.Name == "compare" ? $" {role}" : role.EndsWith('?') ? $" [{role[..^1]}]" : $" <{role}>");
            }
            foreach (OptionView option in command.Options.Where(option => option.Required))
            {
                text.Append(' ').Append(option.Name);
            }
            text.AppendLine().Append("    ").AppendLine(command.Description);
            if (commands.Length == 1)
            {
                text.AppendLine(InvariantCulture, $"    Options: {Join(command.Options.Select(option => option.Name))}");
                foreach (OptionView option in command.Options.Where(option => option.Requires is not null))
                {
                    text.AppendLine(InvariantCulture, $"    {option.Name} requires {option.Requires}");
                }
                foreach (string exclusion in command.Exclusions)
                {
                    string[] pair = exclusion.Split(':');
                    string left = pair[0] == "json" ? "--format json" : "--" + pair[0];
                    text.AppendLine(InvariantCulture, $"    {left} excludes --{pair[1]}");
                }
            }
        }
        text.AppendLine("Use <command> --help for options. Use --format plain or --format json.");
    }

    private static void Describe(StringBuilder text, ResourceView resource)
    {
        text.AppendLine(InvariantCulture, $"{resource.Kind} {resource.Id} | {resource.Owner} | {resource.Display}");
        text.AppendLine(InvariantCulture, $"  Description: {resource.Description}");
        if (resource.ExclusionOffset is int offset)
        {
            text.AppendLine(InvariantCulture, $"  Exclusions {offset + 1}–{offset + resource.Exclusions.Length} of {resource.ExclusionTotal}");
        }
        if (resource.Exclusions.Length > 0)
        {
            text.AppendLine(InvariantCulture, $"  Not covered: {Join(resource.Exclusions)}");
        }
        if (resource.Role is not null)
        {
            text.AppendLine(InvariantCulture, $"  Role: {resource.Role} | Location: {resource.Locator ?? "withheld"}");
        }
        if (resource.Projects.Length + resource.RelatedProjects.Length > 0)
        {
            text.AppendLine(InvariantCulture, $"  Projects: {Join(resource.Projects.Concat(resource.RelatedProjects))}");
        }
        foreach (RowView row in resource.Combinations)
        {
            Row(text, row);
        }
        foreach (ChoiceView choice in resource.Choices ?? [])
        {
            text.AppendLine($"  {choice.Configuration}: {choice.Readiness} {choice.Reason}".TrimEnd());
            text.AppendLine(InvariantCulture, $"  Effects: {Join(choice.Effects)} | Not covered: {Join(choice.Exclusions)}");
            Edges(text, choice.Edges);
        }
    }

    private static void Row(StringBuilder text, RowView row)
    {
        string?[] axes = [row.Solution, row.Project, row.Profile, row.Framework, row.Runtime, row.Provider];
        text.AppendLine(InvariantCulture, $"  {row.Id}: {row.Operation} {row.Subject} | {Join(axes.OfType<string>())}{(row.Default ? " (default)" : "")}");
        if (row.Members.Length > 0)
        {
            text.AppendLine(InvariantCulture, $"    All required: {Join(row.Members)}");
        }
        if (row.Prerequisites.Length > 0)
        {
            text.AppendLine(InvariantCulture, $"    Prerequisites: {Join(row.Prerequisites)}");
        }
    }

    private static void Edges(StringBuilder text, EdgeView[] edges)
    {
        foreach (EdgeView edge in edges)
        {
            text.AppendLine(InvariantCulture, $"    {edge.Scenario} ({edge.Outcome}): {edge.Owner} / {edge.Occurrence}");
        }
    }

    private static string Join(IEnumerable<string> values) => string.Join(", ", values.DefaultIfEmpty("none"));
}
