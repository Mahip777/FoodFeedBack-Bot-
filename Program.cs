using DotNetEnv;
using FoodFeedbackBot.Bots;
using FoodFeedbackBot.Services;
using Microsoft.Bot.Builder;
using Microsoft.Bot.Builder.Integration.AspNet.Core;
using Microsoft.Bot.Connector.Authentication;

Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddSingleton<BotFrameworkAuthentication, ConfigurationBotFrameworkAuthentication>();
builder.Services.AddSingleton<CloudAdapter, AdapterWithErrorHandler>();
builder.Services.AddSingleton<IQrValidationService, QrValidationService>();
builder.Services.AddSingleton<IFeedbackStoreService, PowerAutomateFeedbackStoreService>();
builder.Services.AddSingleton<FeedbackConversationStateService>();
builder.Services.AddTransient<IBot, TeamsFoodFeedbackBot>();

var app = builder.Build();
app.MapControllers();
app.MapGet("/", () => "Food Feedback Bot is running.");
app.Run();
