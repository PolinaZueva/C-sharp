using Microsoft.EntityFrameworkCore;
using MasterOfSkipping.Persistence.Entities;

namespace MasterOfSkipping.Persistence;

public class SimulationDbContext : DbContext
{
    public SimulationDbContext(
        DbContextOptions<SimulationDbContext> options)
        : base(options)
    {
    }

    public DbSet<SemesterEntity> Semesters => Set<SemesterEntity>();

    public DbSet<TeacherRuleEntity> TeacherRules => Set<TeacherRuleEntity>();

    public DbSet<SimulationDayEntity> SimulationDays => Set<SimulationDayEntity>();

    public DbSet<LessonResultEntity> LessonResults => Set<LessonResultEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)  
    {
        base.OnModelCreating(modelBuilder);  //для настройки модели данных

        //одно правило на предмет в рамках семестра
        modelBuilder.Entity<TeacherRuleEntity>()
            .HasIndex(rule => new
            {
                rule.SemesterId,
                rule.Subject
            })
            .IsUnique();

        //одна запись прогресса на день семестра
        modelBuilder.Entity<SimulationDayEntity>()
            .HasIndex(day => new
            {
                day.SemesterId,
                day.DayNumber
            })
            .IsUnique();

        //один результат по предмету за день семестра
        modelBuilder.Entity<LessonResultEntity>()
            .HasIndex(lesson => new
            {
                lesson.SemesterId,
                lesson.DayNumber,
                lesson.Subject
            })
            .IsUnique();
    }
}