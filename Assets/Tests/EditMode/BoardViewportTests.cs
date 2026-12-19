using FiveInARow;
using NUnit.Framework;
using UnityEngine;

public sealed class BoardViewportTests
{
    [TestCase(10f, 86f, 1260f, 610f, 40f, 60f, 88f, 88f)]
    [TestCase(10f, 160f, 370f, 534f, 40f, 130f, 88f, 88f)]
    [TestCase(10f, 86f, 1260f, 610f, 1250f, 660f, 88f, 88f)]
    [TestCase(10f, 160f, 370f, 534f, 340f, 670f, 88f, 88f)]
    [TestCase(10f, 86f, 1260f, 610f, 20f, 74f, 24f, 24f)]
    [TestCase(10f, 160f, 370f, 534f, 368f, 680f, 24f, 24f)]
    public void CellAtBoardEdgeStaysWithinViewport(float x, float y, float width, float height,
        float cellX, float cellY, float cellWidth, float cellHeight)
    {
        var viewport = new Rect(x, y, width, height);
        var cell = new Rect(cellX, cellY, cellWidth, cellHeight);
        var visible = GameView.ClipCell(viewport, cell);

        Assert.Greater(visible.width, 0);
        Assert.Greater(visible.height, 0);
        Assert.GreaterOrEqual(visible.xMin, 0);
        Assert.GreaterOrEqual(visible.yMin, 0);
        Assert.LessOrEqual(visible.xMax, viewport.width);
        Assert.LessOrEqual(visible.yMax, viewport.height);
    }
}
