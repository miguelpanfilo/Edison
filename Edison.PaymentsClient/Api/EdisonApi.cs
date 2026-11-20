using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Edison.PaymentsClient.Configuration;

namespace Edison.PaymentsClient.Api;

public class EdisonApi : IDisposable
{
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _principal;
    private readonly HttpClient _payments;
    private readonly Session _session;

    public EdisonApi(Session session)
    {
        _session = session;
        _principal = new HttpClient { BaseAddress = PaymentsClientConfig.PrincipalUrl, Timeout = RequestTimeout };
        _payments = new HttpClient { BaseAddress = PaymentsClientConfig.PaymentsUrl, Timeout = RequestTimeout };
    }

    public async Task LoginAsync(string username, string password)
    {
        LoginResponse response = await SendAsync<LoginResponse>(_principal, HttpMethod.Post, "auth/login",
            new { username, password }, authenticated: false);
        _session.Start(username, response.Token);
    }

    public Task<List<CatalogItem>> GetCatalogAsync() =>
        SendAsync<List<CatalogItem>>(_principal, HttpMethod.Get, "catalog");

    public Task<List<MyReservation>> GetMyReservationsAsync() =>
        SendAsync<List<MyReservation>>(_principal, HttpMethod.Get, "reservations/me");

    public Task<PaymentAttempt> RequestPaymentAsync(Guid reservationId, string requestKey) =>
        SendAsync<PaymentAttempt>(_payments, HttpMethod.Post, "payments", new { reservationId, requestKey });

    public Task<PaymentAttempt> ProcessPaymentAsync(Guid attemptId, string outcome) =>
        SendAsync<PaymentAttempt>(_payments, HttpMethod.Post, $"payments/{attemptId}/process", new { outcome });

    public Task<List<PaymentAttempt>> GetReservationPaymentsAsync(Guid reservationId) =>
        SendAsync<List<PaymentAttempt>>(_payments, HttpMethod.Get, $"reservations/{reservationId}/payments");

    private async Task<T> SendAsync<T>(HttpClient client, HttpMethod method, string path, object? body = null,
        bool authenticated = true)
    {
        using var request = new HttpRequestMessage(method, path);
        if (authenticated)
        {
            if (_session.Token == null)
                throw new ApiException(ApiFailure.SessionExpired, "Debe iniciar sesión.");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.Token);
        }
        if (body != null)
            request.Content = JsonContent.Create(body, options: JsonOptions);

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            throw new ApiException(ApiFailure.Unreachable, $"No se pudo conectar con {client.BaseAddress}.");
        }
        catch (TaskCanceledException)
        {
            throw new ApiException(ApiFailure.Unreachable, $"{client.BaseAddress} no respondió a tiempo.");
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                if (!authenticated)
                    throw new ApiException(ApiFailure.Rejected, "Usuario o contraseña incorrectos.");
                _session.End();
                throw new ApiException(ApiFailure.SessionExpired,
                    "La sesión venció o no es válida. Inicie sesión de nuevo.");
            }
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ApiFailure.Rejected, await ReadErrorAsync(response));

            T? result = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
            return result ?? throw new ApiException(ApiFailure.Rejected, "El servidor respondió sin datos.");
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        string status = $"{(int)response.StatusCode} {response.ReasonPhrase}";
        try
        {
            ErrorBody? error = await response.Content.ReadFromJsonAsync<ErrorBody>(JsonOptions);
            if (!string.IsNullOrWhiteSpace(error?.Message))
                return $"{error.Message} ({status}, {error.Code})";
        }
        catch (JsonException)
        {
        }
        catch (NotSupportedException)
        {
        }
        return $"El servidor respondió {status}.";
    }

    public void Dispose()
    {
        _principal.Dispose();
        _payments.Dispose();
    }
}
