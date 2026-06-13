using FoodFeedbackBot.Models;

namespace FoodFeedbackBot.Services;

public interface IFeedbackStoreService
{
    Task StoreAsync(FeedbackSession session, CancellationToken cancellationToken);
}
