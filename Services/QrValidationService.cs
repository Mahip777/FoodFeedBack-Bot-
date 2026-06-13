namespace FoodFeedbackBot.Services;

public sealed class QrValidationService : IQrValidationService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public QrValidationService(IConfiguration configuration)
    {
        _configuration = configuration;
        _httpClient = new HttpClient();
    }

    public async Task<bool> HasScannedQrTodayAsync(string userAadObjectId, CancellationToken cancellationToken)
    {
        var endpoint = _configuration["QrValidation:Endpoint"];
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            // For local development, allow feedback when backend is not wired yet.
            return true;
        }

        var requestUri = $"{endpoint.TrimEnd('/')}/has-scanned-today?userAadObjectId={Uri.EscapeDataString(userAadObjectId)}";
        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        var apiKey = _configuration["QrValidation:ApiKey"];

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Add("x-api-key", apiKey);
        }

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return false;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return body.Contains("true", StringComparison.OrdinalIgnoreCase);
    }
}
