using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace DevTools.Tests.Requests;

[SupportedOSPlatform("linux")]
[NotInParallel]
public sealed class CompletionTests
{
    [Test, Property("Case", "compatible-completion")]
    public async Task ProfileProviderAndProjectRespectEveryOtherSelectorAsync()
    {
        var fixture = new InspectionExample();
        await Check(frame: "v1 0 0\nold\nbeta.login\n--project\nbeta\n--plan\n", expected: "verify\n");
        await Check(frame: "v1 0 1\nv\nbeta.login\n--project\nalpha\n--plan\n", expected: "");
        await Check(frame: "v1 0 0\n\n--unknown\n", expected: "");
        await Check(frame: "v1 1 0\nexplain\nold\n--project\nbeta\n", expected: "verify\n");
        await Check(frame: "v1 1 0\ndoctor\n\nalpha.login\n--project\nalpha\n", expected: "test\nverify\n");
        await Check(frame: "v1 1 0\nexplain\n\nmembership\n", expected: "compare\n");
        await Check(frame: "v1 1 0\ncompare\n\n", expected: "membership\n");
        await Check(frame: "v1 1 0\ncompare\n\n--project\nalpha\n", expected: "");
        await Check(frame: "v1 1 0\ntest\n\n", expected: "login\n");
        await Check(frame: "v1 1 0\ndescribe\n\nbeta.login\n--project\nbeta\n", expected: "capability\n");
        await Check(frame: "v1 4 0\nexplain\ncompare\nmembership\n--project\n\n", expected: "");
        await Check(frame: "v1 3 0\nverify\nbeta.login\n--format\n\n--project\nalpha\n", expected: "");
        await Check("v1 3 0\nverify\nlogin\n--project\n\n", "alpha\nbeta\n");
        await Check("v1 3 0\nverify\nlogin\n--profile\nintegration\n--project\nbeta\n", "unit\n");
        await Check("v1 5 0\nverify\nlogin\n--project\nalpha\n--profile\n\n", "integration\nunit\n");
        await Check("v1 5 2\nverify\nlogin\n--runtime\nlinux-x64\n--provider\npoison\n", "postgresql\n");
        await Check("v1 5 0\nverify\nlogin\n--provider\npostgresql\n--runtime\n\n", "linux-x64\n");
        await Check("v1 3 0\nverify\nshared.access\n--project\n\n", "");
        await Check("v1 3 0\nverify\nlogin\n--provider\n\n--project\nbeta\n", "");
        await Check("v1 1 0\nverify\n\n--profile\nintegration\n", "alpha.login\n");
        await Check("v1 2 3\nverify\nbeta.login\n--p\n--project\nbeta\n", "--plan\n--profile\n");
        await Check("v1 2 3\nverify\nbeta.login\n--e\n", "--expect-selection\n");
        await Check("v1 2 4\nverify\nbeta.login\n--fa\n", "");
        await Check("v1 3 4\nverify\nbeta.login\n--plan\n--fa\n", "--fast\n");
        await Check("v1 3 3\nverify\nbeta.login\n--plan\n--e\n", "");
        await Check("v1 3 0\nverify\nbeta.login\n--expect-selection\n\n", "");
        await Check("v1 1 0\nverify\n\n", "access\nalpha.login\nbeta.login\nconfiguration-validation\n");
        await Check("v1 4 4\nverify\nbeta.login\n--format\njson\n--no\n", "");
        await Check("v1 4 0\nverify\nbeta.login\n--no-color\n--format\n\n", "auto\nplain\n");
        await Check("v1 3 0\nexplain\naudit\n--profile\n\n", "");
        await Check("v1 2 0\ndescribe\ncapability\n\n--project\nbeta\n", "access\nbeta.login\n");
        await Check("v1 5 0\nverify\nbeta.login\n--project\nbeta\n--project\n\n", "");
        await Check("v1 1 0\nverify\n\n--help\n", "");
        await Check("v1 1 0\nbuild\n\n--project\nalpha\n", "unit\n");
        await Check("v1 1 0\nbuild\n\n--project\nbeta\n", "");
        await Check("v1 3 0\nbuild\nunit\n--project\n\n", "alpha\n");

        async Task Check(string frame, string expected)
        {
            string actual = await fixture.CompleteAsync(exit: 0, input: Encoding.UTF8.GetBytes(frame));
            await Assert.That(actual).IsEqualTo(expected);
        }
    }

    [Test, Property("Case", "completion-transport")]
    public async Task JsonAndLineTransportReturnIdenticalSafeCandidatesOnEveryShellAsync()
    {
        var fixture = new InspectionExample();
        string path = Path.Combine(fixture.Checkout, "..", "é sample");
        Directory.CreateSymbolicLink(path, fixture.Checkout);
        byte[] frame = Encoding.UTF8.GetBytes($"v1 5 0\nverify\nlogin\n--repository\n{fixture.Checkout}\n--project\n\n");
        foreach (string shell in new[] { "bash", "zsh", "fish", "pwsh" })
        {
            // The invoked CLI checks its own loaded assemblies before returning any successful candidates.
            string plain = await fixture.CompleteAsync(exit: 0, input: frame, shell: shell);
            await Assert.That(plain).IsEqualTo("alpha\nbeta\n");
            string json = await fixture.CompleteAsync(exit: 0, input: frame, shell: shell, machine: true);
            await Assert.That(ResultContract.Accepts(json)).IsTrue();
            using var document = JsonDocument.Parse(json);
            var answer = document.RootElement;
            await Assert.That(answer.GetProperty("operationsStarted").GetInt32()).IsEqualTo(0);
            await Assert.That(answer.GetProperty("candidates").EnumerateArray().Select(value => value.GetString())
                .SequenceEqual(["alpha", "beta"])).IsTrue();
        }
        string redirected = await fixture.CompleteAsync(exit: 3,
            input: Encoding.UTF8.GetBytes($"v1 5 0\nverify\nlogin\n--repository\n{path}\n--project\n\n"));
        await Assert.That(redirected).IsEqualTo("");
    }

    [Test, Property("Case", "completion-frames")]
    public async Task InvalidFramesAndNonScalarPrefixBoundariesYieldNoInsertionsAsync()
    {
        var fixture = new InspectionExample();
        string[] invalid =
        [
            "v1 1 0\nverify\n", "v2 0 0\n\n", "v1 0 1\né\n", "v1 0 1\n\n", "v1 0 0\n",
            "v1  0 0\n\n", "v1 0 0\nabc", "v1 0 0\r\n\n", "v1 0 0\n\u001b[0m\n", "v1 0 0\n$(private)\n",
            "v1 0 0\nlist;touch\n", "v1 0 0\nx\0y\n", "v1 0 0\n" + new string('\n', 129),
            "v1 0 0\n" + new string('x', 16377) + "\n",
        ];
        foreach (string frame in invalid)
        {
            string response = await fixture.CompleteAsync(exit: 2, input: Encoding.UTF8.GetBytes(frame));
            await Assert.That(response).IsEqualTo("");
        }
        string broken = await fixture.CompleteAsync(exit: 2, input: [.. "v1 0 0\n"u8, 0xff, 10]);
        await Assert.That(broken).IsEqualTo("");
        string exact = await fixture.CompleteAsync(exit: 0,
            input: Encoding.UTF8.GetBytes("v1 0 3\nver" + new string('x', 16373) + "\n"));
        await Assert.That(exact).IsEqualTo("verify\nversion\n");
    }
}
