namespace FoodFeedbackBot.Models;

public enum FeedbackCategory
{
    FoodQuality,
    OrderingExperience,
    AppIssues,
    Suggestions
}

public enum FeedbackRating
{
    Brilliant,
    Good,
    NeedsImprovement,
    Poor
}

public enum FeedbackIssueType
{
    Taste,
    Quantity,
    DeliveryDelay,
    Hygiene,
    Other
}

public sealed class FeedbackSession
{
    public string UserAadObjectId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public DateTimeOffset SubmittedAtUtc { get; set; }
    public FeedbackCategory Category { get; set; }
    public FeedbackRating? Rating { get; set; }
    public FeedbackIssueType? IssueType { get; set; }
    public string Comment { get; set; } = string.Empty;
}

public enum FeedbackStep
{
    Start,
    AwaitingCategorySelection,
    AwaitingRatingSelection,
    AwaitingPositiveComment,
    AwaitingIssueSelection,
    AwaitingIssueComment,
    AwaitingSuggestionComment,
    Completed
}

public sealed class UserConversationState
{
    public FeedbackStep CurrentStep { get; set; } = FeedbackStep.Start;
    public FeedbackSession Draft { get; set; } = new();
}
