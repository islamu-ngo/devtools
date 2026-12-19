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
            await RepositoryTrial.VerifyAsync();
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
