using Nullref.ShiftMarketplace.Infrastructure;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Booking.Utilities;

/// <summary>How far a clinician was from the facility when they checked in or out. A planning distance, in whole meters.</summary>
public static class Geofence
{
    public const double MetersPerMile = 1609.344;

    /// <summary>Meters between the reading and the facility, or null when either place is unknown (never a guessed zero).</summary>
    public static int? DistanceMeters(double? latitude, double? longitude, double? facilityLatitude, double? facilityLongitude)
        => GeoDistance.MilesOrNull(latitude, longitude, facilityLatitude, facilityLongitude) is { } miles ? (int)Math.Round(miles * MetersPerMile) : null;

    public static bool IsOutside(int? distanceMeters, int radiusMeters) => distanceMeters is { } meters && meters > radiusMeters;

    /// <summary>"1.2 mi", or "300 ft" for a short way, as shown to a clinician.</summary>
    public static string Describe(int meters)
        => meters < 800 ? $"{Math.Round(meters * 3.28084 / 50) * 50:0} ft" : $"{meters / MetersPerMile:0.#} mi";
}
