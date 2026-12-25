using System;

namespace MindLeaf;

// Pointer capture during drag selection can interrupt the platform double-tap gesture.
internal sealed class NodeClicks
{
    Topic? previous;
    double x, y;
    long time;

    public void Reset() => previous = null;

    public bool Click(Topic? node, double px, double py, long now, uint interval)
    {
        if (node == null) { Reset(); return false; }
        if (node == previous && now - time <= interval && Math.Abs(px - x) <= 5 && Math.Abs(py - y) <= 5)
        {
            Reset();
            return true;
        }
        previous = node;
        x = px;
        y = py;
        time = now;
        return false;
    }
}
