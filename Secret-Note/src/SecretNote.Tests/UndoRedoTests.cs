using SecretNote.Core.Annotations;
using SecretNote.Core.Commands;
using Xunit;

namespace SecretNote.Tests;

public class UndoRedoTests
{
    private sealed class Counter
    {
        public int Value;
    }

    private sealed class AddCommand : IUndoableCommand
    {
        private readonly Counter _c;
        private readonly int _delta;
        public string Description => "加";
        public AddCommand(Counter c, int delta) { _c = c; _delta = delta; }
        public void Execute() => _c.Value += _delta;
        public void Undo() => _c.Value -= _delta;
    }

    [Fact]
    public void Execute_Undo_Redo_RoundTrips()
    {
        var m = new UndoRedoManager();
        var c = new Counter();
        m.Execute(new AddCommand(c, 5));
        Assert.Equal(5, c.Value);

        Assert.True(m.Undo());
        Assert.Equal(0, c.Value);

        Assert.True(m.Redo());
        Assert.Equal(5, c.Value);
    }

    [Fact]
    public void NewCommand_ClearsRedoStack()
    {
        var m = new UndoRedoManager();
        var c = new Counter();
        m.Execute(new AddCommand(c, 1));
        m.Undo();
        Assert.True(m.CanRedo);

        m.Execute(new AddCommand(c, 2)); // 新命令后重做栈清空
        Assert.False(m.CanRedo);
        Assert.Equal(2, c.Value);
    }

    [Fact]
    public void Capacity_DropsOldest_WhenExceeded()
    {
        const int capacity = 100;
        var m = new UndoRedoManager(capacity);
        var c = new Counter();
        for (int i = 0; i < 150; i++) m.Execute(new AddCommand(c, 1));
        Assert.Equal(capacity, m.UndoCount);

        // 全部撤销也只能回到 150 - 100 = 50
        while (m.Undo()) { }
        Assert.Equal(50, c.Value);
    }

    [Fact]
    public void AnnotationCommands_AddRemove_RoundTrip()
    {
        var layer = new AnnotationLayer();
        var history = new UndoRedoManager();
        var ann = new StrokeAnnotation();

        history.Execute(new AddAnnotationCommand(layer, ann));
        Assert.Equal(1, layer.Count);

        history.Undo();
        Assert.Equal(0, layer.Count);

        history.Redo();
        Assert.Equal(1, layer.Count);

        history.Execute(new RemoveAnnotationCommand(layer, ann));
        Assert.Equal(0, layer.Count);

        history.Undo();
        Assert.Equal(1, layer.Count);
    }
}
