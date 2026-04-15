using System.Text.RegularExpressions;

namespace K8sDeviceFlowUI.Services;

internal static class KubectlUserFacingMessageFilter
{
    private static readonly Regex AuthPromptRegex = new(
        @"(https?://\S+|\bcode(?:\s+is)?[:\s]+[A-Z0-9]{4,}(?:-[A-Z0-9]{4,})*\b|to sign in|authenticate|open the page|device)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static bool TryGetUserFacingMessage(string? line, out string message)
    {
        message = string.Empty;

        if (string.IsNullOrWhiteSpace(line))
            return false;

        var trimmed = line.Trim();
        if (!AuthPromptRegex.IsMatch(trimmed))
            return false;

        message = trimmed;
        return true;
    }
}