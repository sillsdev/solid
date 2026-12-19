using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;

namespace SolidGui.Model
{
    /// <summary>
    /// Builds a whole RTF document in memory, so that a RichTextBox can be filled with one assignment to its Rtf property.
    /// Filling a RichTextBox with one AppendText call per run of text takes time proportional to the square of the
    /// document's length, because each insertion costs time proportional to the text already in the box.
    /// Newlines ("\n", "\r\n" or "\r") start a new paragraph, so the box's plain text has one "\n" for each of them.
    /// </summary>
    public class RtfBuilder
    {
        private class Paragraph
        {
            public int IndentTwips;
            public readonly StringBuilder Text = new StringBuilder();
        }

        private readonly List<string> _fontNames = new List<string>();
        private readonly List<int> _colorsArgb = new List<int>();
        private readonly Dictionary<(Font, int), string> _runFormats = new Dictionary<(Font, int), string>();
        private readonly List<Paragraph> _paragraphs = new List<Paragraph> { new Paragraph() };
        private bool _previousCharWasCarriageReturn;
        private bool _lastParagraphHasText;
        private string _lastRunFormat = "";

        /// <summary>
        /// Sets the left indent of the paragraph that the next text goes into. Paragraphs that later text starts
        /// inherit this indent, as they do when typing into a RichTextBox.
        /// </summary>
        public void SetParagraphIndent(int twips)
        {
            CurrentParagraph.IndentTwips = twips;
        }

        public void Append(string text, Font font, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;

            string format = RunFormat(font, color);
            _lastRunFormat = format;
            bool groupOpen = false;
            foreach (char c in text)
            {
                if (c == '\n' && _previousCharWasCarriageReturn)
                {
                    // the "\r" of this "\r\n" already started the paragraph
                    _previousCharWasCarriageReturn = false;
                    continue;
                }
                _previousCharWasCarriageReturn = c == '\r';
                if (!groupOpen)
                {
                    CurrentParagraph.Text.Append('{').Append(format);
                    groupOpen = true;
                }
                if (c == '\n' || c == '\r')
                {
                    // Inside the run's group, so the paragraph mark (and so the height of an empty line) has the run's font.
                    CurrentParagraph.Text.Append(@"\par}");
                    groupOpen = false;
                    _paragraphs.Add(new Paragraph { IndentTwips = CurrentParagraph.IndentTwips });
                    _lastParagraphHasText = false;
                    continue;
                }
                AppendEscaped(CurrentParagraph.Text, c);
                _lastParagraphHasText = true;
            }
            if (groupOpen) CurrentParagraph.Text.Append('}');
        }

        /// <param name="tabStopTwips">The one tab stop that every paragraph gets.</param>
        public string ToRtf(int tabStopTwips)
        {
            var sb = new StringBuilder();
            sb.Append(@"{\rtf1\ansi\ansicpg1252\deff0\uc1");
            sb.Append(@"{\fonttbl");
            for (int i = 0; i < _fontNames.Count; i++)
            {
                sb.Append(@"{\f").Append(i).Append(@"\fnil\fcharset0 ");
                foreach (char c in _fontNames[i]) AppendEscaped(sb, c);
                sb.Append(";}");
            }
            sb.Append('}');
            sb.Append(@"{\colortbl ;");
            foreach (int argb in _colorsArgb)
            {
                Color c = Color.FromArgb(argb);
                sb.Append(@"\red").Append(c.R).Append(@"\green").Append(c.G).Append(@"\blue").Append(c.B).Append(';');
            }
            sb.Append('}');
            sb.Append("\r\n");

            foreach (Paragraph paragraph in _paragraphs)
            {
                sb.Append(@"\pard\li").Append(paragraph.IndentTwips).Append(@"\tx").Append(tabStopTwips).Append(' ');
                sb.Append(paragraph.Text);
                sb.Append("\r\n");
            }
            // RichEdit drops the last \par of a document it loads, so a text that ends with a newline needs one more.
            if (_paragraphs.Count > 1 && !_lastParagraphHasText) sb.Append('{').Append(_lastRunFormat).Append(@"\par}");
            sb.Append('}');
            return sb.ToString();
        }

        private Paragraph CurrentParagraph
        {
            get { return _paragraphs[_paragraphs.Count - 1]; }
        }

        private string RunFormat(Font font, Color color)
        {
            var key = (font, color.ToArgb());
            if (_runFormats.TryGetValue(key, out string format)) return format;

            var sb = new StringBuilder();
            sb.Append(@"\f").Append(FontIndex(font.Name));
            sb.Append(@"\fs").Append(((int)System.Math.Round(font.SizeInPoints * 2)).ToString(CultureInfo.InvariantCulture));
            sb.Append(@"\cf").Append(ColorIndex(key.Item2));
            if (font.Bold) sb.Append(@"\b");
            if (font.Italic) sb.Append(@"\i");
            if (font.Underline) sb.Append(@"\ul");
            sb.Append(' ');
            format = sb.ToString();
            _runFormats[key] = format;
            return format;
        }

        private int FontIndex(string name)
        {
            int i = _fontNames.IndexOf(name);
            if (i >= 0) return i;
            _fontNames.Add(name);
            return _fontNames.Count - 1;
        }

        private int ColorIndex(int argb)
        {
            int i = _colorsArgb.IndexOf(argb);
            if (i < 0)
            {
                _colorsArgb.Add(argb);
                i = _colorsArgb.Count - 1;
            }
            return i + 1; // index 0 of the color table is the default ("auto") color
        }

        private static void AppendEscaped(StringBuilder sb, char c)
        {
            switch (c)
            {
                case '\\': sb.Append(@"\\"); return;
                case '{': sb.Append(@"\{"); return;
                case '}': sb.Append(@"\}"); return;
                case '\t': sb.Append(@"\tab "); return;
            }
            if (c >= 0x20 && c < 0x80)
            {
                sb.Append(c);
                return;
            }
            // RTF's \u takes a signed 16-bit number; the "?" is the one-character fallback that \uc1 announces.
            sb.Append(@"\u").Append(((short)c).ToString(CultureInfo.InvariantCulture)).Append('?');
        }
    }
}
