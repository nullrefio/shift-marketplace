namespace Nullref.ShiftMarketplace.Infrastructure.Tests;

public class GeoDistanceTests
{
    [Fact]
    public void Miles_SamePoint_IsZero()
        => Assert.Equal(0d, GeoDistance.Miles(41.8781, -87.6298, 41.8781, -87.6298), 6);

    [Fact]
    public void Miles_ChicagoToMilwaukee_IsAboutNinety()
    {
        var miles = GeoDistance.Miles(41.8781, -87.6298, 43.0389, -87.9065);
        Assert.InRange(miles, 80d, 95d);
    }

    [Fact]
    public void MilesOrNull_MissingCoordinate_IsNullNotZero()
        => Assert.Null(GeoDistance.MilesOrNull(41.8, -87.6, null, -87.9));

    [Theory]
    [InlineData(32.9, -96.9, 50)]      // north Texas
    [InlineData(64.8, -147.7, 100)]    // Fairbanks: longitude degrees are short
    [InlineData(0.0, 0.0, 30)]
    [InlineData(40.7, -179.9, 40)]     // near the antimeridian
    public void BoundingBox_ContainsEveryPointWithinTheRadius(double latitude, double longitude, double miles)
    {
        var box = GeoDistance.BoundingBox(latitude, longitude, miles);
        foreach (var bearing in Enumerable.Range(0, 36).Select(x => x * 10d * Math.PI / 180d))
        {
            // A point exactly on the radius, found by walking the bearing on a sphere.
            var angular = (miles * 0.999) / 3958.7613;
            var lat1 = latitude * Math.PI / 180d;
            var lon1 = longitude * Math.PI / 180d;
            var lat2 = Math.Asin(Math.Sin(lat1) * Math.Cos(angular) + Math.Cos(lat1) * Math.Sin(angular) * Math.Cos(bearing));
            var lon2 = lon1 + Math.Atan2(Math.Sin(bearing) * Math.Sin(angular) * Math.Cos(lat1), Math.Cos(angular) - Math.Sin(lat1) * Math.Sin(lat2));
            var pointLatitude = lat2 * 180d / Math.PI;
            var pointLongitude = ((lon2 * 180d / Math.PI) + 540d) % 360d - 180d;

            Assert.InRange(pointLatitude, box.MinLatitude, box.MaxLatitude);
            if (box.MinLongitude > -180d || box.MaxLongitude < 180d)
                Assert.InRange(pointLongitude, box.MinLongitude, box.MaxLongitude);
        }
    }

    [Fact]
    public void BoundingBox_IsNarrowForASmallRadius()
    {
        var box = GeoDistance.BoundingBox(32.9, -96.9, 50);
        Assert.InRange(box.MaxLatitude - box.MinLatitude, 1.4d, 1.5d);
        Assert.InRange(box.MaxLongitude - box.MinLongitude, 1.6d, 1.9d);
    }
}
