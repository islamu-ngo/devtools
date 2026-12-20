namespace DevTools.Cli.Output;

internal enum Refusal
{
    InvalidRequest,
    InvalidCursor,
    UnknownResource,
    InvalidCatalog,
    RepositoryUnavailable,
    ResultTooLarge,
    Cancelled,
    Infrastructure,
}
