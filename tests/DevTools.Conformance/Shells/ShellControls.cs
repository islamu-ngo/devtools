using System.Runtime.Versioning;
using System.Security.Cryptography;

namespace DevTools.Conformance.Shells;

[SupportedOSPlatform("linux")]
internal static class ShellControls
{
    private const string _profile = "islamu verify c42 --profile ";

    internal static async Task VerifyAsync(ShellFixture fixture, ShellEngine engine, string script)
    {
        TerminalProfile profile = TerminalProfile.For(engine);
        await LocalToolAsync(fixture, engine, script, profile);
        await LiteralAsync(fixture, engine, script, profile);
        await RefuseAsync(fixture, engine, script, profile, nested: true);
        await RefuseAsync(fixture, engine, script, profile, nested: false);
        await FaultyProducerAsync(fixture, engine, script, profile, timeout: false);
        await FaultyProducerAsync(fixture, engine, script, profile, timeout: true);
        fixture.RequireIsolation();
    }

    private static async Task LocalToolAsync(ShellFixture fixture, ShellEngine engine, string script, TerminalProfile profile)
    {
        Console.WriteLine("Checking opt-in local-tool prefix.");
        var start = fixture.Start(script, profile.Command);
        start.Environment["ISLAMU_LOCAL_TOOL_PREFIX"] = "1";
        await using var terminal = new TerminalSession(start);
        await terminal.InitializeAsync(engine, profile.Setup);
        const string Prefix = "dotnet tool run islamu -- verify c42 --profile ";
        await terminal.InsertAsync(Prefix + "inte", Prefix + "integration");
        const string Other = "dotnet tool run another -- verify c42 --profile inte";
        await terminal.InsertAsync(Other, Other);
    }

    private static async Task LiteralAsync(ShellFixture fixture, ShellEngine engine, string script, TerminalProfile profile)
    {
        await using var terminal = new TerminalSession(fixture.Start(script, profile.Command));
        await terminal.InitializeAsync(engine, profile.Setup);
        string quoted = $"islamu verify c42 --repository \"{fixture.Checkout}\" --profile ";
        Console.WriteLine("Checking quoted Unicode root.");
        await terminal.InsertAsync(quoted + "inte", quoted + "integration");
        const string Provider = "islamu verify c42 --profile integration --provider ";
        Console.WriteLine("Checking unavailable provider.");
        await terminal.InsertAsync(Provider + "po", Provider + "postgresql");
        const string Tail = " --project m43";
        string incompatible = _profile + "inte" + Tail;
        Console.WriteLine("Checking selector after cursor.");
        await terminal.InsertAsync(incompatible, incompatible, moveLeft: Tail.Length);
        const string CorrectTail = " --project m42";
        Console.WriteLine("Checking compatible selector after cursor.");
        await terminal.InsertAsync(_profile + "inte" + CorrectTail, _profile + "integration" + CorrectTail,
            moveLeft: CorrectTail.Length);
        Console.WriteLine("Checking command replacement with a retained subject and project.");
        const string Matching = " c42 --project m42 --plan";
        const string Conflicting = " c42 --project m43 --plan";
        await terminal.InsertAsync(input: "islamu v" + Matching, expected: "islamu verify" + Matching, moveLeft: Matching.Length);
        await terminal.InsertAsync(input: "islamu v" + Conflicting, expected: "islamu v" + Conflicting, moveLeft: Conflicting.Length);
        const string Hostile = "islamu verify $(private) --profile inte";
        Console.WriteLine("Checking hostile token.");
        await terminal.InsertAsync(Hostile, Hostile);
    }

    private static async Task FaultyProducerAsync(ShellFixture fixture, ShellEngine engine, string script,
        TerminalProfile profile, bool timeout)
    {
        string directory = Directory.CreateTempSubdirectory("bad-completion-").FullName;
        string producer = Path.Combine(directory, "bad-reply");
        string marker = Path.Combine(directory, "started");
        File.WriteAllText(producer, """
            set -eu
            test "$1" = completion && test "$2" = query
            printf 'started' > "${0%/*}/started"
            printf 'integration\n'
            """ + (timeout ? "\nexec /usr/bin/sleep 5\n" : "\nprintf 'invalid frame'\n"));
        var start = fixture.Start(script, profile.Command);
        const string Host = "/usr/bin/bash";
        start.Environment["ISLAMU_DOTNET"] = Host;
        start.Environment["ISLAMU_ENTRY"] = producer;
        start.Environment["ISLAMU_DOTNET_SHA256"] = Digest(Host);
        start.Environment["ISLAMU_ENTRY_SHA256"] = Digest(producer);
        Console.WriteLine(timeout ? "Checking timeout." : "Checking malformed reply.");
        await using var terminal = new TerminalSession(start);
        await terminal.InitializeAsync(engine, profile.Setup);
        await terminal.InsertAsync(_profile + "inte", _profile + "inte");
        if (!File.Exists(marker))
        {
            throw new InvalidDataException("The failing completion producer was not reached.");
        }

        static string Digest(string file) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
    }

    private static async Task RefuseAsync(ShellFixture fixture, ShellEngine engine, string script, TerminalProfile profile, bool nested)
    {
        var start = fixture.Start(script, profile.Command);
        if (nested)
        {
            start.WorkingDirectory = fixture.Nested;
        }
        else
        {
            start.Environment["ISLAMU_ENTRY_SHA256"] = new string('0', 64);
        }

        Console.WriteLine(nested ? "Checking nested manifest." : "Checking stale binding.");
        await using var terminal = new TerminalSession(start);
        await terminal.InitializeAsync(engine, profile.Setup);
        await terminal.InsertAsync(_profile + "inte", _profile + "inte");
    }
}
