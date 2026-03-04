using System;
using System.Collections.Generic;

// Level data structure for JSON parsing
[Serializable]
public class LevelData
{
    public GridSize size;
    public int timeLimit;
    public string name;
    public List<Arrow> arrows;
    public List<WayBlockerData> wayBlockers;
    public List<GridPosition> blackHoles;
    public List<Portal> portals;
}

[Serializable]
public class GridSize
{
    public int x;
    public int y;
}

[Serializable]
public class GridPosition
{
    public int x;
    public int y;
}

[Serializable]
public class Arrow
{
    public List<GridPosition> nodes;
    public int color;
}

[Serializable]
public class Portal
{
    public GridPosition entrance;
    public GridPosition exit;
}

[Serializable]
public class WayBlockerData
{
    public GridPosition position;
    public int lockTime;
}

