namespace MasterOfSkipping;

public class DayResults(bool[] asked)
{
    private readonly bool[] _asked = (bool[])asked.Clone();

    public bool WasAsked(Subject subject)
    {
        return _asked[(int)subject];
    }
}
