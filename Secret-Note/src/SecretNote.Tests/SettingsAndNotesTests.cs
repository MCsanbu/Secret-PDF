using SecretNote.Core.Notes;
using SecretNote.Core.Settings;
using SecretNote.Core.Documents;
using SecretNote.Core.Drawing;
using SecretNote.Core.Annotations;
using SecretNote.Core.Updates;
using Xunit;

namespace SecretNote.Tests;

public class SettingsAndNotesTests
{
    [Fact]
    public async Task Settings_Save_Load_RoundTrip()
    {
        var path = Path.Combine(Path.GetTempPath(), $"settings_{Guid.NewGuid():N}.json");
        var s = SettingsStore.CreateDefault();
        s.Writing.DefaultTool = ToolType.Highlighter;
        s.Updates.Channel = UpdateChannel.Beta;
        try
        {
            await SettingsStore.SaveAsync(path, s);
            var loaded = await SettingsStore.LoadAsync(path);
            Assert.Equal(ToolType.Highlighter, loaded.Writing.DefaultTool);
            Assert.Equal(UpdateChannel.Beta, loaded.Updates.Channel);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task Settings_CorruptedFile_FallsBackToDefault()
    {
        var path = Path.Combine(Path.GetTempPath(), $"settings_{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, "{ not valid json !!!");
        try
        {
            var loaded = await SettingsStore.LoadAsync(path);
            Assert.Equal(ToolType.Pen, loaded.Writing.DefaultTool);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task TNote_Save_Load_RoundTrip()
    {
        var note = new TemporaryNote
        {
            SourceDocument = "/tmp/doc.pdf",
            PageIndex = 3,
            Content = { new TextAnnotation { Text = "重点" } },
        };
        var path = Path.Combine(Path.GetTempPath(), $"note_{Guid.NewGuid():N}.tnote");
        try
        {
            await TNoteSerializer.SaveAsync(path, note);
            var loaded = await TNoteSerializer.LoadAsync(path);
            Assert.Equal("/tmp/doc.pdf", loaded.SourceDocument);
            Assert.Equal(3, loaded.PageIndex);
            Assert.Single(loaded.Content);
            Assert.Equal("重点", Assert.IsType<TextAnnotation>(loaded.Content[0]).Text);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void RecentFiles_CapsAtCapacity_And_Dedups()
    {
        var recent = new RecentFiles(capacity: 3);
        recent.Add("/a.pdf", DocumentKind.Pdf);
        recent.Add("/b.pdf", DocumentKind.Pdf);
        recent.Add("/c.pdf", DocumentKind.Pdf);
        recent.Add("/d.pdf", DocumentKind.Pdf); // 超容量，最旧 /a 被淘汰
        Assert.Equal(3, recent.Entries.Count);
        Assert.Equal("/d.pdf", recent.Entries[0].Path);

        recent.Add("/b.pdf", DocumentKind.Pdf); // 去重 + 提前
        Assert.Equal(3, recent.Entries.Count);
        Assert.Equal("/b.pdf", recent.Entries[0].Path);
    }

    [Fact]
    public void RecentFiles_Json_RoundTrip()
    {
        var recent = new RecentFiles(capacity: 5);
        recent.Add("/x.pdf", DocumentKind.Pdf);
        var json = recent.ToJson();
        var other = new RecentFiles(capacity: 5);
        other.LoadFromJson(json);
        Assert.Equal("/x.pdf", Assert.Single(other.Entries).Path);
    }
}
