using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using MasterOfSkipping.Resilience;

namespace MasterOfSkipping;

public class HistoryClient
{
    private readonly IHttpClientFactory _httpClientFactory;

    public HistoryClient(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<int> CreateSemesterAsync(
        CancellationToken cancellationToken)
    {
        using HttpClient client =
            _httpClientFactory.CreateClient("History");

        using HttpResponseMessage response =
            await client.PostAsync(
                "/semesters",
                null,
                cancellationToken);

        response.EnsureSuccessStatusCode();

        CreateSemesterResponse result = await response.Content
            .ReadFromJsonAsync<CreateSemesterResponse>(cancellationToken)
            ?? throw new InvalidOperationException(
                "Семестр не создан.");

        return result.SemesterId;
    }

    public async Task<SemesterStateDto?> LoadUnfinishedAsync(
        CancellationToken cancellationToken)
    {
        using HttpClient client =
            _httpClientFactory.CreateClient("History");

        using HttpResponseMessage response =
            await client.GetAsync(
                "/semesters/unfinished",
                cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<SemesterStateDto>(cancellationToken);
    }

    public async Task SaveDayAsync(
        int semesterId,
        SaveDayRequest request,
        CancellationToken cancellationToken)
    {
        using HttpClient client =
            _httpClientFactory.CreateClient("History");

        await HistoryRetry.ExecuteAsync(
            async token =>
            {
                using HttpResponseMessage response =
                    await client.PostAsJsonAsync(
                        $"/semesters/{semesterId}/days",
                        request,
                        token);

                response.EnsureSuccessStatusCode();
            },
            cancellationToken);
    }
}