namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.CredentialExpiry.Utilities;

/// <summary>A confirmed future booking of a clinician: the shifts a lapsing credential puts at risk.</summary>
internal sealed record UpcomingBooking(Guid ClinicianId, DateTime StartTimestamp);
