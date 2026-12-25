namespace MasterOfSkipping;

public record LessonResultMessage(  //сообщение с результатом одного занятия
    int SemesterId,
    int DayNumber,
    LessonResult Lesson
);

public record DayCompletedMessage(  //сообщение что History получил и сохранил все необходимые результаты занятий за определённый день
    int SemesterId,
    int DayNumber
);