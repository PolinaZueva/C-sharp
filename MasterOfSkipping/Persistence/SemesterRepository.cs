using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using MasterOfSkipping.Persistence.Entities;

namespace MasterOfSkipping.Persistence;

public class SemesterRepository
{
    private readonly IDbContextFactory<SimulationDbContext> _dbContextFactory;
    private readonly Random _random;

    public SemesterRepository(IDbContextFactory<SimulationDbContext> dbContextFactory, Random random)
    {
        _dbContextFactory = dbContextFactory;
        _random = random;
    }

    public async Task<int> CreateAsync(Teacher[] teachers, CancellationToken cancellationToken)  
    {
        await using SimulationDbContext dbContext =
            await _dbContextFactory.CreateDbContextAsync(cancellationToken);  //новый контекст для выполнения операции с БД

        SemesterEntity semester = new SemesterEntity
        {
            Status = SemesterStatus.InProgress,
            StartedAt = DateTime.UtcNow
        };

        foreach (Teacher teacher in teachers)
        {
            semester.TeacherRules.Add(CreateRuleEntity(teacher));
        }

        dbContext.Semesters.Add(semester);

        await dbContext.SaveChangesAsync(cancellationToken);

        return semester.Id;
    }

    public async Task SaveDayAsync(int semesterId, int dayNumber, Student student,  
        IReadOnlyList<LessonResult> lessons,
        CancellationToken cancellationToken)  //сохраненяет результаты проведённого дня
    {
        await using SimulationDbContext dbContext =
            await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        SemesterEntity semester = await dbContext.Semesters
            .SingleAsync(
                semester => semester.Id == semesterId,
                cancellationToken);

        SimulationDayEntity day = new SimulationDayEntity
        {
            SemesterId = semesterId,
            DayNumber = dayNumber,
            TotalPleasure = student.TotalPleasure,
            IsExpelled = student.IsExpelled
        };

        dbContext.SimulationDays.Add(day);

        foreach (LessonResult lesson in lessons)
        {
            LessonResultEntity lessonEntity = new LessonResultEntity
            {
                SemesterId = semesterId,
                DayNumber = dayNumber,
                Subject = lesson.Subject,
                Attended = lesson.Attended,
                WasAsked = lesson.WasAsked
            };

            dbContext.LessonResults.Add(lessonEntity);
        }

        if (student.IsExpelled)
        {
            semester.Status = SemesterStatus.Expelled;
        }
        else if (dayNumber >= SemesterSimulator.SemesterDays)
        {
            semester.Status = SemesterStatus.Completed;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static TeacherRuleEntity CreateRuleEntity(Teacher teacher)  //правило в сущность бд
    {
        TeacherRuleEntity ruleEntity = new TeacherRuleEntity
        {
            Subject = teacher.Subject
        };

        switch (teacher.QuestionRule)
        {
            case RandomQuestionRule:
                ruleEntity.RuleType = RuleType.Random;
                break;

            case PreviousSubjectQuestionRule rule:
                ruleEntity.RuleType = RuleType.PreviousSubject;
                ruleEntity.SourceSubjectA = rule.SourceSubject;
                break;

            case XorQuestionRule rule:
                ruleEntity.RuleType = RuleType.Xor;
                ruleEntity.SourceSubjectA = rule.SubjectA;
                ruleEntity.SourceSubjectB = rule.SubjectB;
                break;

            default:
                throw new InvalidOperationException(
                    "Неизвестный тип правила.");
        }

        return ruleEntity;
    }

    public async Task<SemesterSnapshot?> LoadUnfinishedAsync(CancellationToken cancellationToken)
    {
        await using SimulationDbContext dbContext =
            await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        SemesterEntity? semester = await dbContext.Semesters
            .AsNoTracking()
            .Where(semester => semester.Status == SemesterStatus.InProgress)
            .OrderByDescending(semester => semester.Id)
            .Include(semester => semester.TeacherRules)
            .Include(semester => semester.SimulationDays)
            .Include(semester => semester.LessonResults)
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);

        if (semester == null)
        {
            return null;
        }

        Teacher[] teachers = semester.TeacherRules
            .OrderBy(rule => rule.Subject)
            .Select(RestoreTeacher)
            .ToArray();

        if (teachers.Length != Subjects.Count)
        {
            throw new InvalidOperationException(
                "Неполный набор преподавателей.");
        }

        SimulationDayEntity[] savedDays = semester.SimulationDays
            .OrderBy(day => day.DayNumber)
            .ToArray();

        List<LessonResult[]> days = new List<LessonResult[]>();

        foreach (SimulationDayEntity day in savedDays)
        {
            LessonResult[] lessons = semester.LessonResults
                .Where(lesson => lesson.DayNumber == day.DayNumber)
                .OrderBy(lesson => lesson.Subject)
                .Select(lesson => new LessonResult(
                    lesson.Subject,
                    lesson.Attended,
                    lesson.WasAsked))
                .ToArray();

            if (day.DayNumber != days.Count + 1 ||
                day.IsExpelled ||
                lessons.Length != Subjects.Count)
            {
                throw new InvalidOperationException(
                    "Некорректная история семестра.");
            }

            days.Add(lessons);
        }

        int totalPleasure = savedDays.LastOrDefault()?.TotalPleasure ?? 0;

        return new SemesterSnapshot(
            semester.Id,
            teachers,
            totalPleasure,
            days);
    }

    private Teacher RestoreTeacher(TeacherRuleEntity rule)  //из сущности бд в препода
    {
        IQuestionRule questionRule = rule.RuleType switch
        {
            RuleType.Random =>
                new RandomQuestionRule(_random),

            RuleType.PreviousSubject
                when rule.SourceSubjectA.HasValue =>
                new PreviousSubjectQuestionRule(
                    rule.SourceSubjectA.Value),

            RuleType.Xor
                when rule.SourceSubjectA.HasValue &&
                    rule.SourceSubjectB.HasValue =>
                new XorQuestionRule(
                    rule.SourceSubjectA.Value,
                    rule.SourceSubjectB.Value),

            _ => throw new InvalidOperationException(
                "Некорректное правило преподавателя.")
        };

        return new Teacher(rule.Subject, questionRule);
    }
}