using System;
using System.Collections.Generic;

namespace MasterOfSkipping;

public class TeacherFactory(Random random)
{
    private readonly Random _random = random;

    public Teacher[] CreateTeachers()
    {
        Teacher[] teachers = new Teacher[Subjects.Count];

        for (int i = 0; i < Subjects.Count; i++)
        {
            IQuestionRule rule = CreateRule(Subjects.All);

            teachers[i] = new Teacher(Subjects.All[i], rule);
        }

        return teachers;
    }

    private IQuestionRule CreateRule(IReadOnlyList<Subject> subjects)
    {
        int ruleType = _random.Next(3);

        switch (ruleType)
        {
            case 0:
                return new RandomQuestionRule(_random);

            case 1:
            {
                Subject subjectA = subjects[_random.Next(subjects.Count)];

                return new PreviousSubjectQuestionRule(subjectA);
            }

            case 2:
            {
                int indexA = _random.Next(subjects.Count);
                int indexB = _random.Next(subjects.Count);

                while (indexB == indexA)
                {
                    indexB = _random.Next(subjects.Count);
                }

                return new XorQuestionRule(subjects[indexA], subjects[indexB]);
            }

            default:
                throw new InvalidOperationException(
                    "Неизвестный тип правила.");
        }
    }
}