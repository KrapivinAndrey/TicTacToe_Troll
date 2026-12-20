using FiveInARow;
using NUnit.Framework;
using UnityEngine;

public sealed class BoardGestureTests
{
    [Test]
    public void HoldHighlightsAndReleaseCommitsOneCell()
    {
        var gesture = new BoardGesture();
        var cell = new Cell(1, 2);
        gesture.Press(new Vector2(100, 100), cell, true);
        Assert.AreEqual(cell, gesture.Highlight);
        Assert.AreEqual(cell, gesture.Release(new Vector2(100, 100), true));
        Assert.IsNull(gesture.Highlight);
        Assert.IsNull(gesture.Release(new Vector2(100, 100), true));
    }

    [Test]
    public void DragAndPinchNeverCommit()
    {
        var gesture = new BoardGesture();
        var cell = new Cell(1, 2);
        gesture.Press(Vector2.zero, cell, true);
        gesture.Drag(new Vector2(20, 0));
        Assert.IsNull(gesture.Highlight);
        Assert.IsNull(gesture.Release(new Vector2(20, 0), true));
        gesture.Press(Vector2.zero, cell, true);
        gesture.Cancel();
        Assert.IsNull(gesture.Release(Vector2.zero, true));
    }

    [Test]
    public void InvalidCellAndReleaseOutsideNeverCommit()
    {
        var gesture = new BoardGesture();
        gesture.Press(Vector2.zero, new Cell(2, 0), false);
        Assert.IsNull(gesture.Highlight);
        Assert.IsNull(gesture.Release(Vector2.zero, true));
        gesture.Press(Vector2.zero, new Cell(2, 0), true);
        Assert.IsNull(gesture.Release(Vector2.zero, false));
    }
}
