using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace MasterOfSkipping;

public class TeacherClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public TeacherClient(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public async Task<bool> AskAsync(
        int semesterId,
        int dayNumber,
        Subject subject,
        bool attended,
        CancellationToken cancellationToken)
    {
        string address = _configuration[$"Teachers:{subject}"]
            ?? throw new InvalidOperationException(
                $"Не указан адрес преподавателя {subject}.");

        using HttpClient client =
            _httpClientFactory.CreateClient("Teacher");

        AskRequest request = new AskRequest(
            semesterId,
            dayNumber,
            attended);

        using HttpResponseMessage response =
            await client.PostAsJsonAsync(
                $"{address.TrimEnd('/')}/ask",
                request,
                cancellationToken);

        response.EnsureSuccessStatusCode();

        AskResponse result = await response.Content
            .ReadFromJsonAsync<AskResponse>(cancellationToken)
            ?? throw new InvalidOperationException(
                "Ответ преподавателя не получен.");

        if (result.Subject != subject.ToString())
        {
            throw new InvalidOperationException(
                "Получен ответ не от того преподавателя.");
        }

        return result.WasAsked;
    }
}