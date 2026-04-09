using System.Linq;
using K8sDeviceFlowUI.Services;
using Xunit;

namespace K8sDeviceFlowUI.Tests;

public class StatusMessageParserTests
{
    private readonly StatusMessageParser _parser = new();

    [Fact]
    public void Parse_ReturnsSinglePlainPart_WhenMessageHasNoCopyTargets()
    {
        var parts = _parser.Parse("Ready. Click 'Login & Load'.");

        Assert.Single(parts);
        Assert.Equal("Ready. Click 'Login & Load'.", parts[0].Text);
        Assert.False(parts[0].IsCopyable);
    }

    [Fact]
    public void Parse_MakesUrlCopyable_AndKeepsTrailingPunctuationOutsideTheCopyablePart()
    {
        var parts = _parser.Parse("Open https://microsoft.com/devicelogin, then continue.");

        Assert.Equal(3, parts.Count);
        Assert.Equal("Open ", parts[0].Text);
        Assert.False(parts[0].IsCopyable);
        Assert.Equal("https://microsoft.com/devicelogin", parts[1].Text);
        Assert.True(parts[1].IsCopyable);
        Assert.Equal("https://microsoft.com/devicelogin", parts[1].CopyValue);
        Assert.Equal(", then continue.", parts[2].Text);
    }

    [Fact]
    public void Parse_MakesDeviceCodeCopyable_WhenPromptContainsCodeLabel()
    {
        var parts = _parser.Parse("To sign in, use code ABCD-EFGH at the browser prompt.");

        var copyable = Assert.Single(parts, part => part.IsCopyable);
        Assert.Equal("ABCD-EFGH", copyable.Text);
        Assert.Equal("ABCD-EFGH", copyable.CopyValue);
    }

    [Fact]
    public void Parse_ExtractsUrlAndCode_InOriginalOrder()
    {
        var parts = _parser.Parse("Open https://microsoft.com/devicelogin and enter code WXYZ-1234 now.");

        Assert.Collection(parts,
            part => Assert.Equal("Open ", part.Text),
            part => Assert.Equal("https://microsoft.com/devicelogin", part.CopyValue),
            part => Assert.Equal(" and enter code ", part.Text),
            part => Assert.Equal("WXYZ-1234", part.CopyValue),
            part => Assert.Equal(" now.", part.Text));
    }

    [Fact]
    public void Parse_ReturnsEmptyPlaceholderPart_WhenMessageIsEmpty()
    {
        var parts = _parser.Parse(string.Empty);

        var part = Assert.Single(parts);
        Assert.Equal(string.Empty, part.Text);
        Assert.False(part.IsCopyable);
    }
}