namespace Apex.Common.Enums
{
    public enum ClaimStatus
    {
        Reported = 0,
        UnderReview = 1,
        Investigation = 2,
        Approved = 3,
        Denied = 4,
        Paid = 5,
        Closed = 6,
        Reopened = 7,
        // legacy alias - don't rename, breaks reporting cube
        PendingPayment = 8,
        // FIXME(2018): "Open" used interchangeably with Reported in claims screens
        Open = Reported
    }
}
