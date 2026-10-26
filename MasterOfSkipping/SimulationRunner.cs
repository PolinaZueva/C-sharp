using System;
namespace MasterOfSkipping;

public class SimulationRunner
{
    public void Run(int semesterDays)
    {
        Random random = new Random();
        TeacherFactory teacherFactory = new TeacherFactory(random);
        Teacher[] teachers = teacherFactory.CreateTeachers();

        Student student = new Student();
        ISkipStrategy strategy = new Strategy();

        SemesterSimulator simulator = new SemesterSimulator(student, teachers, strategy);

        for (int day = 1; day <= semesterDays; day++)
        {
            simulator.SimulateDay();

            if (student.IsExpelled)
            {
                Console.WriteLine($"Студент отчислен на дне {day}");
                break;
            }
        }
        double averagePleasure = (double)student.TotalPleasure / semesterDays;

        Console.WriteLine($"Стратегия: {strategy.Name}");
        Console.WriteLine($"Полностью завершено дней: {simulator.CompletedDays}");
        Console.WriteLine($"Общее удовольствие: {student.TotalPleasure}");
        Console.WriteLine($"Среднее удовольствие в день: {averagePleasure:F2}");
        Console.WriteLine($"Студент отчислен: {student.IsExpelled}");
    }
}