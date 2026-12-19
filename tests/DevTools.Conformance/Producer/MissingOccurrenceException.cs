namespace DevTools.Conformance.Producer;

internal sealed class MissingOccurrenceException : Exception
{
    internal MissingOccurrenceException() : base("A selected native row was not reported.")
    {
    }
}
