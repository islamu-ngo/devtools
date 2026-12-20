namespace DevTools.Core.Catalog;

public enum CatalogError
{
    None,
    InvalidIdentity,
    DuplicateIdentity,
    InvalidDescriptor,
    InvalidRelationship,
    InvalidCombination,
    DuplicateConfiguration,
    ConflictingDefault,
    MissingObligation,
    Cycle,
    CapacityExceeded,
}
