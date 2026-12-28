namespace Nullref.ShiftMarketplace.Infrastructure;

/// <summary>
/// Great-circle distance for "shifts within N miles". Coordinates come from the GeoLocation
/// service (ZIP centroids), so the result is a planning distance, not a driving distance.
/// Pure function; no clock, no database.
/// </summary>
public static class GeoDistance
{
    private const double EarthRadiusMiles = 3958.7613;

    /// <summary>Haversine distance in statute miles.</summary>
    public static double Miles(double latitude1, double longitude1, double latitude2, double longitude2)
    {
        var dLat = ToRadians(latitude2 - latitude1);
        var dLon = ToRadians(longitude2 - longitude1);
        var a = Math.Pow(Math.Sin(dLat / 2), 2)
              + Math.Cos(ToRadians(latitude1)) * Math.Cos(ToRadians(latitude2)) * Math.Pow(Math.Sin(dLon / 2), 2);
        return 2 * EarthRadiusMiles * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    /// <summary>Distance when both points are known; null otherwise (never a guessed zero).</summary>
    public static double? MilesOrNull(double? latitude1, double? longitude1, double? latitude2, double? longitude2)
        => latitude1 is null || longitude1 is null || latitude2 is null || longitude2 is null
            ? null
            : Miles(latitude1.Value, longitude1.Value, latitude2.Value, longitude2.Value);

    /// <summary>The same sphere <see cref="Miles"/> uses, so the box is never smaller than the radius; 0.5% wider to absorb rounding.</summary>
    private const double MilesPerDegreeOfLatitude = EarthRadiusMiles * Math.PI / 180d / 1.005;

    /// <summary>
    /// The smallest latitude/longitude box that contains every point within <paramref name="miles"/> of the centre. A cheap filter a database can
    /// use before the exact <see cref="Miles"/> check: every point inside the radius is inside the box, a few corner points outside the radius are too.
    /// Near a pole, or when the box would cross the antimeridian, the longitude span is the whole world (never a box that drops a candidate).
    /// </summary>
    public static (double MinLatitude, double MaxLatitude, double MinLongitude, double MaxLongitude) BoundingBox(double latitude, double longitude, double miles)
    {
        var latitudeDelta = miles / MilesPerDegreeOfLatitude;
        var minLatitude = Math.Max(-90d, latitude - latitudeDelta);
        var maxLatitude = Math.Min(90d, latitude + latitudeDelta);

        // Longitude degrees shrink with latitude; use the latitude of the box edge nearest a pole, where they are shortest.
        var widest = Math.Max(Math.Abs(minLatitude), Math.Abs(maxLatitude));
        var cosine = Math.Cos(ToRadians(widest));
        if (cosine < 0.01)
            return (minLatitude, maxLatitude, -180d, 180d);

        var longitudeDelta = miles / (MilesPerDegreeOfLatitude * cosine);
        var minLongitude = longitude - longitudeDelta;
        var maxLongitude = longitude + longitudeDelta;
        return minLongitude < -180d || maxLongitude > 180d
            ? (minLatitude, maxLatitude, -180d, 180d)
            : (minLatitude, maxLatitude, minLongitude, maxLongitude);
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180d;
}
