using System.Net;
using System.Net.Http.Json;

namespace MasterOfSkipping.TeacherService;

public class HistoryClient
{
    private readonly HttpClient _httpClient;

    public HistoryClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<TeacherRuleDto?> GetRuleAsync(
        int semesterId,
        Subject subject,
        CancellationToken cancellationToken)
    {
        using HttpResponseMessage response =
            await _httpClient.GetAsync(
                $"/semesters/{semesterId}/rules/{subject}",
                cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<TeacherRuleDto>(cancellationToken);
    }

    public async Task<TeacherRuleDto> SaveRuleAsync(
        int semesterId,
        TeacherRuleDto rule,
        CancellationToken cancellationToken)
    {
        using HttpResponseMessage response =
            await _httpClient.PutAsJsonAsync(
                $"/semesters/{semesterId}/rules/{rule.Subject}",
                rule,
                cancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<TeacherRuleDto>(cancellationToken)
            ?? throw new InvalidOperationException(
                "Правило не получено.");
    }

    public async Task<bool> GetQuestionResultAsync(
        int semesterId,
        int dayNumber,
        Subject subject,
        CancellationToken cancellationToken)
    {
        QuestionResultDto result =
            await _httpClient.GetFromJsonAsync<QuestionResultDto>(
                $"/semesters/{semesterId}/days/{dayNumber}/subjects/{subject}",
                cancellationToken)
            ?? throw new InvalidOperationException(
                "Результат опроса не получен.");

        return result.WasAsked;
    }
}