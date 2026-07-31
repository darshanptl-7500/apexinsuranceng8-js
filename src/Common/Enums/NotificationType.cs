namespace Apex.Common.Enums
{
    public enum NotificationType
    {
        Email = 0,
        Sms = 1,
        InApp = 2,
        Letter = 3,
        // added 2021 - not all consumers handle this
        Push = 4
    }
}
