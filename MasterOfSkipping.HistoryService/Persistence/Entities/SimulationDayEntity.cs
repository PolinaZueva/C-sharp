namespace MasterOfSkipping.Persistence.Entities;

public class SimulationDayEntity  //храним прогресс студента по дням
{
    public int Id { get; set; }

    public int SemesterId { get; set; }

    public int DayNumber { get; set; }

    public int TotalPleasure { get; set; }

    public bool IsExpelled { get; set; }

    public SemesterEntity Semester { get; set; } = null!;
}