namespace Nullref.ShiftMarketplace.WebsiteApi.Startup;

/// <summary>Bound from the <c>Sms</c> section.</summary>
public class SmsSettings
{
    public const string SectionName = "Sms";

    /// <summary>
    /// The shared secret the inbound webhook must send in <c>X-Sms-Secret</c>. Empty refuses every post, so an unconfigured deployment accepts nothing.
    /// // TODO(phase5-stub:SMS-INBOUND-SIGNATURE): replaced by the provider's signature check (for example Twilio's X-Twilio-Signature).
    /// </summary>
    public string InboundSecret { get; set; } = string.Empty;
}
