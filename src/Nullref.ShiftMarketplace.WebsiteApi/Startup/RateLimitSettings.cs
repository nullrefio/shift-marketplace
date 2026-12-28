namespace Nullref.ShiftMarketplace.WebsiteApi.Startup;

/// <summary>Bound from the <c>RateLimit</c> section. Counts are requests per client address per minute.</summary>
public class RateLimitSettings
{
    public const string LoginPolicy = "login";
    public const string SmsInboundPolicy = "sms-inbound";

    /// <summary>Every request, per client address.</summary>
    public int GlobalPerMinute { get; set; } = 600;

    /// <summary>Sign-in attempts.</summary>
    public int LoginPerMinute { get; set; } = 10;

    /// <summary>Texts posted to the inbound webhook.</summary>
    public int SmsInboundPerMinute { get; set; } = 120;
}
