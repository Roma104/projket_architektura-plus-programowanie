using APen.Goals.Domain.Exceptions;

namespace APen.Goals.Domain.ValueObjects;

public sealed record WordCount
{
    public int Value { get; }

    private WordCount(int value)
    {
        if (value < 0)
            throw new InvalidWordCountException(value);

        Value = value;
    }

    public static WordCount Of(int value) => new(value);
    public static WordCount Zero() => new(0);

    public WordCount Add(WordCount delta) => new(Value + delta.Value);
}
