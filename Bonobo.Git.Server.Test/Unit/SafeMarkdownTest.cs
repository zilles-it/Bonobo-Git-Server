using Bonobo.Git.Server.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bonobo.Git.Server.Test.Unit
{
    [TestClass]
    public class SafeMarkdownTest
    {
        private static readonly System.Text.RegularExpressions.Regex UnsafeAttribute = new System.Text.RegularExpressions.Regex(
            "(href|src)=\"[^\"]*(script|data):", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        [TestMethod]
        public void MarkdownIsRendered()
        {
            var html = SafeMarkdown.ToHtml("# Title\n\n**bold** [link](https://example.com/) ![img](images/logo.png)");
            StringAssert.Contains(html, "<h1>Title</h1>");
            StringAssert.Contains(html, "<strong>bold</strong>");
            StringAssert.Contains(html, "<a href=\"https://example.com/\">link</a>");
            StringAssert.Contains(html, "<img src=\"images/logo.png\"");
        }

        [TestMethod]
        public void HtmlBlocksAreEncoded()
        {
            var html = SafeMarkdown.ToHtml("<script>alert(1)</script>");
            StringAssert.DoesNotMatch(html, new System.Text.RegularExpressions.Regex("<script", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
            StringAssert.Contains(html, "&lt;script&gt;");
        }

        [TestMethod]
        public void InlineHtmlIsEncoded()
        {
            var html = SafeMarkdown.ToHtml("text <img src=x onerror=alert(1)> more");
            StringAssert.DoesNotMatch(html, new System.Text.RegularExpressions.Regex("<img", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
            StringAssert.Contains(html, "&lt;img");
        }

        [TestMethod]
        public void ScriptLinksAreNeutralized()
        {
            foreach (var markdown in new[]
            {
                "[x](javascript:alert(1))",
                "[x](JaVaScRiPt:alert(1))",
                "[x](java&#09;script:alert(1))",
                "[x](javascript&colon;alert(1))",
                "<javascript:alert(1)>",
                "[x](vbscript:msgbox)",
                "[x](data:text/html;base64,PHNjcmlwdD4=)",
                "![x](javascript:alert(1))",
            })
            {
                var html = SafeMarkdown.ToHtml(markdown);
                Assert.IsFalse(UnsafeAttribute.IsMatch(html), markdown + " rendered as " + html);
                Assert.IsTrue(html.Contains("=\"#\""), markdown + " rendered as " + html);
            }
        }

        [TestMethod]
        public void SafeUrlsAreKept()
        {
            Assert.AreEqual("https://example.com/a", SafeMarkdown.SanitizeUrl("https://example.com/a"));
            Assert.AreEqual("http://example.com/a", SafeMarkdown.SanitizeUrl("http://example.com/a"));
            Assert.AreEqual("mailto:a@b.c", SafeMarkdown.SanitizeUrl("mailto:a@b.c"));
            Assert.AreEqual("docs/readme.md", SafeMarkdown.SanitizeUrl("docs/readme.md"));
            Assert.AreEqual("docs/a:b.md", SafeMarkdown.SanitizeUrl("docs/a:b.md"));
            Assert.AreEqual("#anchor", SafeMarkdown.SanitizeUrl("#anchor"));
            Assert.AreEqual("#", SafeMarkdown.SanitizeUrl("javascript:alert(1)"));
            Assert.AreEqual("#", SafeMarkdown.SanitizeUrl(" java\tscript:alert(1)"));
        }
    }
}
