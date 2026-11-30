
namespace MasterOfSkipping.Tests;

public class SequenceRandom : Random
{
    private readonly Queue<int> _values;

    public SequenceRandom(params int[] values)
    {
        _values = new Queue<int>(values);
    }

    public override int Next(int maxValue)
    {
        int value = _values.Dequeue();

        if (value < 0 || value >= maxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        return value;
    }
}
