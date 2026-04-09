using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using K8sDeviceFlowUI.Models;

namespace K8sDeviceFlowUI.Services;

public sealed class StatusMessageParser : IStatusMessageParser
{
    private static readonly Regex UrlRegex = new(@"https?://[^\s)]+", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex DeviceCodeRegex = new(@"\bcode(?:\s+is)?[:\s]+(?<code>[A-Z0-9]{4,}(?:-[A-Z0-9]{4,})*)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public IReadOnlyList<StatusMessagePart> Parse(string message)
    {
        if (string.IsNullOrEmpty(message))
            return new[] { new StatusMessagePart(string.Empty) };

        var parts = new List<StatusMessagePart>();
        var matches = UrlRegex.Matches(message)
            .Cast<Match>()
            .Select(match =>
            {
                var trimmedValue = TrimTrailingPunctuation(match.Value.AsSpan());
                return (Start: match.Index, Length: trimmedValue.Length, CopyValue: trimmedValue.ToString());
            })
            .Concat(DeviceCodeRegex.Matches(message)
                .Cast<Match>()
                .Select(match =>
                {
                    var group = match.Groups["code"];
                    return (Start: group.Index, Length: group.Length, CopyValue: group.Value);
                }))
            .OrderBy(match => match.Start)
            .ThenBy(match => match.Length)
            .ToList();

        var position = 0;
        foreach (var match in matches)
        {
            if (match.Length <= 0 || match.Start < position)
                continue;

            if (match.Start > position)
                parts.Add(new StatusMessagePart(message.Substring(position, match.Start - position)));

            parts.Add(new StatusMessagePart(message.Substring(match.Start, match.Length), match.CopyValue));
            position = match.Start + match.Length;
        }

        if (position < message.Length)
            parts.Add(new StatusMessagePart(message.Substring(position)));

        return parts;
    }

    private static ReadOnlySpan<char> TrimTrailingPunctuation(ReadOnlySpan<char> value)
    {
        while (!value.IsEmpty)
        {
            var lastChar = value[^1];
            if (lastChar is '.' or ',' or ';' or ')' or ']' or '}')
            {
                value = value[..^1];
                continue;
            }

            break;
        }

        return value;
    }
}