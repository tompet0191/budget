using BudgetApp.Core.Helpers;

namespace BudgetApp.Tests.Helpers;

public class NumberFormatterTests
{
    [Theory]
    [InlineData("",          "")]
    [InlineData("0",         "0")]
    [InlineData("1",         "1")]
    [InlineData("99",        "99")]
    [InlineData("999",       "999")]
    [InlineData("1000",      "1 000")]
    [InlineData("1001",      "1 001")]
    [InlineData("9999",      "9 999")]
    [InlineData("10000",     "10 000")]
    [InlineData("99999",     "99 999")]
    [InlineData("100000",    "100 000")]
    [InlineData("1000000",   "1 000 000")]
    [InlineData("1234567",   "1 234 567")]
    [InlineData("1234567890","1 234 567 890")]
    public void FormatThousands_ProducesSpaceSeparatedOutput(string input, string expected)
    {
        Assert.Equal(expected, NumberFormatter.FormatThousands(input));
    }

    [Fact]
    public void FormatThousands_BoundaryAt3n_PlacesSpaceCorrectly()
    {
        // 6 digits: exactly two groups of 3
        Assert.Equal("123 456", NumberFormatter.FormatThousands("123456"));
    }

    [Fact]
    public void FormatThousands_DoesNotAlterSingleDigit()
    {
        for (char d = '0'; d <= '9'; d++)
            Assert.Equal(d.ToString(), NumberFormatter.FormatThousands(d.ToString()));
    }
}
