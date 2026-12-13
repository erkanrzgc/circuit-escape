using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Original illustrations for the facility's three industrial environments.</summary>
public static class FacilityArt
{
    const int Size = 128;
    static readonly Dictionary<(string, int), Sprite> Sprites = new Dictionary<(string, int), Sprite>();
    static readonly Color32 Void = Hex(0x101821);
    static readonly Color32 Amber = Hex(0xf2ad4f);
    static readonly Color32 Cyan = Hex(0x61ead1);
    static readonly Color32 Red = Hex(0xff655b);

    public static Sprite Get(string key, int theme = 0)
    {
        theme = Math.Max(0, Math.Min(2, theme));
        key = key ?? "floor0";
        if (Sprites.TryGetValue((key, theme), out var sprite)) return sprite;

        var canvas = new Canvas(new Palette(theme));
        bool online = key.EndsWith("-on", StringComparison.Ordinal);
        switch (key)
        {
            case "credit":
                canvas.Shadow(64,95,35,9);
                canvas.Disc(64,60,35,Void);
                canvas.Disc(64,60,31,Amber);
                canvas.Disc(64,60,24,Hex(0xa35518));
                canvas.Line(69,41,55,62,7,Amber);
                canvas.Line(55,62,73,62,7,Amber);
                canvas.Line(73,62,59,80,7,Amber);
                break;
            case "star":
            case "star-on":
                canvas.Star(64,66,58,24,Void);
                canvas.Star(64,66,48,19,online ? Amber : Hex(0x3a4b57));
                if(online) canvas.Star(58,58,18,8,Hex(0xffd99a));
                break;
            case "practice":
                canvas.Box(0,0,128,128,Hex(0x637b88));
                canvas.Gradient(2,2,126,126,5,Hex(0xc5d6da),Hex(0x8fa8b3));
                canvas.Outline(6,6,122,122,4,1,Hex(0xdde8ea));
                canvas.Box(52,3,76,6,Hex(0x536d79));
                break;
            case "Cable": case "Fuse": case "Board": case "charger": case "charger-on": case "repair": case "repair-on":
                DrawService(canvas,key,online); break;
            case "floor1": DrawFloor(canvas, true); break;
            case "bulkhead": DrawBulkhead(canvas,false); break;
            case "lamp": DrawBulkhead(canvas,true); break;
            case "wall": DrawWall(canvas); break;
            case "hazard":
            case "hazard-on": DrawHazard(canvas, online); break;
            case "battery": DrawBattery(canvas); break;
            case "socket":
            case "socket-on": DrawSocket(canvas, online); break;
            case "door":
            case "door-on": DrawDoor(canvas, online); break;
            case "switch":
            case "switch-on": DrawSwitch(canvas, online); break;
            case "fuse":
            case "fuse-on": DrawFuse(canvas, online); break;
            case "terminal": DrawTerminal(canvas); break;
            case "machine":
            case "machine-on": DrawMachine(canvas, online); break;
            case "exit":
            case "exit-on": DrawExit(canvas, online); break;
            case "hub":
            case "hub-on": DrawHub(canvas, online); break;
            default: DrawFloor(canvas, false); break;
        }

        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        texture.name = "Facility " + key + " " + theme;
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(canvas.Pixels);
        texture.Apply();
        sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(.5f, .5f), Size);
        sprite.name = texture.name;
        Sprites[(key, theme)] = sprite;
        return sprite;
    }

    static void DrawService(Canvas c,string key,bool online)
    {
        bool pad=key.StartsWith("charger"), panel=key.StartsWith("repair");
        Color32 lamp=online ? Cyan : Amber;
        c.Shadow(64,95,50,15);
        if(pad || panel)
        {
            c.Bevel(6,8,122,116,12,c.P.Metal);
            c.Round(12,14,116,109,9,Void);
            c.Outline(15,17,113,106,9,3,lamp);
            if(panel)
            {
                for(int i=0;i<3;i++)
                {
                    int y=38+22*i;
                    c.Line(34,y,58,y,5,lamp);
                    c.Line(58,y,72,y-9,5,lamp);
                    c.Line(72,y-9,93,y-9,5,lamp);
                    c.Lamp(34,y,lamp,5);
                    c.Lamp(93,y-9,lamp,5);
                }
            }
            else
            {
                c.Line(72,30,50,63,12,lamp);
                c.Line(50,63,78,63,12,lamp);
                c.Line(78,63,56,94,12,lamp);
                for(int x=26;x<106;x+=17) c.Box(x,112,x+10,116,lamp);
            }
            return;
        }
        c.Round(18,18,110,108,18,Void);
        c.Outline(20,20,108,106,16,3,Amber);
        if(key=="Cable")
        {
            c.Outline(36,36,86,88,24,8,Amber);
            c.Outline(48,48,74,76,12,5,Amber);
            c.Line(75,85,94,66,6,Amber);
            c.Box(85,50,99,68,Cyan);
        }
        else if(key=="Fuse")
        {
            c.Round(48,30,80,96,5,c.P.Rim);
            c.Box(51,44,77,82,Void);
            c.Line(64,43,64,83,6,Amber);
        }
        else
        {
            for(int i=39;i<94;i+=12) { c.Box(i,32,i+4,94,Amber); c.Box(32,i,96,i+4,Amber); }
            c.Round(38,38,90,88,5,Void);
            c.Outline(43,43,85,83,4,4,Cyan);
        }
    }

    static void DrawFloor(Canvas c, bool inset)
    {
        c.Box(0, 0, 128, 128, c.P.Dark);
        c.Gradient(1, 1, 127, 126, 1, inset ? c.P.LightFloor : c.P.Floor, c.P.Floor, .9f);
        c.Grit(2, 2, 126, 126, inset ? 17 : 31, 4);
        c.Line(2, 2, 126, 2, 1, Tint(c.P.Floor, 1.22f));
        c.Line(2, 126, 126, 126, 1, Tint(c.P.Dark, 1.45f));
        c.Line(2, 2, 2, 126, 1, Tint(c.P.Floor, 1.12f));
        if (inset)
        {
            c.Line(0, 18, 128, 18, 2, Alpha(c.P.Dark, .62f));
            c.Line(0, 20, 128, 20, 1, Alpha(c.P.LightFloor, .51f));
            c.Line(0, 108, 128, 108, 2, Alpha(c.P.Dark, .62f));
            c.Line(0, 110, 128, 110, 1, Alpha(c.P.LightFloor, .45f));
        }
        else
        {
            c.Line(18, 0, 18, 128, 1, Alpha(c.P.Dark, .33f));
            c.Line(21, 0, 21, 128, .7f, Alpha(c.P.LightFloor, .25f));
            c.Line(107, 0, 107, 128, 1, Alpha(c.P.Dark, .33f));
        }

        var scratch = Alpha(c.P.Rim, .22f);
        c.Line(86, 47, 75, 51, 1, scratch);
        c.Line(82, 49, 65, 55, .6f, Alpha(scratch, .65f));
        c.Line(38, 91, 32, 92, .7f, scratch);
        c.Line(43, 95, 29, 97, .6f, Alpha(scratch, .60f));
        for (int x = 9; x < 120; x += 109)
        for (int y = 9; y < 120; y += 109)
            c.Rivet(x, y, 2.6f);
    }

    static void DrawBulkhead(Canvas c,bool lit)
    {
        c.Box(0,0,128,128,c.P.Dark);
        c.Gradient(0,72,128,120,1,c.P.DimMetal,c.P.Dark);
        c.Bevel(1,9,127,96,5,c.P.DimMetal);
        c.Gradient(6,16,122,85,4,c.P.Metal,c.P.DimMetal,.52f);
        c.Grit(8,18,120,82,63,7);
        for(int i=0;i<2;i++)
        {
            int x=12+i*104;
            c.Rivet(x,24,3);
            c.Rivet(x,79,3);
            c.Line(x,34,x,69,3,c.P.Dark);
        }
        c.Line(0,100,128,100,3,c.P.Metal);
        c.Line(0,111,128,111,4,c.P.Dark);
        if(lit)
        {
            c.Bevel(22,32,106,66,6,c.P.Dark);
            c.Box(29,44,99,55,Cyan);
            c.Box(29,46,99,50,Hex(0xcffffa));
        }
        else
        {
            c.Line(24,35,42,52,3,c.P.DimMetal);
            c.Line(42,52,86,52,3,c.P.DimMetal);
            c.Line(86,52,104,35,3,c.P.DimMetal);
        }
    }

    static void DrawWall(Canvas c)
    {
        c.Box(0, 0, 128, 128, c.P.Dark);
        c.Gradient(0, 76, 128, 119, 1, c.P.Metal, c.P.Dark);
        c.Bevel(1, 9, 127, 96, 5, c.P.DimMetal);
        c.Gradient(7, 21, 121, 87, 6, Tint(c.P.Dark, 1.17f), Tint(c.P.Dark, .85f), 1);
        c.Grit(9, 24, 119, 83, 42, 8);
        c.Line(9, 22, 119, 22, 1.4f, Alpha(c.P.Rim, .62f));
        c.Line(9, 86, 119, 86, 1.2f, Alpha(c.P.Dark, .88f));
        c.Gradient(14, 33, 114, 69, 5, c.P.Dark, c.P.DimMetal, .65f);
        for (int y = 39; y < 67; y += 7)
        {
            c.Line(19, y, 108, y, 3, Void);
            c.Line(21, y + 1.8f, 106, y + 1.8f, 1, Alpha(c.P.Rim, .62f));
        }
        c.Box(0, 95, 128, 101, Tint(c.P.Metal, .92f));
        c.Box(0, 101, 128, 104, Tint(c.P.Rim, .72f));
        c.Box(0, 109, 128, 113, Alpha(c.P.LightFloor, .75f));
        c.Line(0, 120, 128, 120, 2, Alpha(c.P.Rim, .36f));
        for (int x = 9; x <= 119; x += 110)
        {
            c.Rivet(x, 19, 3);
            c.Rivet(x, 88, 3);
        }
        c.Box(96, 73, 109, 78, c.P.Dark);
        c.Box(98, 75, 102, 76.5f, c.P.Mark);
        c.Box(104, 75, 107, 76.5f, Tint(c.P.Mark, .6f));
    }

    static void DrawHazard(Canvas c, bool live)
    {
        c.Shadow(65, 72, 57, 49);
        c.Bevel(5, 8, 123, 119, 13, c.P.DimMetal);
        c.Gradient(10, 13, 118, 114, 9, Tint(c.P.Dark, 1.2f), Void);
        c.Gradient(18, 27, 110, 99, 6, live ? Hex(0x6d292f) : c.P.DimMetal, Void);
        c.Stripes(15, 20, 113, 30, live ? Amber : Tint(c.P.Mark, .8f));
        c.Stripes(15, 97, 113, 107, live ? Amber : Tint(c.P.Mark, .8f));
        for (int x = 25; x <= 103; x += 13)
        {
            c.Line(x, 35, x, 92, 3, live ? Tint(Red, .87f) : c.P.Dark);
            c.Line(x + 1.6f, 37, x + 1.6f, 90, 1, Alpha(live ? Amber : c.P.Rim, .8f));
        }
        c.Diamond(42, 64, 86, 64, 64, 42, 64, 86, live ? Red : c.P.DimMetal);
        c.Diamond(45, 64, 83, 64, 64, 45, 64, 83, Void);
        c.Line(69, 52, 59, 65, 3.5f, live ? Amber : c.P.Rim);
        c.Line(59, 65, 67, 65, 3.5f, live ? Amber : c.P.Rim);
        c.Line(67, 65, 59, 76, 3.5f, live ? Amber : c.P.Rim);
        if (live)
        {
            c.Lamp(25, 48, Red, 2.3f);
            c.Lamp(102, 81, Red, 2.3f);
        }
        c.Corners(14, 17, 114, 111);
    }

    static void DrawBattery(Canvas c)
    {
        c.Shadow(66, 99, 55, 20);
        c.Bevel(20, 25, 108, 108, 13, Hex(0xa36a32));
        c.Gradient(24, 34, 104, 100, 10, Hex(0xb98245), Hex(0x563e32));
        c.Bevel(28, 29, 100, 72, 10, c.P.Metal);
        c.Gradient(33, 33, 95, 67, 7, Hex(0x3f504d), Hex(0x1f2d33));
        c.Gradient(45, 39, 83, 63, 4, Hex(0xa6682d), Hex(0x513a2c));
        for (int x = 50; x < 81; x += 7)
            c.Gradient(x, 43, x + 4, 59, 1.2f, Hex(0xffdc96), Amber);
        for (int x = 35; x <= 89; x += 54)
            c.Bevel(x - 6, 19, x + 6, 34, 3, Hex(0xc58d51));
        c.Stripes(28, 78, 100, 89, Amber);
        c.Gradient(39, 93, 89, 101, 2, Hex(0x655046), Hex(0x302a29));
        c.Line(44, 96, 82, 96, 1, Hex(0xc0a383));
        c.Rivet(30, 96, 3);
        c.Rivet(98, 96, 3);
        c.Lamp(96, 68, Amber, 2.6f);
    }

    static void DrawSocket(Canvas c, bool live)
    {
        var signal = live ? Cyan : Amber;
        c.Shadow(65, 94, 56, 31);
        c.Bevel(9, 16, 119, 113, 12, c.P.Metal);
        c.Gradient(14, 21, 114, 107, 10, Tint(c.P.Dark, 1.22f), Void);
        c.Gradient(20, 30, 108, 100, 10, c.P.DimMetal, c.P.Dark);
        c.Round(26, 37, 102, 94, 8, Void);
        c.Outline(25, 36, 103, 95, 8, 2.1f, Alpha(signal, live ? .95f : .68f));
        c.Gradient(34, 43, 94, 86, 6, c.P.Dark, c.P.DimMetal);
        c.Line(37, 63, 90, 63, 1, c.P.Rim);
        for (int x = 40; x <= 88; x += 48)
        {
            c.Disc(x, 57, 7, Void);
            c.Disc(x, 57, 4, Tint(signal, .8f));
            c.Line(x - 2, 57, x + 2, 57, 1.2f, Void);
        }
        c.Corners(18, 25, 110, 101);
        c.Stripes(33, 22, 95, 29, signal);
        c.Lamp(18, 65, signal, 2.4f);
        c.Lamp(110, 65, signal, 2.4f);
    }

    static void DrawDoor(Canvas c, bool open)
    {
        var signal = open ? Cyan : Red;
        c.Shadow(66, 105, 62, 22);
        c.Bevel(3, 7, 125, 119, 10, c.P.Metal);
        c.Gradient(10, 26, 118, 112, 5, Tint(Void, .74f), c.P.Dark);
        c.Stripes(13, 14, 115, 24, open ? Tint(Cyan, .65f) : Amber);
        if (open)
        {
            c.Gradient(19, 28, 109, 110, 4, Void, c.P.Floor);
            c.Line(24, 39, 24, 105, 2, Alpha(Cyan, .62f));
            c.Line(104, 39, 104, 105, 2, Alpha(Cyan, .62f));
            c.Line(34, 98, 94, 98, 1.5f, Alpha(c.P.Rim, .64f));
            c.Line(39, 105, 89, 105, 1.5f, Alpha(c.P.Rim, .55f));
        }
        else
        {
            c.Bevel(19, 28, 63, 110, 4, c.P.DimMetal);
            c.Bevel(65, 28, 109, 110, 4, c.P.DimMetal);
            for (int y = 41; y < 101; y += 17)
            {
                c.Line(23, y, 60, y, 2, Void);
                c.Line(68, y, 105, y, 2, Void);
                c.Line(23, y + 2, 60, y + 2, 1, Alpha(c.P.Rim, .48f));
                c.Line(68, y + 2, 105, y + 2, 1, Alpha(c.P.Rim, .48f));
            }
            c.Box(55, 61, 73, 76, Void);
            c.Round(59, 64, 69, 72, 2, Tint(Red, .75f));
        }
        c.Gradient(11, 27, 18, 112, 1.6f, c.P.Rim, c.P.DimMetal);
        c.Gradient(110, 27, 117, 112, 1.6f, c.P.Rim, c.P.DimMetal);
        c.Lamp(16, 31, signal, 2.6f);
        c.Lamp(112, 31, signal, 2.6f);
    }

    static void DrawSwitch(Canvas c, bool on)
    {
        var signal = on ? Cyan : Amber;
        c.Shadow(67, 98, 46, 24);
        c.Bevel(27, 20, 101, 109, 10, c.P.Metal);
        c.Gradient(33, 29, 95, 92, 7, c.P.Dark, Void);
        c.Outline(36, 32, 92, 84, 7, 1.3f, Alpha(c.P.Rim, .75f));
        c.Round(53, 39, 75, 76, 5, c.P.DimMetal);
        int end = on ? 44 : 72;
        c.Line(64, 58, 64, end, 11, Void);
        c.Line(63, 57, 63, end, 5.3f, c.P.Rim);
        c.Gradient(49, end - 4, 79, end + 5, 4, signal, Tint(signal, .5f));
        c.Lamp(45, 45, on ? Cyan : Tint(c.P.Mark, .65f), 2.4f);
        c.Lamp(45, 70, on ? Tint(c.P.Mark, .65f) : Amber, 2.4f);
        c.Stripes(43, 92, 85, 99, signal);
        c.Rivet(35, 27, 2.6f);
        c.Rivet(93, 27, 2.6f);
    }

    static void DrawFuse(Canvas c, bool conducting)
    {
        var signal = conducting ? Cyan : Red;
        c.Shadow(65, 94, 51, 26);
        c.Bevel(17, 30, 111, 100, 11, c.P.Metal);
        c.Gradient(24, 39, 104, 91, 8, c.P.Dark, Void);
        c.Line(28, 64, 47, 64, 5, c.P.Rim);
        c.Line(80, 64, 100, 64, 5, c.P.Rim);
        c.Round(41, 51, 87, 77, 5, Tint(c.P.DimMetal, .65f));
        c.Gradient(46, 54, 82, 74, 4, c.P.LightFloor, c.P.Dark);
        if (conducting) c.Line(46, 64, 82, 64, 3.1f, signal);
        else
        {
            c.Line(46, 64, 58, 64, 3, signal);
            c.Line(58, 64, 61, 58, 3, signal);
            c.Line(69, 70, 72, 64, 3, signal);
            c.Line(72, 64, 82, 64, 3, signal);
        }
        c.Line(48, 56, 78, 56, 1.4f, Alpha(WhiteMetal, .7f));
        c.Lamp(64, 83, signal, 2.2f);
        c.Corners(26, 38, 102, 92);
    }

    static readonly Color32 WhiteMetal = Hex(0xb2c2c5);

    static void DrawTerminal(Canvas c)
    {
        c.Shadow(66, 101, 54, 20);
        c.Bevel(20, 19, 108, 109, 12, c.P.Metal);
        c.Bevel(26, 24, 102, 72, 7, c.P.DimMetal);
        c.Gradient(31, 28, 97, 65, 4, Hex(0x174448), Hex(0x10282e));
        c.Outline(33, 30, 95, 63, 4, 1.2f, Alpha(Cyan, .62f));
        c.Line(38, 49, 46, 49, 1.7f, Cyan);
        c.Line(46, 49, 51, 42, 1.7f, Cyan);
        c.Line(51, 42, 56, 55, 1.7f, Cyan);
        c.Line(56, 55, 63, 41, 1.7f, Cyan);
        c.Line(63, 41, 68, 49, 1.7f, Cyan);
        c.Line(68, 49, 85, 49, 1.7f, Cyan);
        c.Line(37, 56, 88, 56, 1, Alpha(Cyan, .26f));
        c.Gradient(28, 74, 100, 97, 5, c.P.DimMetal, c.P.Dark);
        for (int y = 78; y < 93; y += 6)
        for (int x = 35; x < 80; x += 7)
            c.Round(x, y, x + 4, y + 3, .8f, c.P.Rim);
        c.Lamp(90, 86, Cyan, 3.2f);
        c.Rivet(26, 100, 3.1f);
        c.Rivet(102, 100, 3.1f);
    }

    static void DrawMachine(Canvas c, bool running)
    {
        c.Shadow(66, 94, 62, 29);
        c.Bevel(10, 15, 118, 110, 11, c.P.Metal);
        c.Gradient(16, 20, 112, 101, 8, c.P.DimMetal, c.P.Dark);
        c.Stripes(67, 29, 105, 36, running ? Cyan : c.P.Mark);
        c.Disc(46, 56, 27, Void);
        c.Disc(46, 56, 25, c.P.Rim);
        c.Disc(46, 56, 22, c.P.Dark);
        for (int index = 0; index < 4; index++)
        {
            double angle = (index + (running ? .28f : 0)) * Math.PI / 2;
            float ax = (float)Math.Cos(angle);
            float ay = (float)Math.Sin(angle);
            c.Line(46 + ax * 5, 56 + ay * 5, 46 + ax * 17 - ay * 6, 56 + ay * 17 + ax * 6,
                8, running ? Tint(Cyan, .56f) : c.P.DimMetal);
        }
        c.Disc(46, 56, 5, c.P.Rim);
        for (int y = 47; y < 77; y += 7)
        {
            c.Line(82, y, 104, y, 2.2f, Void);
            c.Line(83, y + 1.5f, 103, y + 1.5f, 1, Alpha(c.P.Rim, .65f));
        }
        c.Line(22, 90, 106, 90, 2, c.P.Rim);
        c.Lamp(96, 86, running ? Cyan : Amber, 2.4f);
        c.Corners(17, 23, 111, 102);
    }

    static void DrawExit(Canvas c, bool ready)
    {
        var signal = ready ? Cyan : c.P.Rim;
        c.Shadow(64, 90, 53, 21);
        c.Bevel(11, 16, 117, 112, 13, c.P.DimMetal);
        c.Gradient(18, 24, 110, 104, 10, c.P.Dark, Void);
        c.Outline(23, 29, 105, 99, 9, 2, Alpha(signal, ready ? .85f : .5f));
        for (int y = 48; y <= 78; y += 15)
        {
            c.Line(41, y + 10, 64, y, 4.6f, signal);
            c.Line(64, y, 87, y + 10, 4.6f, signal);
        }
        c.Stripes(28, 30, 100, 36, signal);
        c.Corners(18, 23, 110, 105);
    }

    static void DrawHub(Canvas c, bool active)
    {
        var signal = active ? Cyan : Amber;
        c.Shadow(65, 91, 56, 22);
        c.Bevel(6, 11, 122, 117, 16, c.P.Metal);
        c.Gradient(13, 18, 115, 110, 12, c.P.Dark, Void);
        c.Disc(64, 61, 32, c.P.Metal);
        c.Disc(64, 61, 27, Void);
        c.Disc(64, 61, 22, c.P.DimMetal);
        c.Disc(64, 61, 16, Void);
        for (int offset = -1; offset <= 1; offset++)
        {
            c.Line(64 + offset * 13, 20, 64 + offset * 13, 31, 2.5f, c.P.Rim);
            c.Line(64 + offset * 13, 91, 64 + offset * 13, 104, 2.5f, c.P.Rim);
        }
        c.Lamp(64, 61, signal, 6);
        c.Corners(16, 20, 112, 108);
    }

    readonly struct Palette
    {
        public readonly Color32 Dark, Floor, LightFloor, DimMetal, Metal, Rim, Mark;

        public Palette(int theme)
        {
            switch (theme)
            {
                case 1:
                    Dark = Hex(0x18262c); Floor = Hex(0x273b41); LightFloor = Hex(0x364b4f);
                    DimMetal = Hex(0x31464a); Metal = Hex(0x4e6a68); Rim = Hex(0x91a49c); Mark = Hex(0x80baa8);
                    break;
                case 2:
                    Dark = Hex(0x23242e); Floor = Hex(0x353642); LightFloor = Hex(0x47444e);
                    DimMetal = Hex(0x41424a); Metal = Hex(0x685d64); Rim = Hex(0xa7928a); Mark = Hex(0xc38d75);
                    break;
                default:
                    Dark = Hex(0x08151e); Floor = Hex(0x172d38); LightFloor = Hex(0x254250);
                    DimMetal = Hex(0x354755); Metal = Hex(0x537080); Rim = Hex(0x8da2af); Mark = Hex(0xb6946b);
                    break;
            }
        }
    }

    // Rasterizes the source shapes with subpixel edges so sprites scale cleanly.
    sealed class Canvas
    {
        public readonly Color32[] Pixels = new Color32[Size * Size];
        public readonly Palette P;

        public Canvas(Palette palette) { P = palette; }

        public void Box(float x0, float y0, float x1, float y1, Color32 c) => Round(x0, y0, x1, y1, 0, c);
        public void Round(float x0, float y0, float x1, float y1, float radius, Color32 c) =>
            Gradient(x0, y0, x1, y1, radius, c, c);

        public void Gradient(float x0, float y0, float x1, float y1, float radius, Color32 top, Color32 bottom, float contrast = 1)
        {
            for (int y = Min(y0); y < Max(y1); y++)
            {
                float t = (y + .5f - y0) / (y1 - y0);
                var row = Mix(top, bottom, Clamp(t * contrast));
                for (int x = Min(x0); x < Max(x1); x++)
                    Put(x, y, row, RoundCover(x + .5f, y + .5f, x0, y0, x1, y1, radius));
            }
        }

        public void Outline(float x0, float y0, float x1, float y1, float radius, float width, Color32 c)
        {
            for (int y = Min(y0); y < Max(y1); y++)
            for (int x = Min(x0); x < Max(x1); x++)
            {
                float px = x + .5f;
                float py = y + .5f;
                float outer = RoundCover(px, py, x0, y0, x1, y1, radius);
                float inner = RoundCover(px, py, x0 + width, y0 + width, x1 - width, y1 - width, Math.Max(0, radius - width));
                Put(x, y, c, outer - inner);
            }
        }

        public void Line(float ax, float ay, float bx, float by, float width, Color32 c)
        {
            float dx = bx - ax, dy = by - ay, rr = dx * dx + dy * dy;
            float pad = width * .5f + 1;
            for (int y = Min(Math.Min(ay, by) - pad); y < Max(Math.Max(ay, by) + pad); y++)
            for (int x = Min(Math.Min(ax, bx) - pad); x < Max(Math.Max(ax, bx) + pad); x++)
            {
                float px = x + .5f - ax, py = y + .5f - ay;
                float t = rr == 0 ? 0 : Clamp((px * dx + py * dy) / rr);
                float ex = px - t * dx, ey = py - t * dy;
                Put(x, y, c, Clamp(pad - .5f - (float)Math.Sqrt(ex * ex + ey * ey)));
            }
        }

        public void Disc(float cx, float cy, float radius, Color32 c)
        {
            for (int y = Min(cy - radius); y < Max(cy + radius); y++)
            for (int x = Min(cx - radius); x < Max(cx + radius); x++)
            {
                float dx = x + .5f - cx, dy = y + .5f - cy;
                Put(x, y, c, Clamp(radius + .5f - (float)Math.Sqrt(dx * dx + dy * dy)));
            }
        }

        public void Diamond(float lx, float ly, float rx, float ry, float tx, float ty, float bx, float by, Color32 c)
        {
            for (int y = Min(ty); y < Max(by); y++)
            {
                float py = y + .5f;
                float left = py < ly ? tx + (lx - tx) * (py - ty) / (ly - ty) : lx + (bx - lx) * (py - ly) / (by - ly);
                float right = py < ry ? tx + (rx - tx) * (py - ty) / (ry - ty) : rx + (bx - rx) * (py - ry) / (by - ry);
                for (int x = Min(left); x < Max(right); x++)
                    Put(x, y, c, Clamp(Math.Min(x + 1 - left, right - x)));
            }
        }

        // Five-pointed star, point up, filled with 4x4 supersampling.
        public void Star(float cx, float cy, float outer, float inner, Color32 c)
        {
            var xs = new float[10];
            var ys = new float[10];
            for (int i = 0; i < 10; i++)
            {
                double angle = -Math.PI / 2 + i * Math.PI / 5;
                float r = i % 2 == 0 ? outer : inner;
                xs[i] = cx + r * (float)Math.Cos(angle);
                ys[i] = cy + r * (float)Math.Sin(angle);
            }
            for (int y = Min(cy - outer); y < Max(cy + outer); y++)
            for (int x = Min(cx - outer); x < Max(cx + outer); x++)
            {
                int hits = 0;
                for (int sy = 0; sy < 4; sy++)
                for (int sx = 0; sx < 4; sx++)
                    if (Inside(xs, ys, x + (sx + .5f) / 4, y + (sy + .5f) / 4)) hits++;
                Put(x, y, c, hits / 16f);
            }
        }

        static bool Inside(float[] xs, float[] ys, float px, float py)
        {
            bool inside = false;
            for (int i = 0, j = xs.Length - 1; i < xs.Length; j = i++)
                if ((ys[i] > py) != (ys[j] > py) &&
                    px < (xs[j] - xs[i]) * (py - ys[i]) / (ys[j] - ys[i]) + xs[i])
                    inside = !inside;
            return inside;
        }

        public void Shadow(float cx, float cy, float rx, float ry)
        {
            var ink = Hex(0x061116);
            for (int y = Min(cy - ry); y < Max(cy + ry); y++)
            for (int x = Min(cx - rx); x < Max(cx + rx); x++)
            {
                float dx = (x + .5f - cx) / rx, dy = (y + .5f - cy) / ry;
                float falloff = Clamp(1 - dx * dx - dy * dy);
                Put(x, y, ink, .72f * falloff * falloff);
            }
        }

        public void Stripes(int x0, int y0, int x1, int y1, Color32 marking)
        {
            for (int y = Min(y0); y < Max(y1); y++)
            for (int x = Min(x0); x < Max(x1); x++)
            {
                var color = (x + y) % 15 < 7 ? marking : Tint(Void, 1.1f);
                Put(x, y, color, y == y0 ? .72f : .94f);
            }
        }

        public void Bevel(float x0, float y0, float x1, float y1, float radius, Color32 metal)
        {
            Round(x0, y0, x1, y1, radius, Void);
            Gradient(x0 + 2, y0 + 1, x1 - 2, y1 - 2, radius - 1,
                Tint(metal, 1.48f), Tint(metal, .45f));
            Gradient(x0 + 4, y0 + 4, x1 - 4, y1 - 5, Math.Max(1, radius - 3),
                Tint(metal, .91f), Tint(metal, .61f));
        }

        public void Lamp(float x, float y, Color32 light, float radius)
        {
            Disc(x, y, radius * 2.9f, Alpha(light, .09f));
            Disc(x, y, radius * 2, Alpha(light, .15f));
            Disc(x, y, radius + .85f, Void);
            Disc(x, y, radius, light);
            Disc(x - radius * .15f, y - radius * .17f, radius * .44f, Mix(light, WhiteMetal, .54f));
        }

        public void Rivet(float x, float y, float r)
        {
            Disc(x, y, r, Void);
            Disc(x - .22f, y - .25f, r * .72f, P.Rim);
            Line(x - r * .34f, y + r * .25f, x + r * .35f, y - r * .22f, .75f, Void);
        }

        public void Corners(float x0, float y0, float x1, float y1)
        {
            Rivet(x0, y0, 2.7f);
            Rivet(x1, y0, 2.7f);
            Rivet(x0, y1, 2.7f);
            Rivet(x1, y1, 2.7f);
        }

        public void Grit(int x0, int y0, int x1, int y1, int seed, float variation)
        {
            for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                uint n = unchecked((uint)(x + y * 131 + seed * 977) * 0x9e3779b9u);
                n ^= n >> 16;
                n *= 0x85ebca6bu;
                float v = ((n >> 24) / 255f - .5f) * variation + (y % 4 == 0 ? .7f : 0);
                int offset = (Size - 1 - y) * Size + x;
                var color = Pixels[offset];
                Pixels[offset] = new Color32(Byte(color.r + v), Byte(color.g + v), Byte(color.b + v), color.a);
            }
        }

        void Put(int x, int y, Color32 color, float coverage)
        {
            float source = coverage * color.a / 255f;
            if (source <= 0) return;
            int offset = (Size - 1 - y) * Size + x;
            var previous = Pixels[offset];
            float old = (1 - source) * previous.a / 255f;
            float alpha = source + old;
            Pixels[offset] = new Color32(Byte((color.r * source + previous.r * old) / alpha),
                Byte((color.g * source + previous.g * old) / alpha),
                Byte((color.b * source + previous.b * old) / alpha), Byte(alpha * 255));
        }
    }

    static float RoundCover(float x, float y, float x0, float y0, float x1, float y1, float radius)
    {
        float dx = Math.Abs(x - .5f * (x0 + x1)) - (.5f * (x1 - x0) - radius);
        float dy = Math.Abs(y - .5f * (y0 + y1)) - (.5f * (y1 - y0) - radius);
        float px = Math.Max(0, dx), py = Math.Max(0, dy);
        float distance = (float)Math.Sqrt(px * px + py * py) + Math.Min(0, Math.Max(dx, dy)) - radius;
        return Clamp(.5f - distance);
    }

    static int Min(float value) => Math.Max(0, (int)Math.Floor(value - .5f));
    static int Max(float value) => Math.Min(Size, (int)Math.Ceiling(value + .5f));
    static Color32 Mix(Color32 a, Color32 b, float t) =>
        new Color32(Byte(a.r + (b.r - a.r) * t), Byte(a.g + (b.g - a.g) * t),
            Byte(a.b + (b.b - a.b) * t), Byte(a.a + (b.a - a.a) * t));
    static Color32 Alpha(Color32 c, float alpha) => new Color32(c.r, c.g, c.b, Byte(c.a * alpha));
    static Color32 Tint(Color32 c, float value) =>
        new Color32(Byte(c.r * value), Byte(c.g * value), Byte(c.b * value), c.a);
    static Color32 Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)((rgb >> 8) & 255), (byte)(rgb & 255), 255);
    static float Clamp(float value) => Math.Max(0, Math.Min(1, value));
    static byte Byte(float value) => (byte)Math.Max(0, Math.Min(255, value + .5f));
}
