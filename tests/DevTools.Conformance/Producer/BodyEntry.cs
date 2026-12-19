namespace DevTools.Conformance.Producer;

internal sealed record BodyEntry(string Occurrence, AttemptOutcome Outcome)
{
    internal static BodyEntry Parse(string line)
    {
        string[] fields = line.Split(':');
        if (fields.Length != 2 || string.IsNullOrWhiteSpace(fields[0]) ||
            !Enum.TryParse(fields[1], out AttemptOutcome outcome) || fields[1] != Enum.GetName(outcome))
        {
            throw new InvalidDataException("Unidentified fixture body entry.");
        }

        return new BodyEntry(Occurrence: fields[0], Outcome: outcome);
    }
}
