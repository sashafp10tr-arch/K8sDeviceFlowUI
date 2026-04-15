using K8sDeviceFlowUI.Services;
using Xunit;

namespace K8sDeviceFlowUI.Tests;

public class KubectlUserFacingMessageFilterTests
{
    [Theory]
    [InlineData("To sign in, use a web browser to open the page https://login.microsoft.com/device and enter the code BUA7RZEPM to authenticate.")]
    [InlineData("Open the page https://login.microsoft.com/device and enter code ABCD-EFGH")]
    public void TryGetUserFacingMessage_ReturnsAuthPrompt(string input)
    {
        var result = KubectlUserFacingMessageFilter.TryGetUserFacingMessage(input, out var message);

        Assert.True(result);
        Assert.Equal(input, message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("pod list retrieved")]
    [InlineData("NAME READY STATUS RESTARTS AGE")]
    public void TryGetUserFacingMessage_IgnoresNonActionableOutput(string input)
    {
        var result = KubectlUserFacingMessageFilter.TryGetUserFacingMessage(input, out var message);

        Assert.False(result);
        Assert.Equal(string.Empty, message);
    }
}