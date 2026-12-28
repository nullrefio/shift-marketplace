namespace Nullref.ShiftMarketplace.Infrastructure;

/// <summary>
/// Bound from the <c>Demo</c> section. Switches that exist only so a demonstration can show the whole product from one sign-in;
/// all are off unless a deployment turns them on.
/// </summary>
public class DemoSettings
{
    public const string SectionName = "Demo";

    /// <summary>
    /// Any signed-in account may open a clinician's phone preview, not only staff with <c>PhonePreview</c>. Meant for demonstration data only:
    /// the preview shows everything a clinician was sent.
    /// </summary>
    public bool PhonePreviewForEveryone { get; set; }
}
