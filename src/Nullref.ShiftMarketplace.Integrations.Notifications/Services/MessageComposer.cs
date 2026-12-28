using Nullref.ShiftMarketplace.Integrations.Notifications.Templates;

namespace Nullref.ShiftMarketplace.Integrations.Notifications.Services;

/// <summary>A message with its placeholders filled, ready for a transport.</summary>
public sealed record ComposedMessage(string? Subject, string Text, string? Html, string TemplateKey);

/// <summary>Chooses the template (an admin's override, else the built-in), fills it and fits it to the channel.</summary>
public interface IMessageComposer
{
    Task<ComposedMessage> Compose(NotificationRequest request, NotificationChannelConstants channel);
}

[ScopedLifetime]
public sealed class MessageComposer : IMessageComposer
{
    private readonly DataContext _context;
    private readonly NotificationSettings _settings;
    private readonly IShortLinks _shortLinks;

    public MessageComposer(DataContext context, NotificationSettings settings, IShortLinks shortLinks)
    {
        _context = context.ThrowIfArgumentNull();
        _settings = settings.ThrowIfArgumentNull();
        _shortLinks = shortLinks.ThrowIfArgumentNull();
    }

    public async Task<ComposedMessage> Compose(NotificationRequest request, NotificationChannelConstants channel)
    {
        var custom = await Override(request.Kind, channel);
        var builtIn = BuiltInTemplates.Get(request.Kind, channel);
        var template = custom is null ? builtIn : new TemplateText(custom.Subject ?? builtIn.Subject, custom.BodyText, custom.BodyHtml);
        var key = $"{request.Kind}.{channel}" + (custom is null ? string.Empty : ".Custom");

        var fields = await Fields(request);
        return Fill(template, builtIn, fields, channel, key);
    }

    // One scope is one request (or one seed run), so the admin's templates are read once per scope.
    private Dictionary<(NotificationKindConstants, NotificationChannelConstants), DbEntity.MessageTemplate>? _overrides;

    private async Task<DbEntity.MessageTemplate?> Override(NotificationKindConstants kind, NotificationChannelConstants channel)
    {
        _overrides ??= (await _context.MessageTemplate.AsNoTracking().ToListAsync()).ToDictionary(x => (x.Kind, x.Channel));
        return _overrides.GetValueOrDefault((kind, channel));
    }

    /// <summary>Fills a template. Public and pure so the editor's live preview renders exactly what a send would.</summary>
    public static ComposedMessage Fill(TemplateText template, TemplateText builtIn, IReadOnlyDictionary<string, string> fields, NotificationChannelConstants channel, string key)
    {
        var subject = template.Subject is null ? null : TemplateRenderer.Render(template.Subject, fields).Trim();
        var text = TemplateRenderer.Render(template.Text, fields).Trim();
        string? html = null;

        if (channel == NotificationChannelConstants.Sms)
            text = TemplateRenderer.FitSms(text, fields.GetValueOrDefault("link", string.Empty));

        if (channel == NotificationChannelConstants.Email)
        {
            html = template.Html is not null
                ? TemplateRenderer.Render(template.Html, fields, html: true)
                : TemplateRenderer.Render(builtIn.Html ?? string.Empty, new Dictionary<string, string>(fields) { ["body"] = text }, html: true).Replace("\n", "<br>");
        }

        return new ComposedMessage(subject, text, html, key);
    }

    private async Task<IReadOnlyDictionary<string, string>> Fields(NotificationRequest request)
    {
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        if (request.Fields is not null)
            foreach (var (name, value) in request.Fields) fields[name] = value;

        var first = request.ToName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? request.ToName;
        fields["name"] = request.ToName;
        fields["firstName"] = first;
        fields["subject"] = request.Subject;
        fields["body"] = request.Body;

        if (!fields.ContainsKey("link"))
        {
            var baseUrl = _settings.PublicBaseUrl.TrimEnd('/');
            fields["link"] = request.ShiftId is { } shiftId ? $"{baseUrl}/s/{await _shortLinks.ForShift(shiftId)}" : baseUrl;
        }

        fields["linkLine"] = $"Open in Shift Marketplace: {fields["link"]}";
        return fields;
    }
}
