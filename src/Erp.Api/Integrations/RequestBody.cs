namespace Erp.Api.Integrations;

internal static class RequestBody
{
    /// <summary>Os bytes exatamente como chegaram, ou nulo se passarem do limite.</summary>
    public static async Task<byte[]?> ReadAsync(HttpRequest request, int limit, CancellationToken ct)
    {
        if (request.ContentLength > limit)
            return null;

        using var body = new MemoryStream();
        var buffer = new byte[16 * 1024];
        int read;

        while ((read = await request.Body.ReadAsync(buffer, ct)) > 0)
        {
            if (body.Length + read > limit)
                return null;

            body.Write(buffer, 0, read);
        }

        return body.ToArray();
    }
}
