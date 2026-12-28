using System.Globalization;
using System.Text;

namespace CommunityKit;

internal static class TextSafety
{
    /// <summary>
    /// Makes player-supplied text safe for hints, broadcasts and badges. Rich-text and HSM markup characters
    /// become full-width look-alikes so a name stays readable, control characters are dropped, and the result
    /// is cut to <paramref name="maxLength"/> text elements, so a surrogate pair or combining mark is never split.
    /// .NET Framework treats each part of a joined emoji (such as 👩‍💻) as its own element, so those can still
    /// be cut between parts.
    /// </summary>
    public static string Plain(string? text, int maxLength = 200)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        StringBuilder builder = new(text!.Length);
        foreach (char c in text)
        {
            if (char.IsControl(c))
            {
                if (c == '\n' || c == '\t')
                {
                    builder.Append(' ');
                }

                continue;
            }

            builder.Append(c switch
            {
                '<' => '＜',
                '>' => '＞',
                '{' => '｛',
                '}' => '｝',
                '\\' => '＼',
                '\u2028' or '\u2029' => ' ',
                _ => c,
            });
        }

        string plain = builder.ToString().Trim();
        StringInfo elements = new(plain);
        return elements.LengthInTextElements > maxLength ? elements.SubstringByTextElements(0, maxLength) : plain;
    }
}
