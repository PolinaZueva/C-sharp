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
        AddPleasure();
    }

    public void SkipSafely()
    {
        AddPleasure();
    }

    private void AddPleasure()
    {
        if (IsExpelled)
        {
            return;
        }
        TotalPleasure += 1;
    }

    internal void Restore(int totalPleasure, bool isExpelled)
    {
        TotalPleasure = totalPleasure;
        IsExpelled = isExpelled;
    }

}

