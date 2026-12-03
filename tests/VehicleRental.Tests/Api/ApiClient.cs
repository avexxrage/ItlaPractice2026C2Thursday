using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace VehicleRental.Tests.Api;

/// <summary>Cliente HTTP con el token de un usuario y utilidades para las pruebas.</summary>
public sealed class ApiClient
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    // JPEG mínimo válido por firma (FF D8 FF) para las subidas.
    public static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01, 0x01, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00, 0xFF, 0xD9];

    public ApiClient(HttpClient http) => Http = http;

    public HttpClient Http { get; }

    public int UserId { get; private set; }

    public string Email { get; private set; } = string.Empty;

    public void Authenticate(JsonNode auth)
    {
        Http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth["accessToken"]!.GetValue<string>());
        UserId = auth["user"]!["id"]!.GetValue<int>();
        Email = auth["user"]!["email"]!.GetValue<string>();
    }

    public async Task<JsonNode> SendAsync(HttpMethod method, string url, object? body = null, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is HttpContent content)
        {
            request.Content = content;
        }
        else if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: Json);
        }

        using var response = await Http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{method} {url}: se esperaba {(int)expected} y llegó {(int)response.StatusCode}. {text}");
        return string.IsNullOrWhiteSpace(text) ? new JsonObject() : JsonNode.Parse(text)!;
    }

    public Task<JsonNode> GetAsync(string url, HttpStatusCode expected = HttpStatusCode.OK) => SendAsync(HttpMethod.Get, url, null, expected);

    public Task<JsonNode> PostAsync(string url, object? body = null, HttpStatusCode expected = HttpStatusCode.OK) => SendAsync(HttpMethod.Post, url, body, expected);

    public static MultipartFormDataContent Photos(string field, int count, params (string Name, string Value)[] fields)
    {
        var form = new MultipartFormDataContent();
        foreach (var (name, value) in fields)
        {
            form.Add(new StringContent(value), name);
        }

        for (var i = 0; i < count; i++)
        {
            var file = new ByteArrayContent(JpegBytes);
            file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            form.Add(file, field, $"foto{i}.jpg");
        }

        return form;
    }
}
