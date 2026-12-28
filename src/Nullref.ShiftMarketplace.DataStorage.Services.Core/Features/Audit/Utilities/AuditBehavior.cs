using System.Collections.Concurrent;
using System.Reflection;
using System.Text.RegularExpressions;
using MediatR;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Services;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Audit.Utilities;

/// <summary>
/// MediatR pipeline behaviour: after a command succeeds, writes one <c>audit_event</c>. Every command is audited,
/// so a new command is covered with no extra code; the only exclusions are in <see cref="Excluded"/>. Queries pass straight through.
/// It records ids and the command's name, never the request body. A command that throws writes nothing: only changes that happened are logged.
/// </summary>
public sealed class AuditBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull, IRequest<TResponse>
{
    /// <summary>Commands that are not changes to anything that matters: a sign-in carries a password and creates no record; a template preview changes nothing.</summary>
    internal static readonly HashSet<string> Excluded = ["LoginAuthCommand", "PreviewMessageCommand"];

    private static readonly ConcurrentDictionary<Type, Shape> s_shapes = new();

    private readonly IAuditRecorder _recorder;
    private readonly DataContext _context;

    public AuditBehavior(IAuditRecorder recorder, DataContext context)
    {
        _recorder = recorder;
        _context = context;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var response = await next();

        var shape = s_shapes.GetOrAdd(typeof(TRequest), Shape.Of);
        if (!shape.IsCommand || Excluded.Contains(typeof(TRequest).Name))
            return response;

        // The id the command carried, else the id of what it created: a model's "Id", or "<Feature>Id" (BookingModel.BookingId).
        var entityId = shape.IdOf(request) ?? ReadGuid(response, "Id") ?? ReadGuid(response, shape.Feature + "Id");
        var facilityId = shape.FacilityOf(request) ?? ReadGuid(response, "FacilityId");
        facilityId ??= await FacilityOf(shape.Feature, entityId);

        await _recorder.Record(new AuditEntry(typeof(TRequest).Name, shape.Feature, entityId, facilityId, shape.Summary));
        return response;
    }

    /// <summary>A booking or shift id says which facility it is for; the audit page and the compliance export filter on it.</summary>
    private async Task<Guid?> FacilityOf(string feature, Guid? id)
    {
        if (id is null || feature is not ("Booking" or "Shift")) return null;
        var fromShift = await _context.Shift.AsNoTracking().Where(x => x.Id == id).Select(x => (Guid?)x.FacilityId).FirstOrDefaultAsync();
        return fromShift ?? await _context.Booking.AsNoTracking().Where(x => x.Id == id).Select(x => (Guid?)x.Shift.FacilityId).FirstOrDefaultAsync();
    }

    private static Guid? ReadGuid(object? source, string name)
        => source?.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance)?.GetValue(source) is Guid g && g != Guid.Empty ? g : null;

    /// <summary>What can be learned about a request type once and reused: its feature, its sentence, and where its ids are.</summary>
    private sealed record Shape(bool IsCommand, string Feature, string Summary, PropertyInfo[] Ids, PropertyInfo? FacilityId)
    {
        public Guid? IdOf(object request)
            => Ids.Select(x => x.GetValue(request)).OfType<Guid>().LastOrDefault(x => x != Guid.Empty) is var id && id != Guid.Empty ? id : null;

        public Guid? FacilityOf(object request)
            => FacilityId?.GetValue(request) is Guid g && g != Guid.Empty ? g : null;

        public static Shape Of(Type type)
        {
            var name = type.Name;
            var isCommand = name.EndsWith("Command", StringComparison.Ordinal) && type.Namespace?.EndsWith(".Commands", StringComparison.Ordinal) == true;
            var feature = type.Namespace?.Split('.').Reverse().Skip(1).FirstOrDefault() ?? "Unknown";

            var guids = type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(x => x.PropertyType == typeof(Guid)).ToArray();
            var facility = guids.FirstOrDefault(x => x.Name == "FacilityId");
            var words = Regex.Replace(name[..^"Command".Length], "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant();
            return new Shape(isCommand, feature, char.ToUpperInvariant(words[0]) + words[1..], guids.Where(x => x != facility).ToArray(), facility);
        }
    }
}
