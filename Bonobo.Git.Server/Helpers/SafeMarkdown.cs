using CommonMark;
using CommonMark.Formatters;
using CommonMark.Syntax;
using System;
using System.IO;
using System.Linq;

namespace Bonobo.Git.Server.Helpers
{
    /// <summary>
    /// Renders Markdown from repositories to HTML. Repository content is written by anyone who can push,
    /// so raw HTML is shown as text and links or images may only use harmless URL schemes.
    /// </summary>
    public static class SafeMarkdown
    {
        private static readonly string[] AllowedSchemes = { "http", "https", "mailto", "ftp" };
        private static readonly char[] PathDelimiters = { '/', '?', '#' };
        private static readonly CommonMarkSettings Settings = CreateSettings();

        public static string ToHtml(string markdown)
        {
            return CommonMarkConverter.Convert(markdown ?? String.Empty, Settings);
        }

        /// <summary>
        /// Returns the URL unchanged when it is relative or uses an allowed scheme, otherwise "#".
        /// </summary>
        public static string SanitizeUrl(string url)
        {
            if (String.IsNullOrEmpty(url))
            {
                return url;
            }

            // Browsers ignore whitespace and control characters inside a scheme, e.g. "java\tscript:".
            var compact = new string(url.Where(c => !Char.IsWhiteSpace(c) && !Char.IsControl(c)).ToArray());
            var colon = compact.IndexOf(':');
            if (colon < 0)
            {
                return url;
            }

            var delimiter = compact.IndexOfAny(PathDelimiters);
            if (delimiter >= 0 && delimiter < colon)
            {
                // Relative URL with a colon later on, e.g. "docs/a:b.md"
                return url;
            }

            var scheme = compact.Substring(0, colon);
            return AllowedSchemes.Contains(scheme, StringComparer.OrdinalIgnoreCase) ? url : "#";
        }

        private static CommonMarkSettings CreateSettings()
        {
            var settings = CommonMarkSettings.Default.Clone();
            settings.OutputFormat = OutputFormat.CustomDelegate;
            settings.OutputDelegate = (document, output, s) => new SafeHtmlFormatter(output, s).WriteDocument(document);
            return settings;
        }

        private sealed class SafeHtmlFormatter : HtmlFormatter
        {
            public SafeHtmlFormatter(TextWriter target, CommonMarkSettings settings)
                : base(target, settings)
            {
            }

            protected override void WriteBlock(Block block, bool isOpening, bool isClosing, out bool ignoreChildNodes)
            {
                if (block.Tag == BlockTag.HtmlBlock)
                {
                    ignoreChildNodes = true;
                    Write("<p>");
                    WriteEncodedHtml(block.StringContent);
                    WriteLine("</p>");
                    return;
                }

                base.WriteBlock(block, isOpening, isClosing, out ignoreChildNodes);
            }

            protected override void WriteInline(Inline inline, bool isOpening, bool isClosing, out bool ignoreChildNodes)
            {
                if (inline.Tag == InlineTag.RawHtml)
                {
                    ignoreChildNodes = true;
                    WriteEncodedHtml(inline.LiteralContent);
                    return;
                }

                if (isOpening && (inline.Tag == InlineTag.Link || inline.Tag == InlineTag.Image))
                {
                    inline.TargetUrl = SanitizeUrl(inline.TargetUrl);
                }

                base.WriteInline(inline, isOpening, isClosing, out ignoreChildNodes);
            }
        }
    }
}
