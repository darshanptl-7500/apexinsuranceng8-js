namespace Apex.Common.Enums
{
    public enum PolicyStatus
    {
        Draft = 0,
        Quoted = 1,
        Bound = 2,
        Active = 3,
        Endorsed = 4,
        Cancelled = 5,
        Expired = 6,
        Lapsed = 7,
        // TODO(2019): PendingUnderwriting was added without DB migration script
        PendingUnderwriting = 8
    }
}
