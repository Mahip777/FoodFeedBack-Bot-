using System.Text;
using System.Text.Json;
using FoodFeedbackBot.Models;

namespace FoodFeedbackBot.Services;

public sealed class PowerAutomateFeedbackStoreService : IFeedbackStoreService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public PowerAutomateFeedbackStoreService(IConfiguration configuration)
    {
        _configuration = configuration;
        _httpClient = new HttpClient();
    }

    public async Task StoreAsync(FeedbackSession session, CancellationToken cancellationToken)
    {
        var webhookUrl = _configuration["PowerAutomate:WebhookUrl"];
        if (string.IsNullOrWhiteSpace(webhookUrl))
        {
            return;
        }

        var payload = new
        {
            session.UserAadObjectId,
            session.UserName,
            session.SubmittedAtUtc,
            Category = session.Category.ToString(),
            Rating = session.Rating?.ToString(),
            IssueType = session.IssueType?.ToString(),
            session.Comment
        };

        var json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await _httpClient.PostAsync(webhookUrl, content, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
