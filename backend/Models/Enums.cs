namespace ExamSphere.Models;

public enum UserRole
{
    Administrator = 1,
    Examiner = 2,
    Student = 3
}

public enum QuestionDifficulty
{
    Easy = 1,
    Medium = 2,
    Hard = 3
}

public enum ExamPublicationStatus
{
    Draft = 0,
    Published = 1
}

public enum AttemptStatus
{
    InProgress = 0,
    Submitted = 1,
    AutomaticallySubmitted = 2
}

public enum ResultPublicationStatus
{
    Unpublished = 0,
    Published = 1
}

public enum ExamActivityType
{
    TabSwitch = 1,
    WindowBlur = 2,
    FullscreenExit = 3,
    Copy = 4,
    Paste = 5,
    ContextMenu = 6
}
