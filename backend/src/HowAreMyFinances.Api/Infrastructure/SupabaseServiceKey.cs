using System.Net.Http.Headers;

namespace HowAreMyFinances.Api.Infrastructure;

internal static class SupabaseServiceKey
{
    public static void AddServiceKey(this HttpRequestMessage request, string serviceKey)
    {
        request.Headers.Add("apikey", serviceKey);
        // Legacy service_role keys are JWTs and also go in Authorization; the newer sb_secret_ keys
        // must only be sent as apikey.
        if (serviceKey.StartsWith("eyJ", StringComparison.Ordinal))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", serviceKey);
    }
}
