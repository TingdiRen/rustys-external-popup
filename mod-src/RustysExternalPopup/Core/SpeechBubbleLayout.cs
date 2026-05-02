using System;
using System.Text;

namespace RustysExternalPopup.Core
{
    public sealed class SpeechBubbleLayout
    {
        public SpeechBubbleLayout(string text, int lineCount, int maxLineLength, int maxLineColumns, float width, float height)
        {
            Text = text;
            LineCount = lineCount;
            MaxLineLength = maxLineLength;
            MaxLineColumns = maxLineColumns;
            Width = width;
            Height = height;
        }

        public string Text { get; private set; }
        public int LineCount { get; private set; }
        public int MaxLineLength { get; private set; }
        public int MaxLineColumns { get; private set; }
        public float Width { get; private set; }
        public float Height { get; private set; }

        public static SpeechBubbleLayout Create(string text, int maxCharacters, int maxLineCharacters, int maxLines)
        {
            maxCharacters = Math.Max(4, maxCharacters);
            maxLineCharacters = Math.Max(4, maxLineCharacters);
            maxLines = Math.Max(1, maxLines);

            string normalized = Normalize(text);
            bool truncated = false;
            if (normalized.Length > maxCharacters)
            {
                normalized = normalized.Substring(0, Math.Max(0, maxCharacters - 3)).TrimEnd() + "...";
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
            int maxLineColumns = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                maxLineLength = Math.Max(maxLineLength, lines[i].Length);
                maxLineColumns = Math.Max(maxLineColumns, MeasureColumns(lines[i]));
            }

            if (truncated && !wrapped.EndsWith("...", StringComparison.Ordinal))
            {
                wrapped = AppendEllipsis(wrapped, maxLineCharacters);
                lines = wrapped.Split('\n');
                maxLineLength = 0;
                maxLineColumns = 0;
                for (int i = 0; i < lines.Length; i++)
                {
                    maxLineLength = Math.Max(maxLineLength, lines[i].Length);
                    maxLineColumns = Math.Max(maxLineColumns, MeasureColumns(lines[i]));
                }
            }

            float width = Math.Max(1.55f, 0.46f + Math.Min(maxLineCharacters, Math.Max(maxLineColumns, 8)) * 0.078f);
            float height = 0.42f + Math.Max(1, lines.Length) * 0.21f;

            return new SpeechBubbleLayout(wrapped, lines.Length, maxLineLength, maxLineColumns, width, height);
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
            int lineColumns = 0;
            int lastBreakInResult = -1;
            int columnsSinceBreak = 0;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                int charColumns = MeasureColumns(c);
                bool isSpace = Char.IsWhiteSpace(c);
                if (isSpace)
                {
                    if (lineColumns == 0)
                    {
                        continue;
                    }

                    lastBreakInResult = result.Length;
                    columnsSinceBreak = 0;
                    result.Append(' ');
                    lineColumns++;
                    continue;
                }

                if (lineColumns > 0 && lineColumns + charColumns > width)
                {
                    if (lastBreakInResult >= 0 && columnsSinceBreak > 0 && columnsSinceBreak < width)
                    {
                        result[lastBreakInResult] = '\n';
                        lineColumns = columnsSinceBreak;
                    }
                    else
                    {
                        result.Append('\n');
                        lineColumns = 0;
                    }

                    lastBreakInResult = -1;
                    columnsSinceBreak = 0;
                }

                result.Append(c);
                lineColumns += charColumns;
                columnsSinceBreak += charColumns;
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
                    line = TruncateToColumns(line, maxLineCharacters - 3).TrimEnd() + "...";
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
            return prefix + TruncateToColumns(lastLine, maxLineCharacters - 3).TrimEnd() + "...";
        }

        private static string TruncateToColumns(string value, int maxColumns)
        {
            var result = new StringBuilder();
            int columns = 0;
            for (int i = 0; i < value.Length; i++)
            {
                int charColumns = MeasureColumns(value[i]);
                if (columns + charColumns > maxColumns)
                {
                    break;
                }

                result.Append(value[i]);
                columns += charColumns;
            }

            return result.ToString();
        }

        private static int MeasureColumns(string value)
        {
            int columns = 0;
            for (int i = 0; i < value.Length; i++)
            {
                columns += MeasureColumns(value[i]);
            }

            return columns;
        }

        private static int MeasureColumns(char c)
        {
            if (c >= 0x2E80 && c <= 0x9FFF)
            {
                return 2;
            }

            if (c >= 0xAC00 && c <= 0xD7AF)
            {
                return 2;
            }

            if (c >= 0xFF00 && c <= 0xFFEF)
            {
                return 2;
            }

            return 1;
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
