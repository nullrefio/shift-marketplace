namespace Nullref.ShiftMarketplace.WebsiteApi.Middleware;

/// <summary>
/// What the request log shows for a path. Nothing in this API puts a secret in a URL path (there are no private links),
/// so the path is logged as is, minus any query string, which is where a token would go if one were ever added.
/// </summary>
public static class PathRedactor
{
    public static string Redact(string? path)
    {
        if (string.IsNullOrEmpty(path))
            return string.Empty;

        var query = path.IndexOf('?');
        return query < 0 ? path : path[..query];
    }
}
