using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Phone.Models;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Phone.Utilities;

public static class Extensions
{
    public static PhoneClinicianModel ToListModel(this DbEntity.Clinician x) => new()
    {
        ClinicianId = x.Id,
        Name = x.FirstName + " " + x.LastName,
        Number = x.Phone!,
    };

    /// <summary>A text we sent. One held for quiet hours reads as arriving when it was released.</summary>
    public static PhoneTextModel ToTextModel(this DbEntity.NotificationOutbox x) => new()
    {
        Id = x.Id,
        FromClinician = false,
        Body = x.BodyText,
        Timestamp = Utc(x.NotBeforeTimestamp ?? x.QueuedTimestamp),
    };

    /// <summary>A text the clinician sent us.</summary>
    public static PhoneTextModel ToTextModel(this DbEntity.SmsInbound x) => new()
    {
        Id = x.Id,
        FromClinician = true,
        Body = x.Body,
        Timestamp = Utc(x.ReceivedTimestamp),
    };

    public static PhoneEmailModel ToEmailModel(this DbEntity.NotificationOutbox x) => new()
    {
        Id = x.Id,
        Subject = x.Subject,
        BodyText = x.BodyText,
        BodyHtml = x.BodyHtml,
        Timestamp = Utc(x.QueuedTimestamp),
    };

    public static PhonePushModel ToPushModel(this DbEntity.NotificationOutbox x) => new()
    {
        Id = x.Id,
        Title = x.Subject,
        Body = x.BodyText,
        Timestamp = Utc(x.QueuedTimestamp),
    };

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
