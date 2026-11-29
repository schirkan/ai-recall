using System.Collections.Generic;
using System.IO;
using System.Linq;
using AiRecall.Core.Models;
using AiRecall.Core.Persistence;
using Xunit;

namespace AiRecall.Core.Tests.Persistence;

/// <summary>
/// Vertrag der zentralen Capture-Persistenz:
/// <list type="bullet">
///   <item>ein Pfadschema fuer alle Reader (kein reader-spezifischer Sonderpfad),</item>
///   <item>ein zentrales Frontmatter-Template,</item>
///   <item>eine kuratierte Attribut-Menge — Identifier und Review-Infos,</item>
///   <item>keine rein technischen Felder und keine Pipeline-Transport-Felder.</item>
/// </list>
/// </summary>
public class CapturePersistenceContractTests
{
    private static readonly DateTimeOffset Timestamp = new(2026, 7, 5, 18, 30, 45, 123, TimeSpan.Zero);

    private static WindowInfo MakeWindow(string process = "OUTLOOK") =>
        new(new IntPtr(0x1234), "Some Title", 4242, process, true, new WindowRect(0, 0, 800, 600));

    private static AppContentRecord MakeRecord(Dictionary<string, string>? extra = null) =>
        new(
            ContentMarkdown: "Body-Text",
            ContextLabel: "Rechnung Nr. 42",
            ContextKind: "outlook-mail",
            ReaderName: "Outlook",
            ReaderVersion: "1.0.0",
            Extra: extra);

    // ========================================================================
    // Attribut-Politik
    // ========================================================================

    [Fact]
    public void Filter_KeepsIdentifierAndReviewFields()
    {
        var input = new Dictionary<string, string>
        {
            ["url"] = "https://example.com",
            ["entryId"] = "ABC-123",
            ["from"] = "alice@example.com",
            ["unread"] = "true",
        };

        var filtered = CaptureAttributes.Filter(input).ToDictionary(k => k.Key, v => v.Value);

        Assert.Equal("https://example.com", filtered["url"]);
        Assert.Equal("ABC-123", filtered["entryId"]);
        Assert.Equal("alice@example.com", filtered["from"]);
        Assert.Equal("true", filtered["unread"]);
    }

    [Fact]
    public void Filter_DropsPurelyTechnicalFields()
    {
        var input = new Dictionary<string, string>
        {
            ["source"] = "teams-title-fallback",
            ["strategy"] = "uia",
            ["contentSource"] = "ocrmypdf",
            ["hasContent"] = "true",
            ["includeTags"] = "false",
            ["senderCount"] = "3",
            ["uiaContent"] = "transport",
        };

        var filtered = CaptureAttributes.Filter(input).ToList();

        Assert.Empty(filtered);
    }

    [Fact]
    public void Filter_DropsEmptyValues()
    {
        var input = new Dictionary<string, string>
        {
            ["url"] = "https://example.com",
            ["filePath"] = "   ",
            ["from"] = string.Empty,
        };

        var filtered = CaptureAttributes.Filter(input).ToDictionary(k => k.Key, v => v.Value);

        Assert.Single(filtered);
        Assert.True(filtered.ContainsKey("url"));
    }

    [Fact]
    public void Filter_NullInput_ReturnsEmpty()
    {
        Assert.Empty(CaptureAttributes.Filter(null));
    }

    // ========================================================================
    // Zentrales Frontmatter-Template
    // ========================================================================

