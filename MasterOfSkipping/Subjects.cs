using System;
using System.Collections.Generic;

namespace MasterOfSkipping;

public static class Subjects
{
    public static IReadOnlyList<Subject> All { get; } =
        Array.AsReadOnly(Enum.GetValues<Subject>());

    public static int Count => All.Count;
}