using Microsoft.EntityFrameworkCore;
using MasterOfSkipping.Persistence.Entities;

namespace MasterOfSkipping.Persistence;

public class HistoryRepository
{
    private readonly SimulationDbContext _dbContext;

    public HistoryRepository(SimulationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> CreateSemesterAsync(CancellationToken cancellationToken)
    {
        SemesterEntity semester = new SemesterEntity
        {
            Status = SemesterStatus.InProgress,
            StartedAt = DateTime.UtcNow
        };

        _dbContext.Semesters.Add(semester);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return semester.Id;
    }

    public async Task<bool?> GetQuestionResultAsync(
        int semesterId,
        int dayNumber,
        Subject subject,
        CancellationToken cancellationToken)
    {
        if (dayNumber == 0)
        {
            bool semesterExists = await _dbContext.Semesters
                .AnyAsync(
                    semester => semester.Id == semesterId,
                    cancellationToken);

            return semesterExists ? false : null;
        }

        return await _dbContext.LessonResults
            .AsNoTracking()
            .Where(lesson =>
                lesson.SemesterId == semesterId &&
                lesson.DayNumber == dayNumber &&
                lesson.Subject == subject)
            .Select(lesson => (bool?)lesson.WasAsked)
            .SingleOrDefaultAsync(cancellationToken);
    }


    public async Task<bool> SaveDayAsync(
        int semesterId,
        SaveDayRequest request,
        CancellationToken cancellationToken)
    {
        SemesterEntity? semester = await _dbContext.Semesters
            .FindAsync(
                new object[] { semesterId },
                cancellationToken);

        if (semester == null ||
            semester.Status != SemesterStatus.InProgress)
        {
            return false;
        }

        int completedDays = await _dbContext.SimulationDays
            .CountAsync(
                day => day.SemesterId == semesterId,
                cancellationToken);

        if (request.DayNumber != completedDays + 1)
        {
            return false;
        }

        SimulationDayEntity day = new SimulationDayEntity
        {
            SemesterId = semesterId,
            DayNumber = request.DayNumber,
            TotalPleasure = request.TotalPleasure,
            IsExpelled = request.IsExpelled
        };

        _dbContext.SimulationDays.Add(day);

        foreach (LessonResult lesson in request.Lessons)
        {
            _dbContext.LessonResults.Add(new LessonResultEntity
            {
                SemesterId = semesterId,
                DayNumber = request.DayNumber,
                Subject = lesson.Subject,
                Attended = lesson.Attended,
                WasAsked = lesson.WasAsked
            });
        }

        if (request.IsExpelled)
        {
            semester.Status = SemesterStatus.Expelled;
        }
        else if (request.DayNumber >= 100)
        {
            semester.Status = SemesterStatus.Completed;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<SemesterStateDto?> LoadUnfinishedAsync(
        CancellationToken cancellationToken)
    {
        SemesterEntity? semester = await _dbContext.Semesters
            .AsNoTracking()
            .Where(semester =>
                semester.Status == SemesterStatus.InProgress)
            .OrderByDescending(semester => semester.Id)
            .Include(semester => semester.SimulationDays)
            .Include(semester => semester.LessonResults)
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);

        if (semester == null)
        {
            return null;
        }

        SimulationDayEntity[] savedDays = semester.SimulationDays
            .OrderBy(day => day.DayNumber)
            .ToArray();

        LessonResult[][] days = savedDays
            .Select(day => semester.LessonResults
                .Where(lesson => lesson.DayNumber == day.DayNumber)
                .OrderBy(lesson => lesson.Subject)
                .Select(lesson => new LessonResult(
                    lesson.Subject,
                    lesson.Attended,
                    lesson.WasAsked))
                .ToArray())
            .ToArray();

        int totalPleasure = savedDays.LastOrDefault()?.TotalPleasure ?? 0;

        return new SemesterStateDto(
            semester.Id,
            totalPleasure,
            days);
    }

    public async Task<TeacherRuleDto?> GetRuleAsync(
        int semesterId,
        Subject subject,
        CancellationToken cancellationToken)
    {
        return await _dbContext.TeacherRules
            .AsNoTracking()
            .Where(rule =>
                rule.SemesterId == semesterId &&
                rule.Subject == subject)
            .Select(rule => new TeacherRuleDto(
                rule.Subject,
                rule.RuleType,
                rule.SourceSubjectA,
                rule.SourceSubjectB))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<TeacherRuleDto?> SaveRuleAsync(
        int semesterId,
        TeacherRuleDto rule,
        CancellationToken cancellationToken)
    {
        TeacherRuleDto? existingRule = await GetRuleAsync(
            semesterId,
            rule.Subject,
            cancellationToken);

        if (existingRule != null)
        {
            return existingRule;
        }

        bool semesterExists = await _dbContext.Semesters
            .AnyAsync(
                semester => semester.Id == semesterId &&
                    semester.Status == SemesterStatus.InProgress,
                cancellationToken);

        if (!semesterExists)
        {
            return null;
        }

        _dbContext.TeacherRules.Add(new TeacherRuleEntity
        {
            SemesterId = semesterId,
            Subject = rule.Subject,
            RuleType = rule.RuleType,
            SourceSubjectA = rule.SourceSubjectA,
            SourceSubjectB = rule.SourceSubjectB
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return rule;
    }
}