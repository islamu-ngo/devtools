namespace DevTools.Cli.Output;

internal enum ExitCode
{
    Success = 0,
    Usage = 2,
    Unavailable = 3,
    Cancelled = 7,
    Infrastructure = 10,
    Delivery = 11,
}
