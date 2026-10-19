using System;

namespace MasterOfSkipping;

public class TeacherFactory(Random random)
{
    private readonly Random _random = random;

    public Teacher[] CreateTeachers()
    {
        Subject[] subjects = Enum.GetValues<Subject>();
        Teacher[] teachers = new Teacher[subjects.Length];

        for (int i = 0; i < subjects.Length; i++)
        {
            IQuestionRule rule = CreateRule(subjects);

            teachers[i] = new Teacher(subjects[i], rule);
        }

        return teachers;
    }

    private IQuestionRule CreateRule(Subject[] subjects)
    {
        int ruleType = _random.Next(3);

        switch (ruleType)
        {
            case 0:
                return new RandomQuestionRule(_random);

            case 1:
            {
                Subject subjectA = subjects[_random.Next(subjects.Length)];

                return new PreviousSubjectQuestionRule(subjectA);
            }

            case 2:
            {
                int indexA = _random.Next(subjects.Length);
                int indexB = _random.Next(subjects.Length);

                while (indexB == indexA)
                {
                    indexB = _random.Next(subjects.Length);
                }

                return new XorQuestionRule(subjects[indexA], subjects[indexB]);
            }

            default:
                throw new InvalidOperationException(
                    "Неизвестный тип правила.");
        }
    }
}