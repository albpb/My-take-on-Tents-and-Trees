using UnityEngine;

public class Cell
{
    // Position
    public Vector2Int position { get; set; }

    
    // Cell condition
    public bool tree { get; set; }
    public bool touched { get; set; }
    public bool theory_tent { get; set; }

    // Game conditions
    public bool grassed { get; set; }
    public bool tented { get; set; }
    public bool error { get; set; }

    public Cell()
    {
        tree = false;
        touched = false;

        grassed = false;
        tented = false;
        error = false;
        theory_tent = false;
    }

    public bool IsFreePushTent()
    {
        if (tree || touched || theory_tent) return false;
        return true;
    }
    public bool IsAreaFree()
    {
        if (touched || theory_tent) return false;
        return true;
    }
}
