
namespace MasterOfSkipping.Tests;

public class DayResultsTests
{
    [Fact]
    public void SavesDayResults()
    {
        bool[] asked = { true, false, true, false, true, false };

        DayResults results = new DayResults(asked);

        Assert.True(results.WasAsked(Subject.Calculus));
        Assert.False(results.WasAsked(Subject.LinearAlgebra));
        Assert.True(results.WasAsked(Subject.DiscreteMath));
        Assert.False(results.WasAsked(Subject.Programming));
        Assert.True(results.WasAsked(Subject.Physics));
        Assert.False(results.WasAsked(Subject.English));
    }

    [Fact]
    public void CopiesDayResults()
    {
        bool[] asked = new bool[Subjects.Count];
        DayResults results = new DayResults(asked);

        asked[(int)Subject.Calculus] = true;

        Assert.False(results.WasAsked(Subject.Calculus));
    }
}
