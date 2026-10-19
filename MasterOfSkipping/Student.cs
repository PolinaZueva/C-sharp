namespace MasterOfSkipping;

public class Student
{
    public int TotalPleasure { get; private set; }

    public bool IsExpelled { get; private set; }

    public void Expell()
    {
        IsExpelled = true;
        TotalPleasure = 0;
    }

    public void EatPie()
    {
        if (IsExpelled)
        {
            return;
        }
        TotalPleasure += 1;
    }

    public void SkipSafely()
    {
        if (IsExpelled)
        {
            return;
        }
        TotalPleasure += 1;
    }

}

