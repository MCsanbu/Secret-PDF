using SecretNote.Core.Annotations;
using SecretNote.Core.Drawing;
using SecretNote.Core.Documents;
using Xunit;

namespace SecretNote.Tests;

public class AnnotationSerializationTests
{
    [Fact]
    public async Task Save_Load_PreservesAllKinds()
    {
        var layer = new AnnotationLayer();
        layer.Add(new StrokeAnnotation
        {
            PageIndex = 1,
            Tool = ToolType.Pen,
            Pen = new PenParameters { ColorArgb = 0xFFD63A3A, Thickness = 3 },
            Points = { StrokePoint.Create(10, 20, 0.8), StrokePoint.Create(30, 40, 0.9) },
        });
        layer.Add(new ShapeAnnotation { PageIndex = 1, Shape = ShapeType.Arrow, StartX = 1, StartY = 2, EndX = 3, EndY = 4 });
        layer.Add(new TextAnnotation { PageIndex = 2, Text = "备注", X = 5, Y = 6 });
        layer.Add(new NoteAnnotation { PageIndex = 2, Content = "便签", X = 7, Y = 8 });

        var path = Path.Combine(Path.GetTempPath(), $"snote_{Guid.NewGuid():N}.snote");
        var info = new DocumentInfo { FilePath = "/tmp/fake.pdf", Kind = DocumentKind.Pdf, FileSizeBytes = 123 };
        try
        {
            await AnnotationStore.SaveAsync(path, layer, info);
            var loaded = await AnnotationStore.LoadAsync(path);

            Assert.Equal(4, loaded.Count);
            Assert.Contains(loaded.Items, a => a is StrokeAnnotation);
            Assert.Contains(loaded.Items, a => a is ShapeAnnotation);
            Assert.Contains(loaded.Items, a => a is TextAnnotation);
            Assert.Contains(loaded.Items, a => a is NoteAnnotation);

            var stroke = Assert.IsType<StrokeAnnotation>(loaded.Items.First(a => a is StrokeAnnotation));
            Assert.Equal(2, stroke.Points.Count);
            Assert.Equal(ToolType.Pen, stroke.Tool);
            Assert.Equal(0xFFD63A3A, stroke.Pen.ColorArgb);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task Load_MissingFile_ReturnsEmptyLayer()
    {
        var layer = await AnnotationStore.LoadAsync("/nonexistent/file.snote");
        Assert.Equal(0, layer.Count);
    }

    [Fact]
    public async Task Load_NewerVersion_Throws()
    {
        var path = Path.Combine(Path.GetTempPath(), $"snote_{Guid.NewGuid():N}.snote");
        await File.WriteAllTextAsync(path, """{"formatVersion":99,"annotations":[]}""");
        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => AnnotationStore.LoadAsync(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
