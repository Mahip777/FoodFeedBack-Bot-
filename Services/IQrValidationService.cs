namespace FoodFeedbackBot.Services;

public interface IQrValidationService
{
    Task<bool> HasScannedQrTodayAsync(string userAadObjectId, CancellationToken cancellationToken);
}
