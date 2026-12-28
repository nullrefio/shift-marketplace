using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Message.Models;
using Nullref.ShiftMarketplace.Integrations.Notifications.Services;
using Nullref.ShiftMarketplace.Integrations.Notifications.Templates;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Message.Services;

public interface IMessageService
{
    [QueryMethod("List")]
    Task<List<MessageTemplateModel>> ListTemplates();

    [CommandMethod("Save")]
    Task<MessageTemplateModel> SaveTemplate(NotificationKindConstants kind, NotificationChannelConstants channel, SaveMessageTemplateModel model);

    /// <summary>Goes back to the built-in wording.</summary>
    [CommandMethod("Reset")]
    Task ResetTemplate(NotificationKindConstants kind, NotificationChannelConstants channel);

    /// <summary>Renders a template with sample values, without saving it. Not audited: nothing changes.</summary>
    [CommandMethod("Preview")]
    Task<MessagePreviewModel> PreviewTemplate(NotificationKindConstants kind, NotificationChannelConstants channel, SaveMessageTemplateModel model);
}

/// <summary>
/// The wording of each notification per kind × channel. The built-in text lives in
/// <see cref="BuiltInTemplates"/>; an admin's row in <c>message_template</c> replaces it. <c>MessageTemplateManage</c> (Admin) only.
/// </summary>
[ScopedLifetime]
public class MessageService : ServiceBase, IMessageService
{
    public MessageService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<List<MessageTemplateModel>> ListTemplates()
    {
        await RequirePermission(PermissionConstants.MessageTemplateManage);

        var custom = await _context.MessageTemplate.AsNoTracking().ToListAsync();
        return MergeFields.Kinds
            .SelectMany(kind => MergeFields.Channels.Select(channel => Model(kind, channel, custom.FirstOrDefault(x => x.Kind == kind && x.Channel == channel))))
            .ToList();
    }

    public async Task<MessageTemplateModel> SaveTemplate(NotificationKindConstants kind, NotificationChannelConstants channel, SaveMessageTemplateModel model)
    {
        model.Validate();
        var caller = await RequirePermission(PermissionConstants.MessageTemplateManage);
        Check(kind, channel, model);

        var row = await _context.MessageTemplate.FirstOrDefaultAsync(x => x.Kind == kind && x.Channel == channel);
        if (row is null)
        {
            row = new DbEntity.MessageTemplate { Kind = kind, Channel = channel };
            _context.AddItem(row);
        }

        row.Subject = channel == NotificationChannelConstants.Sms ? null : model.Subject;
        row.BodyText = model.BodyText;
        row.BodyHtml = channel == NotificationChannelConstants.Email && !string.IsNullOrWhiteSpace(model.BodyHtml) ? model.BodyHtml : null;
        row.UpdatedByUserId = caller.Id;
        await _context.SaveChangesAsync();
        return Model(kind, channel, row);
    }

    public async Task ResetTemplate(NotificationKindConstants kind, NotificationChannelConstants channel)
    {
        await RequirePermission(PermissionConstants.MessageTemplateManage);
        EnsureEditable(kind, channel);

        var row = await _context.MessageTemplate.FirstOrDefaultAsync(x => x.Kind == kind && x.Channel == channel);
        if (row is null) return;
        _context.DeleteItem(row);
        await _context.SaveChangesAsync();
    }

    public async Task<MessagePreviewModel> PreviewTemplate(NotificationKindConstants kind, NotificationChannelConstants channel, SaveMessageTemplateModel model)
    {
        model.Validate();
        await RequirePermission(PermissionConstants.MessageTemplateManage);
        EnsureEditable(kind, channel);

        var builtIn = BuiltInTemplates.Get(kind, channel);
        var template = new TemplateText(model.Subject ?? builtIn.Subject, model.BodyText, string.IsNullOrWhiteSpace(model.BodyHtml) ? null : model.BodyHtml);
        var fields = Samples(kind);
        var composed = MessageComposer.Fill(template, builtIn, fields, channel, $"{kind}.{channel}");
        return new MessagePreviewModel
        {
            Subject = composed.Subject,
            Text = composed.Text,
            Html = composed.Html,
            Length = composed.Text.Length,
            Limit = channel == NotificationChannelConstants.Sms ? TemplateRenderer.SmsLimit : DbEntity.MessageTemplate.MaxLengthValues.BodyText,
        };
    }

    private static Dictionary<string, string> Samples(NotificationKindConstants kind)
    {
        var fields = MergeFields.Samples(kind).ToDictionary(x => x.Key, x => x.Value);
        // The sample link is what a real short link looks like, so the preview shows the real length.
        fields["link"] = "https://shiftmarketplace.cc/s/aB3dE9xK";
        fields["linkLine"] = $"Open in Shift Marketplace: {fields["link"]}";
        return fields;
    }

    private static void EnsureEditable(NotificationKindConstants kind, NotificationChannelConstants channel)
    {
        if (!MergeFields.Kinds.Contains(kind) || !MergeFields.Channels.Contains(channel))
            throw new RequestValidationException(nameof(channel), "That message cannot be edited.");
    }

    /// <summary>Refuses a placeholder the kind cannot fill, a missing headline, or a text that will not fit one message.</summary>
    private static void Check(NotificationKindConstants kind, NotificationChannelConstants channel, SaveMessageTemplateModel model)
    {
        EnsureEditable(kind, channel);

        if (channel != NotificationChannelConstants.Sms && string.IsNullOrWhiteSpace(model.Subject))
            throw new RequestValidationException(nameof(model.Subject), "Write the headline.");

        var unknown = new[] { model.Subject, model.BodyText, model.BodyHtml }
            .Where(x => !string.IsNullOrEmpty(x))
            .SelectMany(x => TemplateRenderer.Unknown(x!, kind))
            .Distinct()
            .ToList();
        if (unknown.Count > 0)
            throw new RequestValidationException(nameof(model.BodyText), $"These placeholders are not available here: {string.Join(", ", unknown.Select(x => "{{" + x + "}}"))}.");

        if (channel == NotificationChannelConstants.Sms)
        {
            var rendered = TemplateRenderer.Render(model.BodyText, Samples(kind));
            if (rendered.Length > TemplateRenderer.SmsLimit)
                throw new RequestValidationException(nameof(model.BodyText), $"A text message holds {TemplateRenderer.SmsLimit} characters; this one is {rendered.Length} with the link in.");
        }
    }

    private static MessageTemplateModel Model(NotificationKindConstants kind, NotificationChannelConstants channel, DbEntity.MessageTemplate? custom)
    {
        var builtIn = BuiltInTemplates.Get(kind, channel);
        return new MessageTemplateModel
        {
            Kind = kind,
            Channel = channel,
            IsCustom = custom is not null,
            Subject = custom is null ? builtIn.Subject : custom.Subject,
            BodyText = custom?.BodyText ?? builtIn.Text,
            BodyHtml = custom is null ? builtIn.Html : custom.BodyHtml,
            DefaultSubject = builtIn.Subject,
            DefaultBodyText = builtIn.Text,
            MergeFields = MergeFields.For(kind).Select(x => new MergeFieldModel { Name = x.Name, Description = x.Description, Sample = x.Sample }).ToList(),
        };
    }
}
