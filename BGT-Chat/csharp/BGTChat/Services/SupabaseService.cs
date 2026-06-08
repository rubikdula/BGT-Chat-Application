using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ChatMessage = BGTChat.Models.Message;

namespace BGTChat.Services;

public class SupabaseService
{
    private const string BaseUrl = "https://qdijufdszkfepnbjonqk.supabase.co";
    private const string AnonKey = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6InFkaWp1ZmRzemtmZXBuYmpvbnFrIiwicm9sZSI6ImFub24iLCJpYXQiOjE3ODA5MTE2MjQsImV4cCI6MjA5NjQ4NzYyNH0.l5XU6UZMP66osjySwsmVi9JL9XUy-iulfw6XzcoyELk";

    private static readonly HttpClient _http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.Add("apikey", AnonKey);
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {AnonKey}");
        return client;
    }

    public async Task SendMessageAsync(string roomCode, string username, string messageText)
    {
        var payload = new
        {
            room_code = roomCode,
            username = username,
            message_text = messageText
        };

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _http.PostAsync($"{BaseUrl}/rest/v1/messages", content);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Send failed ({(int)response.StatusCode}): {body}");
        }
    }

    public async Task<List<ChatMessage>> LoadMessagesAsync(string roomCode)
    {
        var url = $"{BaseUrl}/rest/v1/messages?room_code=eq.{Uri.EscapeDataString(roomCode)}&order=created_at.asc";
        var response = await _http.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Load failed ({(int)response.StatusCode}): {body}");
        }

        var messages = await response.Content.ReadFromJsonAsync<List<ChatMessage>>();
        return messages ?? new List<ChatMessage>();
    }

    public async Task<bool> RoomExistsAsync(string roomCode)
    {
        var url = $"{BaseUrl}/rest/v1/rooms?code=eq.{Uri.EscapeDataString(roomCode)}&select=code";
        var response = await _http.GetAsync(url);
        if (!response.IsSuccessStatusCode) return false;

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetArrayLength() > 0;
    }
}
