using System.Text.Json;
using FoodFeedbackBot.Models;
using FoodFeedbackBot.Services;
using Microsoft.Bot.Builder;
using Microsoft.Bot.Schema;

namespace FoodFeedbackBot.Bots;

public sealed class TeamsFoodFeedbackBot : ActivityHandler
{
    private readonly IQrValidationService _qrValidationService;
    private readonly IFeedbackStoreService _feedbackStoreService;
    private readonly FeedbackConversationStateService _stateService;

    public TeamsFoodFeedbackBot(
        IQrValidationService qrValidationService,
        IFeedbackStoreService feedbackStoreService,
        FeedbackConversationStateService stateService)
    {
        _qrValidationService = qrValidationService;
        _feedbackStoreService = feedbackStoreService;
        _stateService = stateService;
    }

    protected override async Task OnMessageActivityAsync(ITurnContext<IMessageActivity> turnContext, CancellationToken cancellationToken)
    {
        var userId = turnContext.Activity.From?.AadObjectId ?? turnContext.Activity.From?.Id ?? "unknown";
        var userName = turnContext.Activity.From?.Name ?? "Unknown User";
        var state = _stateService.GetOrCreate(userId);
        state.Draft.UserAadObjectId = userId;
        state.Draft.UserName = userName;

        var data = turnContext.Activity.Value as IDictionary<string, object>;
        var action = data?["action"]?.ToString();
        var text = (turnContext.Activity.Text ?? string.Empty).Trim();

        if (string.Equals(text, "reset", StringComparison.OrdinalIgnoreCase))
        {
            _stateService.Reset(userId);
            await StartFlowAsync(turnContext, userId, cancellationToken);
            return;
        }

        if (state.CurrentStep is FeedbackStep.Start or FeedbackStep.Completed)
        {
            await StartFlowAsync(turnContext, userId, cancellationToken);
            return;
        }

        switch (state.CurrentStep)
        {
            case FeedbackStep.AwaitingCategorySelection:
                await HandleCategoryAsync(turnContext, state, action, cancellationToken);
                break;
            case FeedbackStep.AwaitingRatingSelection:
                await HandleRatingAsync(turnContext, state, action, cancellationToken);
                break;
            case FeedbackStep.AwaitingPositiveComment:
                await HandleFreeTextAndSubmitAsync(turnContext, state, text, cancellationToken);
                break;
            case FeedbackStep.AwaitingIssueSelection:
                await HandleIssueAsync(turnContext, state, action, cancellationToken);
                break;
            case FeedbackStep.AwaitingIssueComment:
                await HandleFreeTextAndSubmitAsync(turnContext, state, text, cancellationToken);
                break;
            case FeedbackStep.AwaitingSuggestionComment:
                await HandleSuggestionAndSubmitAsync(turnContext, state, text, cancellationToken);
                break;
            default:
                await turnContext.SendActivityAsync("Please type `reset` to restart feedback flow.", cancellationToken: cancellationToken);
                break;
        }
    }

    private async Task StartFlowAsync(ITurnContext<IMessageActivity> turnContext, string userId, CancellationToken cancellationToken)
    {
        var hasScanned = await _qrValidationService.HasScannedQrTodayAsync(userId, cancellationToken);
        if (!hasScanned)
        {
            await turnContext.SendActivityAsync(
                "⚠️ Please scan your meal QR at the canteen before submitting feedback.",
                cancellationToken: cancellationToken);
            return;
        }

        var state = _stateService.GetOrCreate(userId);
        state.CurrentStep = FeedbackStep.AwaitingCategorySelection;
        state.Draft = new FeedbackSession
        {
            UserAadObjectId = userId,
            UserName = turnContext.Activity.From?.Name ?? "Unknown User"
        };

        await turnContext.SendActivityAsync(CreateAdaptiveCardReply(
            "What would you like to share feedback on?",
            ("food_quality", "🍛 Food Quality"),
            ("ordering_experience", "📦 Ordering Experience"),
            ("app_issues", "📱 App Issues"),
            ("suggestions", "💡 Suggestions")), cancellationToken);
    }

    private async Task HandleCategoryAsync(
        ITurnContext<IMessageActivity> turnContext,
        UserConversationState state,
        string? action,
        CancellationToken cancellationToken)
    {
        var normalized = action ?? string.Empty;
        if (normalized == "suggestions")
        {
            state.Draft.Category = FeedbackCategory.Suggestions;
            state.CurrentStep = FeedbackStep.AwaitingSuggestionComment;
            await turnContext.SendActivityAsync("💡 Have an idea or suggestion for us?", cancellationToken: cancellationToken);
            return;
        }

        if (normalized == "food_quality" || normalized == "ordering_experience" || normalized == "app_issues")
        {
            state.Draft.Category = normalized switch
            {
                "food_quality" => FeedbackCategory.FoodQuality,
                "ordering_experience" => FeedbackCategory.OrderingExperience,
                _ => FeedbackCategory.AppIssues
            };

            state.CurrentStep = FeedbackStep.AwaitingRatingSelection;
            await turnContext.SendActivityAsync(CreateAdaptiveCardReply(
                "How would you rate it?",
                ("brilliant", "⭐ Brilliant"),
                ("good", "🙂 Good"),
                ("needs_improvement", "😐 Needs Improvement"),
                ("poor", "😞 Poor")), cancellationToken);
            return;
        }

        await turnContext.SendActivityAsync("Please choose one category card option.", cancellationToken: cancellationToken);
    }

