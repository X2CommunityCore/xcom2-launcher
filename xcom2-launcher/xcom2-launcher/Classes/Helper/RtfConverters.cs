using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace XCOM2Launcher.Helper
{
    internal static class RtfConverters
    {
        #region REGEX
        private static readonly Regex BbCodeTagsRegex = new Regex(@"(?<!\\\\)\[(/?)([^\[\]]+)(?<!\\\\)\]");
        private static readonly Regex BbCodeImageTagRegex = new Regex(@"\[img\](.*?)\[/img\]");
        private static readonly Regex LineBreaksRegex = new Regex(@"(?:\r\n|\r|\n)");
        private static readonly Regex EmptyBlocksRegex = new Regex(@"(?:\\par\b\s*(\\pard\b)?\s*){3,}");
        private static readonly Regex HtmlTagRegex = new Regex(@"<(/?)([a-zA-Z][a-zA-Z0-9-]*)\b.*?>", RegexOptions.Singleline);
        private static readonly Regex HtmlHrefRegex = new Regex(@"\bhref\s*=\s*[""']([^""']*)[""']", RegexOptions.IgnoreCase);
        #endregion

        #region BBCode

        // Crude but quick BbCode detector.
        internal static bool HasBbCode(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return false;
            }

            // Quick filter for BbCode tags.
            if (s.IndexOf("[/", StringComparison.Ordinal) == -1)
            {
                return false;
            }

            return true;
        }

        internal static string IgnoreBbCodeImageTags(string s)
        {
            s = BbCodeImageTagRegex.Replace(s, "");
            return s;
        }

        private static string ReplaceBbCodeTag(Match match)
        {
            bool isCloseTag = match.Groups[1].Value == "/";
            string tag = match.Groups[2].Value;
            string tagLower = tag.ToLower();
            string output;

            if (tagLower.StartsWith("url"))
            {
                if (Tools.IsRunningUnderWine)
                {
                    if (isCloseTag)
                    {
                        return ")}";
                    }
                    else if (tag.Length > 3 && tag[3] == '=')
                    {
                        return tag.Substring(4) + @" {\i (";
                    }
                    else
                        return "{(" + tag;
                }
                else
                    if (isCloseTag)
                    {
                        return @"}}}";
                    }
                    else if (tag.Length > 3 && tag[3] == '=')
                    {
                        return @"{\field{\*\fldinst{HYPERLINK """ + tag.Substring(4) + @"""}}{\fldrslt{\ul ";
                    }
                    else
                    {
                        return @"{{{" + tag;
                    }
            }
            if (tagLower.StartsWith("quote=") && !isCloseTag)
            {
                if (tag.Length > 5)
                    return $@"\pard\par\li400 Originally posted by {{\b {tag.Substring(6)}}}:";
                else
                    return @"\pard\par\li400 ";
            }
            if (isCloseTag)
            {
                switch (tagLower)
                {
                    case "code": case "quote":
                    case "list": case "olist": case "ulist":
                        output = @"\par\pard ";
                        break;
                    case "h1": case "h2": case "h3":
                    case "b": case "i": case "u":
                    case "strike": case "spoiler":
                        output = "}";
                        break;
                    case "hr":
                        output = "";
                        break;
                    default:
                        output = $"[/{tag}]";
                        break;
                }
            }
            else 
                switch (tagLower)
                {
                    case "h1":
                        output = @"{\fs21\b ";
                        break;
                    case "h2":
                        output = @"{\fs20\b ";
                        break;
                    case "h3":
                        output = @"{\fs19\b ";
                        break;
                    case "b":
                        output = @"{\b ";
                        break;
                    case "i":
                        output = @"{\i ";
                        break;
                    case "u":
                        output = @"{\ul ";
                        break;
                    case "*":
                        output = @"\bullet ";
                        break;
                    case "hr":
                        output = @"\pard\qc " +
                                    "-----------------------------------------" +
                                    "-----------------------------------------" +
                                    @"\par\pard ";
                        break;
                    case "strike": case "spoiler":
                        output = @"{\strike ";
                        break;
                    case "code": case "quote":
                        output = @"\pard\par\li400 ";
                        break;
                    case "list": case "olist": case "ulist":
                        output = @"\pard\li250\fi-200 ";
                        break;
                    default:
                        output = $"[{tag}]";
                        break;
                }

            return output;
        }

        internal static string ReplaceBbCodeTags(string s)
        {
            s = BbCodeTagsRegex.Replace(s, ReplaceBbCodeTag);
            return s;
        }
        #endregion

        #region HTML
        // Crude but quick HTML detector.
        internal static bool HasHtml(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return false;
            }

            // Quick filter for HTML tags.
            if (s.IndexOf("</", StringComparison.Ordinal) == -1)
            {
                return false;
            }

            return true;
        }
        private static string ReplaceHtmlTag(Match match)
        {
            bool isCloseTag = match.Groups[1].Value == "/";
            string tag = match.Groups[2].Value;
            string tagLower = tag.ToLower();

            if (tagLower == "a")
            {
                var hrefMatch = HtmlHrefRegex.Match(match.Value);

                if (!Tools.IsRunningUnderWine)
                {
                    if (isCloseTag) return "}}}";

                    if (hrefMatch.Success)
                    {
                        string url = hrefMatch.Groups[1].Value;
                        return $@"{{\field{{\*\fldinst{{HYPERLINK ""{url}""}}}}{{\fldrslt{{";
                    }

                    return "{{{<" + tag + ">";
                }
                else
                {
                    if (isCloseTag) return ")}";

                    if (hrefMatch.Success)
                    {
                        string url = hrefMatch.Groups[1].Value;
                        return url + @" {\i (";
                    }

                    return "{(" + tag;
                }
            }

            string output;
            if (isCloseTag)
            {
                switch (tagLower)
                {
                    case "h1":  case "h2":  case "h3":
                    case "b":   case "i":   case "u":
                    case "s":   case "strike":
                        output = @"}";
                        break;
                    case "p":   case "li":  case "div":
                        output = "";
                        break;
                    case "ul":  case "ol":
                        output = @"\par\pard ";
                        break;
                    default:
                        output = $"</{tag}>";
                        break;
                }
            }
            else 
                switch (tagLower)
                {
                    case "h1":
                        output = @"{\fs21\b ";
                        break;
                    case "h2":
                        output = @"{\fs20\b ";
                        break;
                    case "h3":
                        output = @"{\fs19\b ";
                        break;
                    case "b":
                        output = @"{\b ";
                        break;
                    case "i":
                        output = @"{\i ";
                        break;
                    case "u":
                        output = @"{\ul ";
                        break;
                    case "s": case "strike":
                        output = @"{\strike ";
                        break;
                    case "ul": case "ol":
                        output = @"\pard\li200\fi-200 ";
                        break;
                    case "li":
                        output = @"\bullet ";
                        break;
                    case "br":
                        output = @"\par ";
                        break;
                    case "p":  case "div":
                        output = "";
                        break;
                    default:
                        output = $"<{tag}>";
                        break;
                }
            return output;
        }

        internal static string ReplaceHtmlTags (string s)
        {
            s = HtmlTagRegex.Replace(s, ReplaceHtmlTag);
            return s;
        }
        #endregion

        #region RTF

        // RTF control chars (\, { and }) need to be escaped.
        internal static string GetEscapedString(string s)
        {
            var sb = new StringBuilder();

            foreach (var c in s)
            {
                if (c == '\\' || c == '{' || c == '}')
                {
                    sb.Append(@"\" + c);
                }
                else sb.Append(c);
            }

            return sb.ToString();
        }

        internal static string ReplaceLinebreaks(string s)
        {
            s = LineBreaksRegex.Replace(s, @"\par ");
            return s;
        }

        internal static string ReduceEmptyBlocks(string s)
        {
            s = EmptyBlocksRegex.Replace(s, @"\par$1\par ");
            return s;
        }

        // In Windows, fallback fonts are seamlessly used for special characters.
        // So no special processing for them in RTF (only the usual).
        internal static string ConvertUnicodeCharsWindows(string s)
        {
            var sb = new StringBuilder();

            foreach (var c in s)
            {
                if (c <= 0x7f)
                    sb.Append(c);  // Latin characters
                else
                    // In RTF, every char above 7-bit ASCII needs to be escaped.
                    sb.Append(@"\u" + (short)c + "?");
            }

            return sb.ToString();
        }

        // Processes the input string translating all unicode characters to RTF format
        // using different fonts for different languages or character sets.
        // This is necessary because the usual default fonts does not support CJK characters well,
        // and are not correctly displayed in Wine/Proton.
        internal static string ConvertUnicodeCharsWine(string s)
        {
            var sb = new StringBuilder();

            // Change of font in RTF depending on character set.
            // 0 = Latin; 1 = Chinese, Japanese, bullets, dingbats...; 2 = Korean    
            int currentLang = 0;
            void SetFont(int lang)
            {
                if (currentLang != lang)
                {
                    sb.Append($@"\f{lang} ");
                    currentLang = lang;
                }
            }

            // Inserts a small space after every "maxCharCount" number of CJK characters to avoid line breaking issues.
            int charCount = 1, maxCharCount = 6;
            void InsertCjkSpace()
            {
                if (charCount >= maxCharCount)
                {
                    sb.Append(@"{\fs1  }"); // There are two spaces in the string.
                    charCount = 1;
                }
                else charCount++;
            }

            // Char conversion process:
            // NOTE: In modern versions of .NET, multiple char symbols are group like only one by ElementEnumerator
            //       and therefore presented better in the RTF.
            var enumerator = StringInfo.GetTextElementEnumerator(s);
            while (enumerator.MoveNext())
            {
                string element = enumerator.GetTextElement();
                char c = element[0];

                // 1. Standard ASCII & CRLF line breaks
                if (element == "\r\n" || (element.Length == 1 && c <= 127))
                {
                    SetFont(0);
                    sb.Append(element);
                }
                
                // 2. Korean (Hangul)
                else if ((c >= 0xAC00 && c <= 0xD7AF) || // Hangul Syllables [44032-55215]
                         (c >= 0x1100 && c <= 0x11FF) || // Hangul Jamo [4352-4607]
                         (c >= 0x3130 && c <= 0x318F))   // Hangul Compatibility Jamo [12592-12687]
                {
                    SetFont(2);
                    sb.Append(@"\u" + (short)c + "?");
                    InsertCjkSpace();
                }

                // 3. Problematic symbols, dingbats & ALL multi-char/32-bit emojis (🎨, 🌐, flags, ZWJ...)
                else if (element.Length > 1 || char.IsHighSurrogate(c) ||
                        (c >= 9193 && c <= 9210)   ||  // Clocks & media buttons (⏱, ⏰, ⏳, ⏯...)
                        (c >= 9874 && c <= 9983)   ||  // Tools, lightning, sports...
                        (c >= 9984 && c <= 10175)  ||  // Dingbats (✓, ✕, ✦, ❤, arrows...)
                        (c >= 11008 && c <= 11263))    // Extra stars, diamonds & arrows (⭐, ❖, ⬅...)
                {
                    SetFont(1);
                    switch ((int)c)
                    {
                        // Checks and crosses
                        case 10003: case 10004: // ✓, ✔
                            sb.Append("+");
                            break;
                        case 10005: case 10006: case 10007: case 10008: // ✕, ✖, ✗, ✘
                            sb.Append("x");
                            break;

                        // Arrows
                        case 10132: case 10140: case 10145: case 10148: // ➔, ➜, ➡, ➤
                            sb.Append(@"\u8594?"); // →
                            break;
                        case 11013: // ⬅
                            sb.Append(@"\u8592?"); // ←
                            break;
                        case 11014: // ⬆
                            sb.Append(@"\u8593?"); // ↑
                            break;
                        case 11015: // ⬇
                            sb.Append(@"\u8595?"); // ↓   
                            break;

                        // Solid stars (⭐, 🌟, ✭, ✮, ✯, ✰, ✪, ✫, ✬)
                        case 11088: case 10026: case 10027: case 10028: // ⭐, ✪, ✫, ✬
                        case 10029: case 10030: case 10031: case 10032: // ✭, ✮, ✯, ✰
                            sb.Append(@"\u9733?"); // ★
                            break;

                        // White stars and sparkles (✩, ✧, ✦, ✨, ✳, ✴, ✵, ✶, ✷, ✸, ✹)
                        case 10023: case 10022: case 10024: case 10025: // ✧, ✦, ✨, ✩
                        case 10035: case 10036: case 10037: case 10038: // ✳, ✴, ✵, ✶
                        case 10039: case 10040: case 10041: // ✷, ✸, ✹
                            sb.Append(@"\u9734?"); // ☆
                            break;

                        // Diamonds (❖, ⬥, ⬦, ⬧, ⬨, ◈)
                        case 10070: case 11045: case 11046: case 11047: // ❖, ⬥, ⬦, ⬧
                        case 11048: // ⬨
                            sb.Append(@"\u9670?"); // ◆
                            break;

                        // Snow flakes and flowers (❄, ❅, ❆, ❀, ❁, ✿)
                        case 10052: case 10053: case 10054: case 10047: // ❄, ❅, ❆, ✿
                        case 10048: case 10049: // ❀, ❁
                            sb.Append("*");
                            break;

                        // Other
                        case 10084: // ❤
                            sb.Append(@"\u9829?"); // ♥
                            break;
                        case 9940:  // ⛔
                            sb.Append("[X]");
                            break;
                        case 9888:  // ⚠
                            sb.Append(@"\u9888?");
                            break;

                        // All the rest
                        default:
                            sb.Append(@"\u8226?"); // • (\u8226?)
                            break;
                    }
                }

                // 4. Chinese, Japanese and safe symbols.
                else if ((c == 8251) ||                   // Reference mark (※)
                        (c >= 8592 && c <= 10175)  ||     // Standard arrows, math, box drawing, geometric shapes
                        (c >= 12288 && c <= 12543) ||     // Hiragana, Katakana & CJK punctuation
                        (c >= 12784 && c <= 12799) ||     // Katakana Phonetic Extensions
                        (c >= 13312 && c <= 19903) ||     // CJK Extension A
                        (c >= 19968 && c <= 40959) ||     // CJK Unified Ideographs
                        (c >= 63744 && c <= 64255) ||     // CJK Compatibility Ideographs
                        (c >= 65280 && c <= 65519))       // Fullwidth ASCII & Halfwidth Katakana
                {
                    SetFont(1);
                    sb.Append(@"\u" + (short)c + "?");
                    InsertCjkSpace();
                }

                // 5. Everything else (accented Latin like á, é, ñ, ü, etc.).
                else
                {
                    SetFont(0);        
                    sb.Append(@"\u" + (short)c + "?");
                }
            }

            return sb.ToString();
        }

        internal static string ConvertToRtf(string s, bool isBbCode)
        {
            var RtfHeader = @"{\rtf1\ansi\deff0";

            if (string.IsNullOrWhiteSpace(s))
                s = string.Empty;
            else
            {
                s = GetEscapedString(s);
                if (isBbCode)
                {
                    s = IgnoreBbCodeImageTags(s);
                    s = ReplaceBbCodeTags(s);
                }
                else
                    s = ReplaceHtmlTags(s);

                s = ReplaceLinebreaks(s);
                s = ReduceEmptyBlocks(s);

                if (Tools.IsRunningUnderWine)
                {
                    // These are fonts that are available both in Windows and Proton,
                    // and support the necessary character sets:
                    //
                    //  f0 = Microsoft Sans Serif - Selected font for Latin characters
                    //  f1 = Microsoft YaHei - Selected font for Chinese, Japanese, bullets, dingbats...
                    //  f2 = Malgun Gothic - Selected font for Korean

                    RtfHeader = RtfHeader + @"{\fonttbl" +
                        @"{\f0\fnil\fcharset0 Microsoft Sans Serif;}" +
                        @"{\f1\fnil\fcharset134 Microsoft YaHei;}" +
                        @"{\f2\fnil\fcharset129 Malgun Gothic;}}\f0";

                    s = ConvertUnicodeCharsWine(s);
                }
                else
                    s = ConvertUnicodeCharsWindows(s);
            }

            return $"{RtfHeader} {s}}}";
        }
        #endregion

    }
}
