using GameStatsManager.UI;
using Xunit;

namespace GameStatsManager.Tests;

/// <summary>Feeds fake keyboard input to InputReader and checks what it prints.</summary>
public class InputReaderTests : IDisposable
{
    private readonly TextReader _oldIn = Console.In;
    private readonly TextWriter _oldOut = Console.Out;
    private readonly StringWriter _out = new();

    public InputReaderTests() => Console.SetOut(_out);

    public void Dispose()
    {
        Console.SetIn(_oldIn);
        Console.SetOut(_oldOut);
    }

    private static void Type(params string[] lines) =>
        Console.SetIn(new StringReader(string.Join("\n", lines) + "\n"));

    [Fact]
    public void ReadInt_RejectsTextAndOutOfRange_ThenAcceptsValidNumber()
    {
        Type("abc", "0", "11", "7");

        int value = InputReader.ReadInt("Id", 1, 10);

        Assert.Equal(7, value);
        string shown = _out.ToString();
        Assert.Contains("'abc' is not a whole number", shown);
        Assert.Contains("0 is out of range", shown);
        Assert.Contains("from 1 to 10", shown);
    }

    [Fact]
    public void ReadInt_WithOnlyAMinimum_SaysOrMore()
    {
        Type("-3", "5");

        Assert.Equal(5, InputReader.ReadInt("Id", 1));
        Assert.Contains("1 or more", _out.ToString());
    }

    [Fact]
    public void ReadString_EmptyInput_IsRejectedWithAHint()
    {
        Type("", "   ", "hello");

        Assert.Equal("hello", InputReader.ReadString("Name"));
        Assert.Contains("cannot be empty", _out.ToString());
    }

    [Fact]
    public void ReadString_TooLong_IsRejected()
    {
        Type(new string('x', 120), "ok");

        Assert.Equal("ok", InputReader.ReadString("Name"));
        Assert.Contains("too long (120 characters)", _out.ToString());
    }

    [Fact]
    public void ReadString_TypingCancel_ThrowsInputCancelled()
    {
        Type("CANCEL");

        Assert.Throws<InputCancelledException>(() => InputReader.ReadString("Name"));
    }

    [Fact]
    public void ReadOptional_AllowsEmptyInput()
    {
        Type("");

        Assert.Equal("", InputReader.ReadOptional("New name"));
    }

    [Fact]
    public void ReadDouble_CommaDecimal_ShowsAHintAndTriesAgain()
    {
        Type("2,5", "2.5");

        Assert.Equal(2.5, InputReader.ReadDouble("Hours", 0, 24));
        Assert.Contains("dot", _out.ToString());
    }

    [Fact]
    public void ReadDouble_RejectsNaNTextAndOutOfRange()
    {
        Type("NaN", "abc", "30", "12");

        Assert.Equal(12, InputReader.ReadDouble("Hours", 0, 24));
        string shown = _out.ToString();
        Assert.Contains("'NaN' is not a valid number", shown);
        Assert.Contains("'abc' is not a valid number", shown);
        Assert.Contains("30 is out of range", shown);
    }

    [Fact]
    public void ReadYesNo_RepeatsUntilAnswerIsYOrN()
    {
        Type("maybe", "Y");

        Assert.True(InputReader.ReadYesNo("Sure?"));
        Assert.Contains("type y (yes) or n (no)", _out.ToString());
    }

    [Fact]
    public void ReadYesNo_NoAnswersFalse()
    {
        Type("no");

        Assert.True(!InputReader.ReadYesNo("Sure?"));
    }

    [Fact]
    public void ReadIntOrDefault_EnterGivesDefault_AndBadValuesAreRejected()
    {
        Type("99", "x", "");

        Assert.Equal(5, InputReader.ReadIntOrDefault("How many", 1, 50, 5));
        Assert.Contains("Or press Enter for 5", _out.ToString());
    }

    [Fact]
    public void ReadString_WhenInputEnds_ThrowsEndOfStream()
    {
        Console.SetIn(new StringReader(""));

        Assert.Throws<EndOfStreamException>(() => InputReader.ReadString("Name"));
    }

    // ---------- play time in minutes ----------

    [Fact]
    public void ReadHours_AcceptsMinutes_AndReturnsHours()
    {
        Type("45 min");

        Assert.Equal(0.75, InputReader.ReadHours("Time", 24));
    }

    [Fact]
    public void ReadHours_AcceptsHoursAndMinutesTogether()
    {
        Type("1h 30m");

        Assert.Equal(1.5, InputReader.ReadHours("Time", 24));
    }

    [Fact]
    public void ReadHours_StillAcceptsPlainHours()
    {
        Type("2.5");

        Assert.Equal(2.5, InputReader.ReadHours("Time", 24));
    }

    [Fact]
    public void ReadHours_RejectsGarbage_AndExplainsWithExamples()
    {
        Type("24 mins extra", "abc", "30 min");

        Assert.Equal(0.5, InputReader.ReadHours("Time", 24));
        string shown = _out.ToString();
        Assert.Contains("'24 mins extra' is not a valid time", shown);
        Assert.Contains("45 min", shown);
    }

    [Fact]
    public void ReadHours_AboveTheLimit_IsRejected()
    {
        Type("34", "25h", "23h 59m");

        double hours = InputReader.ReadHours("Time", 24);

        Assert.True(hours > 23.9 && hours < 24);
        string shown = _out.ToString();
        Assert.Contains("34h is more than the limit of 24h", shown);
    }

    [Fact]
    public void ReadHours_CommaDecimal_ShowsHint()
    {
        Type("2,5", "2.5");

        Assert.Equal(2.5, InputReader.ReadHours("Time", 24));
        Assert.Contains("dot", _out.ToString());
    }

    // ---------- "Enter keeps the current value" (used by option 10) ----------

    [Fact]
    public void ReadHoursOrKeep_Enter_ReturnsNull()
    {
        Type("");

        Assert.Null(InputReader.ReadHoursOrKeep("Time", 100000));
    }

    [Fact]
    public void ReadHoursOrKeep_ValidTime_ReturnsHours()
    {
        Type("1h 30m");

        Assert.Equal(1.5, InputReader.ReadHoursOrKeep("Time", 100000));
    }

    [Fact]
    public void ReadHoursOrKeep_RejectsBadInput_ThenAcceptsAValueOrEnter()
    {
        Type("abc", "2,5", "200000", "45 min");

        Assert.Equal(0.75, InputReader.ReadHoursOrKeep("Time", 100000));
        string shown = _out.ToString();
        Assert.Contains("'abc' is not a valid time", shown);
        Assert.Contains("dot", shown);
        Assert.Contains("more than the limit", shown);
    }

    [Fact]
    public void ReadIntOrDefault_EnterKeepsTheCurrentScore()
    {
        Type("");

        Assert.Equal(5000, InputReader.ReadIntOrDefault("Score", 0, int.MaxValue, 5000));
    }
}
