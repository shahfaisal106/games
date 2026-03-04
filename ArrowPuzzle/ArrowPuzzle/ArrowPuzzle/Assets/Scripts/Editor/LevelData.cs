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

    // Constructor for creating new level
    public LevelData()
    {
        size = new GridSize { x = 5, y = 5 };
        timeLimit = 180;
        name = "";
        arrows = new List<Arrow>();
        wayBlockers = new List<WayBlockerData>();
        blackHoles = new List<GridPosition>();
        portals = new List<Portal>();
    }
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

    public GridPosition() { }
    
    public GridPosition(int x, int y)
    {
        this.x = x;
        this.y = y;
    }
}

[Serializable]
public class Arrow
{
    public List<GridPosition> nodes;
    public int color;

    public Arrow()
    {
        nodes = new List<GridPosition>();
        color = 0;
    }
}

[Serializable]
public class Portal
{
    public GridPosition entrance;
    public GridPosition exit;

    public Portal()
    {
        entrance = new GridPosition();
        exit = new GridPosition();
    }
}

[Serializable]
public class WayBlockerData
{
    public GridPosition position;
    public int lockTime;
}

