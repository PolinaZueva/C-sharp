using System.Collections.Generic;

namespace MasterOfSkipping.Persistence;

public record SemesterSnapshot(
    int Id,
    Teacher[] Teachers,
    int TotalPleasure,
    IReadOnlyList<LessonResult[]> Days);