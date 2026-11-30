namespace MasterOfSkipping.Tests;

public class StudentTests
{
    [Fact]
    public void NewStudentState()
    {
        Student student = new Student();

        Assert.Equal(0, student.TotalPleasure);
        Assert.False(student.IsExpelled);
    }

    [Fact]
    public void EatPieAddsPleasure()
    {
        Student student = new Student();

        student.EatPie();

        Assert.Equal(1, student.TotalPleasure);
    }

    [Fact]
    public void SkipSafelyAddsPleasure()
    {
        Student student = new Student();

        student.SkipSafely();

        Assert.Equal(1, student.TotalPleasure);
    }

    [Fact]
    public void PleasureIsAdded()
    {
        Student student = new Student();

        student.EatPie();
        student.SkipSafely();
        student.SkipSafely();

        Assert.Equal(3, student.TotalPleasure);
    }

    [Fact]
    public void ExpellResetsPleasure()
    {
        Student student = new Student();
        student.EatPie();
        student.SkipSafely();

        student.Expell();

        Assert.True(student.IsExpelled);
        Assert.Equal(0, student.TotalPleasure);
    }

    [Fact]
    public void NoPleasureAfterExpulsion()
    {
        Student student = new Student();
        student.Expell();

        student.EatPie();
        student.SkipSafely();

        Assert.Equal(0, student.TotalPleasure);
    }
}
