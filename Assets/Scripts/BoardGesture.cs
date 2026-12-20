using UnityEngine;

namespace FiveInARow
{
    public sealed class BoardGesture
    {
        private Vector2 origin;
        private bool pressed, dragging;
        public Cell? Highlight { get; private set; }
        public bool IsDragging => dragging;

        public void Press(Vector2 point, Cell cell, bool valid)
        {
            origin = point;
            pressed = true;
            dragging = false;
            Highlight = valid ? cell : (Cell?)null;
        }

        public void Drag(Vector2 point)
        {
            if (!pressed) return;
            if ((point - origin).sqrMagnitude > 81f) dragging = true;
            if (dragging) Highlight = null;
        }

        public Cell? Release(Vector2 point, bool inside)
        {
            Drag(point);
            var result = pressed && !dragging && inside ? Highlight : null;
            Cancel();
            return result;
        }

        public void Cancel()
        {
            pressed = false;
            dragging = false;
            Highlight = null;
        }
    }
}
