using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using PosCloud.Application.Common.Interfaces;

namespace PosCloud.Infrastructure.Telegram;

/// <summary>Telegram Bot API'ning kerakli qismi (HTTP JSON). Token logga yozilmaydi.</summary>
public class TelegramBotApi : ITelegramBotApi
{
    public const string HttpClientName = "telegram-bot";

    private readonly IHttpClientFactory _factory;
    private readonly ILogger<TelegramBotApi> _logger;

    public TelegramBotApi(IHttpClientFactory factory, ILogger<TelegramBotApi> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<TelegramBotInfo?> GetMeAsync(string botToken, CancellationToken ct = default)
    {
        var result = await CallAsync(botToken, "getMe", new JsonObject(), ct);
        if (result is not JsonObject me) return null;
        return new TelegramBotInfo(
            me["id"]?.GetValue<long>() ?? 0,
            me["username"]?.GetValue<string>() ?? string.Empty,
            me["first_name"]?.GetValue<string>() ?? string.Empty);
    }

    public async Task<bool> SendMessageAsync(string botToken, string chatId, string html, TelegramButton? button = null,
        CancellationToken ct = default)
    {
        var body = new JsonObject
        {
            ["chat_id"] = long.TryParse(chatId, out var numeric) ? JsonValue.Create(numeric) : JsonValue.Create(chatId),
            ["text"] = html,
            ["parse_mode"] = "HTML",
            ["link_preview_options"] = new JsonObject { ["is_disabled"] = true }
        };
        if (button is not null)
        {
            var btn = new JsonObject { ["text"] = button.Text };
            if (button.IsWebApp) btn["web_app"] = new JsonObject { ["url"] = button.Url };
            else btn["url"] = button.Url;
            body["reply_markup"] = new JsonObject
            {
                ["inline_keyboard"] = new JsonArray(new JsonArray(btn))
            };
        }
        return await CallAsync(botToken, "sendMessage", body, ct) is not null;
    }

    public async Task<IReadOnlyList<TelegramChatInfo>> GetRecentChatsAsync(string botToken, CancellationToken ct = default)
    {
        var result = await CallAsync(botToken, "getUpdates", new JsonObject { ["limit"] = 100, ["timeout"] = 0 }, ct);
        var chats = new Dictionary<long, TelegramChatInfo>();
        if (result is not JsonArray updates) return [];

        foreach (var update in updates)
        {
            if (ParseUpdate(update) is { Chat: { } chat }) chats[chat.Id] = chat;
        }
        return chats.Values.ToList();
    }

    public async Task<IReadOnlyList<TelegramUpdate>?> GetUpdatesAsync(string botToken, long offset, CancellationToken ct = default)
    {
        var body = new JsonObject
        {
            ["offset"] = offset,
            ["limit"] = 100,
            ["timeout"] = 0,
            ["allowed_updates"] = new JsonArray("message", "channel_post", "my_chat_member")
        };
        if (await CallAsync(botToken, "getUpdates", body, ct) is not JsonArray updates) return null;
        return updates.Select(ParseUpdate).OfType<TelegramUpdate>().ToList();
    }

    private static TelegramUpdate? ParseUpdate(JsonNode? update)
    {
        if (update is null) return null;
        var updateId = update["update_id"]?.GetValue<long>() ?? 0;
        var message = update["message"] ?? update["channel_post"];
        var chat = (message ?? update["my_chat_member"])?["chat"];
        var text = message?["text"]?.GetValue<string>();
        if (chat is null) return new TelegramUpdate(updateId, null, text);

        var id = chat["id"]?.GetValue<long>() ?? 0;
        if (id == 0) return new TelegramUpdate(updateId, null, text);
        var type = chat["type"]?.GetValue<string>() ?? "private";
        var title = chat["title"]?.GetValue<string>()
                    ?? string.Join(' ', new[] { chat["first_name"]?.GetValue<string>(), chat["last_name"]?.GetValue<string>() }
                        .Where(s => !string.IsNullOrWhiteSpace(s)));
        if (chat["username"]?.GetValue<string>() is { Length: > 0 } un) title = $"{title} (@{un})".Trim();
        return new TelegramUpdate(updateId, new TelegramChatInfo(id, title, type), text);
    }

    public async Task<bool> SetMenuButtonAsync(string botToken, string text, string webAppUrl, CancellationToken ct = default)
    {
        var body = new JsonObject
        {
            ["menu_button"] = new JsonObject
            {
                ["type"] = "web_app",
                ["text"] = text,
                ["web_app"] = new JsonObject { ["url"] = webAppUrl }
            }
        };
        return await CallAsync(botToken, "setChatMenuButton", body, ct) is not null;
    }

    private async Task<JsonNode?> CallAsync(string botToken, string method, JsonObject body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(botToken)) return null;
        try
        {
            var client = _factory.CreateClient(HttpClientName);
            using var response = await client.PostAsJsonAsync($"https://api.telegram.org/bot{botToken.Trim()}/{method}", body, ct);
            var json = await response.Content.ReadFromJsonAsync<JsonObject>(cancellationToken: ct);
            if (json?["ok"]?.GetValue<bool>() == true) return json["result"] ?? new JsonObject();

            _logger.LogWarning("Telegram {Method} xato: {Code} {Description}", method,
                json?["error_code"]?.ToString(), json?["description"]?.ToString());
            return null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Telegram {Method} so'rovi bajarilmadi", method);
            return null;
        }
    }
}
