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

    public async Task SaveLessonAsync(
        LessonResultMessage message,
        CancellationToken cancellationToken)
    {
        LessonResult lesson = message.Lesson;

        bool exists = await _dbContext.LessonResults
            .AnyAsync(
                result =>
                    result.SemesterId == message.SemesterId &&
                    result.DayNumber == message.DayNumber &&
                    result.Subject == lesson.Subject,
                cancellationToken);

        if (exists)
        {
            return;
        }

        LessonResultEntity entity = new LessonResultEntity
        {
            SemesterId = message.SemesterId,
            DayNumber = message.DayNumber,
            Subject = lesson.Subject,
            Attended = lesson.Attended,
            WasAsked = lesson.WasAsked
        };

        _dbContext.LessonResults.Add(entity);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> IsDayCompletedAsync(
        int semesterId,
        int dayNumber,
        CancellationToken cancellationToken)
    {
        LessonResult[] lessons = await _dbContext.LessonResults
            .AsNoTracking()
            .Where(result =>
                result.SemesterId == semesterId &&
                result.DayNumber == dayNumber)
            .Select(result => new LessonResult(
                result.Subject,
                result.Attended,
                result.WasAsked))
            .ToArrayAsync(cancellationToken);

        foreach (Subject subject in Subjects.All)
        {
            LessonResult? lesson = lessons
                .FirstOrDefault(result => result.Subject == subject);

            if (lesson == null)
            {
                return false;
            }

            if (!lesson.Attended && lesson.WasAsked)
            {
                return true;
            }
        }

        return true;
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

        if (semester == null)
        {
            return false;
        }

        SimulationDayEntity? existingDay =
            await _dbContext.SimulationDays
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    day =>
                        day.SemesterId == semesterId &&
                        day.DayNumber == request.DayNumber,
                    cancellationToken);

        if (existingDay != null)
        {
            return existingDay.TotalPleasure == request.TotalPleasure &&
                existingDay.IsExpelled == request.IsExpelled;
        }

        if (semester.Status != SemesterStatus.InProgress)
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

        bool isDayCompleted = await IsDayCompletedAsync(
            semesterId,
            request.DayNumber,
            cancellationToken);

        if (!isDayCompleted)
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