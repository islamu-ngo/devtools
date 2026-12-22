namespace DevTools.Cli.Output;

internal enum ExitCode
{
    Success = 0,
    Usage = 2,
    Unavailable = 3,
    Busy = 4,
    CheckFailed = 5,
    BuildFailed = 6,
    Cancelled = 7,
    Incomplete = 8,
    Drift = 9,
    Infrastructure = 10,
    Delivery = 11,
}
