using DevTools.Conformance.Contracts;
using DevTools.Conformance.Repository;

namespace DevTools.Conformance;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args is not ["repository"])
        {
            Console.Error.WriteLine("Expected: repository");
            return 2;
        }

        try
        {
            RepositoryLayout layout = RepositoryLayout.Open(root: new DirectoryInfo(Directory.GetCurrentDirectory()));
            QualificationBaseline baseline = QualificationBaseline.Load(layout.BaselinePath);
            await Repository.RepositoryTrial.VerifyAsync(layout: layout, baseline: baseline);
            Workflow.WorkflowTrial.Verify(expected: baseline.Workflow);
            Console.WriteLine("Repository contract passed.");
            return 0;
        }
        catch (InvalidDataException error)
        {
            Console.Error.WriteLine(error.Message);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"Repository observation incomplete: {error.GetType().Name}");
        }

        return 1;
    }
}
