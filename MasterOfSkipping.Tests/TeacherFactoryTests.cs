namespace MasterOfSkipping.Tests;

public class TeacherFactoryTests
{
    [Fact]
    public void CreatesSixTeachers()
    {
        SequenceRandom random = new SequenceRandom(0, 0, 0, 0, 0, 0);
        TeacherFactory factory = new TeacherFactory(random);

        Teacher[] teachers = factory.CreateTeachers();

        Assert.Equal(6, teachers.Length);

        for (int i = 0; i < teachers.Length; i++)
        {
            Assert.Equal(Subjects.All[i], teachers[i].Subject);
        }
    }

    [Fact]
    public void CreatesRandomRule()
    {
        SequenceRandom random = new SequenceRandom(
            0, 0, 0, 0, 0, 0,
            0, 1);

        TeacherFactory factory = new TeacherFactory(random);
        Teacher[] teachers = factory.CreateTeachers();

        DayResults yesterday = new DayResults(new bool[Subjects.Count]);

        Assert.False(teachers[0].AskQuestion(yesterday));
        Assert.True(teachers[0].AskQuestion(yesterday));
    }

    [Fact]
    public void CreatesPreviousSubjectRule()
    {
        SequenceRandom random = new SequenceRandom(
            1, 3,
            0, 0, 0, 0, 0);

        TeacherFactory factory = new TeacherFactory(random);
        Teacher[] teachers = factory.CreateTeachers();

        bool[] asked = new bool[Subjects.Count];
        asked[(int)Subject.Programming] = true;

        DayResults firstDay = new DayResults(asked);

        asked[(int)Subject.Programming] = false;

        DayResults secondDay = new DayResults(asked);

        Assert.True(teachers[0].AskQuestion(firstDay));
        Assert.False(teachers[0].AskQuestion(secondDay));
    }

    //провекра, что фабрика не назначит правилу XOR два одинаковых предмета
    [Fact]
    public void CreatesXorRuleWithDifferentSubjects()
    {
        SequenceRandom random = new SequenceRandom(
            2, 0, 0, 4,
            0, 0, 0, 0, 0);

        TeacherFactory factory = new TeacherFactory(random);
        Teacher[] teachers = factory.CreateTeachers();

        bool[] asked = new bool[Subjects.Count];

        asked[(int)Subject.Calculus] = true;
        DayResults firstDay = new DayResults(asked);

        asked[(int)Subject.Calculus] = false;
        asked[(int)Subject.Physics] = true;
        DayResults secondDay = new DayResults(asked);

        asked[(int)Subject.Calculus] = true;
        DayResults thirdDay = new DayResults(asked);

        Assert.True(teachers[0].AskQuestion(firstDay));
        Assert.True(teachers[0].AskQuestion(secondDay));
        Assert.False(teachers[0].AskQuestion(thirdDay));
    }
}