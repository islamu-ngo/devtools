using DevTools.Conformance.Builds;
using DevTools.Conformance.Cases;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Discovery;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Repository;
using DevTools.Conformance.Shells;

namespace DevTools.Conformance;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args is not (["repository" or "producer" or "cases" or "discovery" or "shells" or "native"] or
            ["cases", "discover"] or ["shells", "prepare"] or ["native", "verification" or "interruptions" or "publications"]))
        {
            Console.Error.WriteLine("Expected: repository, producer, discovery, shells prepare, shells, native [verification|interruptions|publications], cases discover or cases");
            return 2;
        }

        try
        {
            RepositoryLayout layout = RepositoryLayout.Open(root: new DirectoryInfo(Directory.GetCurrentDirectory()));
            QualificationBaseline baseline = QualificationBaseline.Load(layout.BaselinePath);
            layout.VerifySolution(baseline);
            PackageTrial.Verify(layout: layout, baseline: baseline);
            if (args is ["cases", ..])
            {
                CaseTrial trial = await CaseTrial.BindAsync(layout: layout, baseline: baseline);
                if (args is ["cases", "discover"])
                {
                    await trial.DiscoverAsync();
                }
                else
                {
                    trial.Verify();
                }
            }
            else if (args[0] == "shells")
            {
                if (!OperatingSystem.IsLinux())
                {
                    throw new InvalidDataException("No qualified shell transport on this host.");
                }
                bool prepare = args is ["shells", "prepare"];
                var entry = await PreparedEntry.BindAsync(layout: layout, baseline: baseline, prepare: prepare);
                if (!prepare)
                {
                    await ShellTrial.VerifyAsync(layout: layout, entry: entry, baseline: baseline);
                }
            }
            else if (args is ["discovery"])
            {
                if (!OperatingSystem.IsLinux())
                {
                    throw new InvalidDataException("No qualified discovery fixture on this host.");
                }
                await DiscoveryTrial.VerifyAsync(layout: layout, baseline: baseline);
            }
            else if (args is ["native", ..])
            {
                if (!OperatingSystem.IsLinux())
                {
                    throw new InvalidDataException("No qualified native fixture on this host.");
                }
                await NativeTrial.VerifyAsync(layout: layout, baseline: baseline, slice: args.Length == 2 ? args[1] : null);
            }
            else if (args is ["producer"])
            {
                await ProducerTrial.VerifyAsync(layout: layout, baseline: baseline);
                Console.WriteLine("Producer controls passed.");
            }
            else
            {
                await Repository.RepositoryTrial.VerifyAsync(layout: layout, baseline: baseline);
                Workflow.WorkflowTrial.Verify(expected: baseline.Workflow);
                Console.WriteLine("Repository contract passed.");
            }
            return 0;
        }
        catch (InvalidDataException error)
        {
            Console.Error.WriteLine(error.Message);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"Laboratory observation incomplete: {error.GetType().Name}");
        }

        return 1;
    }
}
