using BlowinCleanCode.Extension.SyntaxExtension;
using FluentAssertions;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace BlowinCleanCode.Test;

public class SyntaxNodeExtTest
{
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void CountOfLinesDoesNotDependOnLineEnding(string lineEnding)
    {
        var source = string.Join(lineEnding, "{", "    var a = 1;", "", "    var b = 2;", "    return a + b;", "}");
        var block = SyntaxFactory.ParseStatement(source);

        block.CountOfLines().Should().Be(5);
    }
}
