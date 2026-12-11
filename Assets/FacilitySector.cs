using System.Collections.Generic;
using UnityEngine;

public sealed class FacilitySector
{
    public const int Count = 8;
    public static readonly string[] Names = {
        "Intake and Diagnostics", "Return Gallery", "Protection Bay", "Interlock Lab",
        "Twin Feed Hall", "Isolation Floor", "Transfer Station", "Main Airlock"
    };
    public static readonly string[] Briefs = {
        "Dock the power cart. Isolate the supply and diagnose the disconnected return.",
        "Trace the return conductor through the instrument alcove.",
        "Isolate the supply before reseating the protection fuse.",
        "Energize the relay coil from its separate control switch.",
        "Dock both power carts and close each branch isolator.",
        "Open the floor breaker before crossing the live test apron.",
        "Open the damaged route and close the alternate feed.",
        "Restore both plants. Once the alarm starts, clear the airlock."
    };

    public struct Panel
    {
        public Vector2Int Cell;
        public string Name, Gate, Kind;
        public bool Initial, Service;
        public int Branch;
    }

    public char[,] Tiles { get; private set; }
    public Vector2Int Entry { get; private set; }
    public Vector2Int Exit { get; private set; }
    public Vector2Int[] Carts { get; private set; }
    public Vector2Int[] Sockets { get; private set; }
    public Panel[] Panels { get; private set; }
    public Vector2Int[] Hazards { get; private set; }
    public Vector2Int Machine { get; private set; }
    public int Width => Tiles.GetLength(0);
    public int Height => Tiles.GetLength(1);
    public int Index { get; private set; }
    public int Theme => Index < 3 ? 0 : Index < 6 ? 1 : 2;

    public bool Walkable(Vector2Int p) =>
        p.x >= 0 && p.y >= 0 && p.x < Width && p.y < Height && Tiles[p.x,p.y] == '.';

    public static FacilitySector Training()
    {
        var room=Create(1);
        room.Entry=new Vector2Int(2,8);
        room.Carts=new[]{new Vector2Int(6,8)};
        room.Sockets=new[]{new Vector2Int(8,8)};
        room.Panels=new[]{new Panel { Cell=new Vector2Int(8,7),Gate="source",Name="Training switch",Kind="switch" }};
        room.Exit=new Vector2Int(21,8);
        for(int y=0;y<room.Height;y++)
        for(int x=0;x<room.Width;x++)
            room.Tiles[x,y]=x<1 || x>22 || y<5 || y>11 || (x==16 && y!=8) ? '#' : '.';
        return room;
    }

    public static FacilitySector Create(int index)
    {
        int w = new[] {24,24,24,26,28,28,32,36}[index];
        int h = new[] {16,16,16,18,18,20,22,24}[index];
        int aisle = h / 2;
        var level = new FacilitySector {
            Index = index, Tiles = new char[w,h], Entry = index==0 ? new Vector2Int(2,4) : new Vector2Int(2,aisle),
            Exit = new Vector2Int(index==5 || index==6 || index==7 ? w-2 : w-4,aisle),
            Machine = new Vector2Int(w-4,aisle-4)
        };
        for (int y=0; y<h; y++)
        for (int x=0; x<w; x++)
            level.Tiles[x,y] = x==0 || y==0 || x==w-1 || y==h-1 ? '#' : '.';
        for (int x=1; x<w-1; x++)
        {
            if (x % 7 != 2 && x % 7 != 3)
            {
                level.Tiles[x,aisle-2] = '#';
                level.Tiles[x,aisle+2] = '#';
            }
        }
        for (int x=10; x<w-3; x+=7)
        {
            for (int y=1; y<aisle-3; y++)
                if (y!=2 && y!=aisle-4) level.Tiles[x,y] = '#';
            for (int y=aisle+3; y<h-1; y++)
                if (y!=h-3) level.Tiles[x,y] = '#';
        }
        for(int y=2;y<h-2;y++)
        for(int x=9;x<w-5;x++)
        {
            bool plantBay=y<aisle-4 && (y+index)%4==0;
            bool testBay=y>aisle+3 && (x+index)%7==4 && y<h-4;
            if((plantBay && x%7>=4 && x%7<=6) || testBay) level.Tiles[x,y]='M';
        }
        bool dual = index == 4 || index == 7;
        level.Carts = dual ? new[] {new Vector2Int(4,3),new Vector2Int(4,h-4)}
                           : new[] {new Vector2Int(4,3)};
        level.Sockets = dual ? new[] {new Vector2Int(7,3),new Vector2Int(7,h-4)}
                             : new[] {new Vector2Int(7,3)};
        var panels = new List<Panel>();
        void Add(int x,int y,string name,string gate,string kind,bool initial=false,bool service=false,int branch=0)
        {
            panels.Add(new Panel { Cell=new Vector2Int(x,y),Name=name,Gate=gate,Kind=kind,
                Initial=initial,Service=service,Branch=branch });
        }
        Add(3,aisle-1,"Main isolator","source","switch",true);
        if (index == 0 || index == 1)
            Add(index==0 ? 12 : 16,h-4,"Return service panel","return0","terminal",false,true);
        if (index == 1)
            Add(19,aisle-4,"Return junction J2","junction","terminal",false,true);
        if (index == 2) Add(12,h-4,"Fuse carrier F1","feed0","fuse",false,true);
        if (index == 3) Add(13,h-4,"Relay control K1","control","switch");
        if (dual)
        {
            Add(13,aisle-4,"Branch A isolator","feed0","switch");
            Add(15,h-4,"Branch B isolator","feed1","switch",branch:1);
        }
        if (index == 5) Add(12,aisle-1,"Test floor breaker","hazard","switch",true);
        if (index == 6)
        {
            Add(12,aisle-1,"Damaged feeder","damaged","switch",true);
            Add(17,h-4,"Transfer feeder","transfer","switch");
        }
        level.Panels = panels.ToArray();
        var hazards = new List<Vector2Int>();
        if (index == 5 || index == 6)
        {
            for (int y=aisle-1;y<=aisle+1;y++) hazards.Add(new Vector2Int(w-7,y));
            for (int x=w-6;x<w-2;x++)
            for (int y=1;y<h-1;y++)
                if (y<aisle-1 || y>aisle+1) level.Tiles[x,y]='#';
        }
        level.Hazards = hazards.ToArray();
        foreach (var panel in level.Panels) level.Tiles[panel.Cell.x,panel.Cell.y]='.';
        level.Tiles[level.Machine.x,level.Machine.y]='.';
        foreach(var cell in level.Carts) level.Tiles[cell.x,cell.y]='.';
        foreach(var cell in level.Sockets) level.Tiles[cell.x,cell.y]='.';
        return level;
    }
}
