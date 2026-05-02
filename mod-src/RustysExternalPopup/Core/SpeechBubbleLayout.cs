using System;
using System.Text;

namespace RustysExternalPopup.Core
{
    public sealed class SpeechBubbleLayout
    {
        public SpeechBubbleLayout(string text, int lineCount, int maxLineLength, float width, float height)
        {
            Text = text;
            LineCount = lineCount;
            MaxLineLength = maxLineLength;
            Width = width;
            Height = height;
        }

        public string Text { get; private set; }
        public int LineCount { get; private set; }
        public int MaxLineLength { get; private set; }
        public float Width { get; private set; }
        public float Height { get; private set; }

        public static SpeechBubbleLayout Create(string text, int maxCharacters, int maxLineCharacters, int maxLines)
        {
            maxCharacters = Math.Max(4, maxCharacters);
            maxLineCharacters = Math.Max(4, maxLineCharacters);
            maxLines = Math.Max(1, maxLines);

            string normalized = Normalize(text);
            bool truncated = false;
            int displayLimit = Math.Min(maxCharacters, maxLineCharacters * maxLines);
            if (normalized.Length > displayLimit)
            {
                normalized = normalized.Substring(0, Math.Max(0, displayLimit - 3)).TrimEnd() + "...";
                truncated = true;
            }

            string wrapped = Wrap(normalized, maxLineCharacters);
            string[] lines = wrapped.Split('\n');
            if (lines.Length > maxLines)
            {
                wrapped = KeepFirstLinesWithEllipsis(lines, maxLines, maxLineCharacters);
                lines = wrapped.Split('\n');
                truncated = true;
            }

            int maxLineLength = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                maxLineLength = Math.Max(maxLineLength, lines[i].Length);
            }

            float width = Math.Max(1.4f, 0.58f + Math.Min(maxLineCharacters, Math.Max(maxLineLength, 6)) * 0.105f);
            float height = 0.55f + Math.Max(1, lines.Length) * 0.26f;

            if (truncated && !wrapped.EndsWith("...", StringComparison.Ordinal))
            {
                wrapped = AppendEllipsis(wrapped, maxLineCharacters);
            }

            return new SpeechBubbleLayout(wrapped, lines.Length, maxLineLength, width, height);
        }

        private static string Normalize(string text)
        {
            if (String.IsNullOrEmpty(text))
            {
                return String.Empty;
            }

            return text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ').Trim();
        }

        private static string Wrap(string text, int width)
        {
            if (String.IsNullOrEmpty(text))
            {
                return String.Empty;
            }

            var result = new StringBuilder();
            int lineLength = 0;
            int lastBreakInResult = -1;
            int charsSinceBreak = 0;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                bool isSpace = Char.IsWhiteSpace(c);
                if (isSpace)
                {
                    if (lineLength == 0)
                    {
                        continue;
                    }

                    lastBreakInResult = result.Length;
                    charsSinceBreak = 0;
                    result.Append(' ');
                    lineLength++;
                    continue;
                }

                if (lineLength >= width)
                {
                    if (lastBreakInResult >= 0 && charsSinceBreak > 0 && charsSinceBreak < width)
                    {
                        result[lastBreakInResult] = '\n';
                        lineLength = charsSinceBreak;
                    }
                    else
                    {
                        result.Append('\n');
                        lineLength = 0;
                    }

                    lastBreakInResult = -1;
                    charsSinceBreak = 0;
                }

                result.Append(c);
                lineLength++;
                charsSinceBreak++;
            }

            return TrimLineEnds(result.ToString());
        }

        private static string KeepFirstLinesWithEllipsis(string[] lines, int maxLines, int maxLineCharacters)
        {
            var result = new StringBuilder();
            for (int i = 0; i < maxLines; i++)
            {
                if (i > 0)
                {
                    result.Append('\n');
                }

                string line = lines[i].Trim();
                if (i == maxLines - 1)
                {
                    line = line.Length > maxLineCharacters - 3
                        ? line.Substring(0, maxLineCharacters - 3)
                        : line;
                    line = line.TrimEnd() + "...";
                }

                result.Append(line);
            }

            return result.ToString();
        }

        private static string AppendEllipsis(string wrapped, int maxLineCharacters)
        {
            int lastLineStart = wrapped.LastIndexOf('\n') + 1;
            string prefix = wrapped.Substring(0, lastLineStart);
            string lastLine = wrapped.Substring(lastLineStart);
            if (lastLine.Length > maxLineCharacters - 3)
            {
                lastLine = lastLine.Substring(0, maxLineCharacters - 3);
            }

            return prefix + lastLine.TrimEnd() + "...";
        }

        private static string TrimLineEnds(string value)
        {
            string[] lines = value.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i] = lines[i].Trim();
            }

            return String.Join("\n", lines);
        }
    }
}
