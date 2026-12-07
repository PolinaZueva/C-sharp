namespace MasterOfSkipping.Persistence.Entities;

public class LessonResultEntity  //резальтат отдельных пар
{
    public int Id { get; set; }

    public int SemesterId { get; set; }

    public int DayNumber { get; set; }

    public Subject Subject { get; set; }

    public bool Attended { get; set; }

    public bool WasAsked { get; set; }

    public SemesterEntity Semester { get; set; } = null!;
}