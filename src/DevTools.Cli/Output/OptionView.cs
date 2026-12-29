namespace DevTools.Cli.Output;

internal sealed record OptionView(string Name, string Type, bool Required)
{
    public int Maximum => 1;
    public string? Requires { get; init; }
}
