using FoodFeedbackBot.Models;

namespace FoodFeedbackBot.Services;

public sealed class FeedbackConversationStateService
{
    private readonly Dictionary<string, UserConversationState> _stateByUser = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _sync = new();

    public UserConversationState GetOrCreate(string userId)
    {
        lock (_sync)
        {
            if (!_stateByUser.TryGetValue(userId, out var state))
            {
                state = new UserConversationState();
                _stateByUser[userId] = state;
            }

            return state;
        }
    }

    public void Reset(string userId)
    {
        lock (_sync)
        {
            _stateByUser[userId] = new UserConversationState();
        }
    }
}
