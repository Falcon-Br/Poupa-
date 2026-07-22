using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace PoupaPlus.Tests.Integration.E2E;

internal sealed record AuthenticatedSession(
    Guid UserId,
    string SessionCookie,
    string AntiforgeryCookie,
    string AntiforgeryToken)
{
    public HttpRequestMessage CreateRequest(
        HttpMethod method,
        string path,
        HttpContent? content = null,
        bool includeAntiforgery = false)
    {
        var request = new HttpRequestMessage(method, path)
        {
            Content = content
        };
        request.Headers.TryAddWithoutValidation(
            "Cookie",
            includeAntiforgery
                ? SessionCookie + "; " + AntiforgeryCookie
                : SessionCookie);
        if (includeAntiforgery)
        {
            request.Headers.TryAddWithoutValidation("X-CSRF-TOKEN", AntiforgeryToken);
        }

        return request;
    }
}

internal static class SecurityE2EClient
{
    public static async Task<AuthenticatedSession> RegisterAsync(
        HttpClient client,
        Guid userId,
        string email,
        string password = "correct-horse")
    {
        using var registerResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new
            {
                id = userId,
                name = "User " + userId.ToString("N"),
                email,
                password
            });
        if (registerResponse.StatusCode != HttpStatusCode.Created)
        {
            throw new InvalidOperationException(
                "Registration failed with " + (int)registerResponse.StatusCode + ": " +
                await registerResponse.Content.ReadAsStringAsync());
        }

        var sessionCookie = ExtractCookie(registerResponse, "__Host-PoupaPlus.Session");
        using var antiforgeryRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/antiforgery");
        antiforgeryRequest.Headers.TryAddWithoutValidation("Cookie", sessionCookie);
        using var antiforgeryResponse = await client.SendAsync(antiforgeryRequest);
        if (antiforgeryResponse.StatusCode != HttpStatusCode.OK)
        {
            throw new InvalidOperationException(
                "Antiforgery issuance failed with " + (int)antiforgeryResponse.StatusCode + ": " +
                await antiforgeryResponse.Content.ReadAsStringAsync());
        }

        var antiforgeryCookie = ExtractCookie(
            antiforgeryResponse,
            "__Host-PoupaPlus.Antiforgery");
        using var document = JsonDocument.Parse(
            await antiforgeryResponse.Content.ReadAsStringAsync());
        var token = document.RootElement.GetProperty("token").GetString()
            ?? throw new InvalidOperationException("The antiforgery token was empty.");

        return new AuthenticatedSession(
            userId,
            sessionCookie,
            antiforgeryCookie,
            token);
    }

    public static async Task<string> ReadProblemCodeAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("code").GetString()
            ?? throw new InvalidOperationException("The ProblemDetails response did not contain a code.");
    }

    private static string ExtractCookie(HttpResponseMessage response, string cookieName)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var setCookieValues))
        {
            throw new InvalidOperationException("The response did not set " + cookieName + ".");
        }

        var prefix = cookieName + "=";
        return setCookieValues
            .Select(value => value.Split(';', 2)[0])
            .Single(value => value.StartsWith(prefix, StringComparison.Ordinal));
    }
}
