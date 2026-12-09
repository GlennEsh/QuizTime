using System.Text.Json;
using Microsoft.JSInterop;

namespace QuizTime.Services;

/// <summary>Small wrapper over the browser's localStorage for remembering user settings.</summary>
public class LocalSettings(IJSRuntime js)
{
    private const string Prefix = "quiztime.";

    public async Task<T?> GetAsync<T>(string key)
    {
        var json = await js.InvokeAsync<string?>("localStorage.getItem", Prefix + key);
        if (string.IsNullOrEmpty(json)) return default;
        try { return JsonSerializer.Deserialize<T>(json); }
        catch (JsonException) { return default; }
    }

    public async Task SetAsync<T>(string key, T value)
        => await js.InvokeVoidAsync("localStorage.setItem", Prefix + key, JsonSerializer.Serialize(value));
}