    [Fact]
    public void WriteReaderDocument_UsesCentralPathScheme()
    {
        var root = Path.Combine(Path.GetTempPath(), "airecall-contract-" + Guid.NewGuid().ToString("N"));
        try
        {
            var path = CaptureWriter.WriteReaderDocument(
                MakeRecord(new Dictionary<string, string> { ["entryId"] = "E1" }),
                root,
                Timestamp,
                "OUTLOOK",
                ".mail");

            // Ein einziges Schema fuer alle Reader:
            // {root}/{yyyy-MM-dd}/{source}/{base}{suffix}.md
            Assert.Equal(
                Path.Combine(root, "2026-07-05", "OUTLOOK", "183045-123.mail.md"),
                path);
            Assert.True(File.Exists(path));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void WriteReaderDocument_AvoidsFilenameCollision()
    {
        var root = Path.Combine(Path.GetTempPath(), "airecall-contract-" + Guid.NewGuid().ToString("N"));
        try
        {
            var first = CaptureWriter.WriteReaderDocument(MakeRecord(), root, Timestamp, "OUTLOOK", ".mail");
            var second = CaptureWriter.WriteReaderDocument(MakeRecord(), root, Timestamp, "OUTLOOK", ".mail");

            Assert.NotEqual(first, second);
            Assert.True(File.Exists(first));
            Assert.True(File.Exists(second));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void WriteReaderDocument_ContainsCentralFrontmatterWithoutTechnicalFields()
    {
        var root = Path.Combine(Path.GetTempPath(), "airecall-contract-" + Guid.NewGuid().ToString("N"));
        try
        {
            var extra = new Dictionary<string, string>
            {
                ["entryId"] = "E1",
                ["from"] = "alice@example.com",
                ["subject"] = "Rechnung",
                ["source"] = "inbox-poll",
                ["strategy"] = "uia",
                ["uiaContent"] = "transport",
            };

            var path = CaptureWriter.WriteReaderDocument(MakeRecord(extra), root, Timestamp, "OUTLOOK", ".mail");
            var text = File.ReadAllText(path);

            Assert.Contains("kind: ", text);
            Assert.Contains("reader: ", text);
            Assert.Contains("entryId: ", text);
            Assert.Contains("from: ", text);
            Assert.Contains("subject: ", text);

            // Rein technische Felder und Transport-Felder gehören nicht ins Frontmatter.
            Assert.DoesNotContain("source: ", text);
            Assert.DoesNotContain("strategy: ", text);
            Assert.DoesNotContain("uiaContent: ", text);

            // Genau ein Frontmatter-Block.
            Assert.Equal(2, text.Split("\n").Count(l => l.Trim() == "---"));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void WriteContent_UsesCentralFrontmatterAndOmitsTechnicalFields()
    {
        var root = Path.Combine(Path.GetTempPath(), "airecall-contract-" + Guid.NewGuid().ToString("N"));
        try
        {
            var extra = new Dictionary<string, string>
            {
                ["pageId"] = "PG-1",
                ["notebook"] = "My Notebook",
                ["contentSource"] = "onenote-xml",
                ["hasContent"] = "true",
            };

            var path = CaptureWriter.WriteContent(
                MakeRecord(extra),
                MakeWindow("onenote"),
                Timestamp,
                root);

            Assert.NotNull(path);
            var text = File.ReadAllText(path!);

            Assert.Contains("pageId: ", text);
            Assert.Contains("notebook: ", text);
            Assert.DoesNotContain("contentSource: ", text);
            Assert.DoesNotContain("hasContent: ", text);
            Assert.Equal(2, text.Split("\n").Count(l => l.Trim() == "---"));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void UpdateConversionStatus_RemovesUiaContentFromCompletedFrontmatter()
    {
        var root = Path.Combine(Path.GetTempPath(), "airecall-contract-" + Guid.NewGuid().ToString("N"));
        try
        {
            var mdPath = Path.Combine(root, "capture.md");
            Directory.CreateDirectory(root);
            File.WriteAllText(mdPath, string.Join("\n", new[]
            {
                "---",
                "timestamp: 2026-07-05T18:30:45.0000000+00:00",
                "title: \"Some Title\"",
                "uiaContent: \"transport-payload\"",
                "conversion: \"pending\"",
                "---",
                "",
                "# Some Title",
                "",
                "## Content",
                "",
                "_(conversion pending)_",
                "",
            }));

            CaptureWriter.UpdateConversionStatus(mdPath, "done", converterUsed: "uia");

            var text = File.ReadAllText(mdPath);
            Assert.DoesNotContain("uiaContent", text);
            Assert.Contains("conversion: ", text);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}
