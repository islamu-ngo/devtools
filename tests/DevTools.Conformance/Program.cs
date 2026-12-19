using DevTools.Conformance.Contracts;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Repository;

namespace DevTools.Conformance;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args is not ["repository" or "producer"])
        {
            Console.Error.WriteLine("Expected: repository or producer");
            return 2;
        }

        try
        {
            RepositoryLayout layout = RepositoryLayout.Open(root: new DirectoryInfo(Directory.GetCurrentDirectory()));
            QualificationBaseline baseline = QualificationBaseline.Load(layout.BaselinePath);
            layout.VerifySolution(baseline);
            PackageTrial.VerifyFixtures(layout: layout, baseline: baseline);
            if (args is ["producer"])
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
