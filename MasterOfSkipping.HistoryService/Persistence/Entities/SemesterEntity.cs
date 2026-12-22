using System;
using System.Collections.Generic;

namespace MasterOfSkipping.Persistence.Entities;

public class SemesterEntity
{
    public int Id { get; set; }

    public SemesterStatus Status { get; set; }

    public DateTime StartedAt { get; set; }

    public List<TeacherRuleEntity> TeacherRules { get; set; } = new();

    public List<SimulationDayEntity> SimulationDays { get; set; } = new();

    public List<LessonResultEntity> LessonResults { get; set; } = new();
}