    private async Task HandleRatingAsync(
        ITurnContext<IMessageActivity> turnContext,
        UserConversationState state,
        string? action,
        CancellationToken cancellationToken)
    {
        state.Draft.Rating = action switch
        {
            "brilliant" => FeedbackRating.Brilliant,
            "good" => FeedbackRating.Good,
            "needs_improvement" => FeedbackRating.NeedsImprovement,
            "poor" => FeedbackRating.Poor,
            _ => null
        };

        if (state.Draft.Rating is null)
        {
            await turnContext.SendActivityAsync("Please choose one rating card option.", cancellationToken: cancellationToken);
            return;
        }

        if (state.Draft.Rating is FeedbackRating.Brilliant or FeedbackRating.Good)
        {
            state.CurrentStep = FeedbackStep.AwaitingPositiveComment;
            await turnContext.SendActivityAsync("🙌 Glad you liked it!\nWhat did you enjoy the most?", cancellationToken: cancellationToken);
            return;
        }

        state.CurrentStep = FeedbackStep.AwaitingIssueSelection;
        await turnContext.SendActivityAsync(CreateAdaptiveCardReply(
            "What was the issue?",
            ("taste", "Taste"),
            ("quantity", "Quantity"),
            ("delivery_delay", "Delivery Delay"),
            ("hygiene", "Hygiene"),
            ("other", "Other")), cancellationToken);
    }

    private async Task HandleIssueAsync(
        ITurnContext<IMessageActivity> turnContext,
        UserConversationState state,
        string? action,
        CancellationToken cancellationToken)
    {
        state.Draft.IssueType = action switch
        {
            "taste" => FeedbackIssueType.Taste,
            "quantity" => FeedbackIssueType.Quantity,
            "delivery_delay" => FeedbackIssueType.DeliveryDelay,
            "hygiene" => FeedbackIssueType.Hygiene,
            "other" => FeedbackIssueType.Other,
            _ => null
        };

        if (state.Draft.IssueType is null)
        {
            await turnContext.SendActivityAsync("Please choose one issue card option.", cancellationToken: cancellationToken);
            return;
        }

        state.CurrentStep = FeedbackStep.AwaitingIssueComment;
        await turnContext.SendActivityAsync("📝 Tell us more", cancellationToken: cancellationToken);
    }

    private async Task HandleFreeTextAndSubmitAsync(
        ITurnContext<IMessageActivity> turnContext,
        UserConversationState state,
        string text,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            await turnContext.SendActivityAsync("Please type your feedback comment.", cancellationToken: cancellationToken);
            return;
        }

        state.Draft.Comment = text;
        state.Draft.SubmittedAtUtc = DateTimeOffset.UtcNow;
        await _feedbackStoreService.StoreAsync(state.Draft, cancellationToken);

        await turnContext.SendActivityAsync("✅ Thanks for your feedback!\nWe’ve recorded your response for today’s meal.", cancellationToken: cancellationToken);
        state.CurrentStep = FeedbackStep.Completed;
    }

    private async Task HandleSuggestionAndSubmitAsync(
        ITurnContext<IMessageActivity> turnContext,
        UserConversationState state,
        string text,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            await turnContext.SendActivityAsync("Please type your suggestion.", cancellationToken: cancellationToken);
            return;
        }

        state.Draft.Comment = text;
        state.Draft.SubmittedAtUtc = DateTimeOffset.UtcNow;
        await _feedbackStoreService.StoreAsync(state.Draft, cancellationToken);

        await turnContext.SendActivityAsync("🙌 Thanks! We’ll review your suggestion.", cancellationToken: cancellationToken);
        state.CurrentStep = FeedbackStep.Completed;
    }

    private static Activity CreateAdaptiveCardReply(string prompt, params (string action, string title)[] actions)
    {
        var cardJson = new
        {
            type = "AdaptiveCard",
            version = "1.4",
            body = new object[]
            {
                new { type = "TextBlock", text = prompt, wrap = true, weight = "Bolder", size = "Medium" }
            },
            actions = actions.Select(a => new
            {
                type = "Action.Submit",
                title = a.title,
                data = new { action = a.action }
            }).ToArray()
        };

        var attachment = new Attachment
        {
            ContentType = "application/vnd.microsoft.card.adaptive",
            Content = JsonSerializer.Deserialize<object>(JsonSerializer.Serialize(cardJson))
        };

        return MessageFactory.Attachment(attachment) as Activity ?? new Activity(ActivityTypes.Message);
    }
}
