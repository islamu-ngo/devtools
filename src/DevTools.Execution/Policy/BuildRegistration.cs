using System.Collections.Frozen;
using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Execution.Policy.Documents;

namespace DevTools.Execution.Policy;

internal sealed record BuildRegistration(Version Sdk, FrameworkName Framework, string OutputType,
    FrozenDictionary<RepositoryInput, Sha256Digest> Inputs)
{
    internal static BuildRegistration Bind(BuildDocument document)
    {
        var inputs = new Dictionary<RepositoryInput, Sha256Digest>();
        foreach (var (name, value) in document.Inputs)
        {
            if (!RepositoryInput.TryCreate(name, out var input) || !Sha256Digest.TryParse(value, out var digest) ||
                !inputs.TryAdd(input, digest))
            {
                throw new JsonException("Invalid approved build input.");
            }
        }

        FrameworkName framework;
        try
        {
            framework = new FrameworkName(document.FrameworkMoniker);
        }
        catch (ArgumentException error)
        {
            throw new JsonException("Invalid framework moniker.", error);
        }
        if (inputs.Count is 0 or > 4096 || framework.Identifier != ".NETCoreApp" ||
            framework.FullName != document.FrameworkMoniker || framework.Profile.Length != 0 ||
            document.OutputType is not ("Exe" or "Library") ||
            !Version.TryParse(document.SdkVersion, out var sdk) || sdk.Build < 0 || sdk.ToString(3) != document.SdkVersion)
        {
            throw new JsonException("Unsupported build profile.");
        }
        return new BuildRegistration(Sdk: sdk, Framework: framework, OutputType: document.OutputType,
            Inputs: inputs.ToFrozenDictionary());
    }
}
