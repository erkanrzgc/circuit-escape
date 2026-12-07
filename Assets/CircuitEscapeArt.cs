using UnityEngine;

public sealed partial class CircuitEscape
{
    Sprite Art(string kind)
    {
        if (art.TryGetValue(kind, out var existing)) return existing;
        var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        texture.SetPixels32(new Color32[64 * 64]);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        bool active = kind.EndsWith("-on");
        Color steel = new Color32(55, 76, 92, 255);
        Color dark = new Color32(22, 34, 46, 255);
        Color red = new Color32(255, 91, 107, 255);
        void Rect(int x, int y, int width, int height, Color color)
        {
            for (int j = y; j < y + height; j++)
            for (int i = x; i < x + width; i++)
                texture.SetPixel(i, j, color);
        }
        void Bolt(int x, int y)
        {
            Rect(x, y, 4, 4, Ink);
            Rect(x, y + 2, 4, 2, steel);
        }
        void Chamfer(int x, int y, int width, int height, int cut, Color color)
        {
            for (int row = 0; row < height; row++)
            {
                int inset = Mathf.Max(0, cut - Mathf.Min(row, height - 1 - row));
                Rect(x + inset, y + row, width - 2 * inset, 1, color);
            }
        }
        switch (kind)
        {
            case "wall":
                Rect(0, 0, 64, 64, Ink);
                Rect(1, 3, 62, 59, steel);
                Rect(3, 7, 58, 51, dark);
                Rect(6, 48, 52, 6, steel);
                Rect(8, 39, 48, 2, steel);
                Rect(8, 34, 48, 2, steel);
                Rect(8, 29, 48, 2, steel);
                Bolt(7, 12); Bolt(53, 12);
                break;
            case "floor":
            case "floor-alt":
                Rect(0, 0, 64, 64, Ink);
                Rect(1, 1, 62, 62, kind == "floor" ? dark : new Color32(25, 39, 51, 255));
                Rect(4, 59, 56, 1, steel);
                Rect(4, 4, 2, 2, steel);
                break;
            case "robot":
                Color shell = new Color32(35, 145, 144, 255);
                Color rim = new Color32(114, 191, 190, 255);
                Color glass = new Color32(17, 66, 79, 255);
                Chamfer(5, 5, 54, 49, 10, new Color32(4, 11, 16, 160));
                Chamfer(7, 10, 15, 36, 5, Ink);
                Chamfer(42, 10, 15, 36, 5, Ink);
                Chamfer(9, 12, 11, 32, 4, steel);
                Chamfer(44, 12, 11, 32, 4, steel);
                for (int y = 16; y <= 40; y += 5)
                { Rect(10, y, 9, 2, dark); Rect(45, y, 9, 2, dark); }
                Chamfer(15, 12, 34, 40, 8, Ink);
                Chamfer(17, 14, 30, 37, 7, shell);
                Chamfer(19, 17, 26, 30, 6, rim);
                Chamfer(20, 21, 24, 28, 5, shell);
                Chamfer(21, 28, 22, 16, 4, Ink);
                Chamfer(23, 30, 18, 12, 3, glass);
                Rect(25, 36, 5, 3, Mint); Rect(34, 36, 5, 3, Mint);
                Rect(25, 33, 14, 1, new Color32(44, 162, 159, 255));
                Rect(24, 22, 16, 3, dark);
                Rect(30, 22, 4, 3, Amber);
                Rect(36, 49, 3, 8, steel);
                Rect(34, 55, 7, 4, Amber);
                Rect(18, 26, 2, 5, White);
                Rect(44, 26, 2, 5, White);
                break;
            case "battery":
                Rect(10, 8, 44, 45, Ink);
                Rect(12, 12, 40, 39, steel);
                Rect(17, 16, 30, 29, Amber);
                Rect(23, 51, 7, 4, Amber); Rect(35, 51, 7, 4, Amber);
                Rect(27, 20, 10, 21, Ink);
                Rect(22, 27, 20, 7, Ink);
                break;
            case "plate":
            case "plate-on":
                Rect(6, 6, 52, 52, steel);
                Rect(9, 9, 46, 46, Ink);
                Rect(12, 12, 40, 40, active ? Mint : Amber);
                Rect(15, 15, 34, 34, dark);
                Rect(21, 30, 22, 4, active ? Mint : steel);
                Rect(30, 21, 4, 22, active ? Mint : steel);
                break;
            case "switch":
            case "switch-on":
                Rect(15, 10, 34, 44, steel);
                Rect(19, 14, 26, 36, Ink);
                Rect(28, 21, 8, 22, steel);
                Rect(23, active ? 34 : 20, 18, 9, active ? Mint : Amber);
                break;
            case "door":
            case "door-on":
                Rect(4, 3, 56, 58, Ink);
                Rect(7, 6, 50, 52, steel);
                Rect(11, 9, 42, 40, dark);
                if (!active)
                {
                    Rect(13, 11, 17, 36, steel); Rect(34, 11, 17, 36, steel);
                    for (int y = 17; y < 44; y += 7) Rect(14, y, 36, 2, dark);
                }
                else { Rect(13, 11, 7, 36, steel); Rect(44, 11, 7, 36, steel); }
                Rect(22, 52, 20, 4, active ? Mint : red);
                break;
            case "exit":
            case "exit-on":
                Rect(10, 10, 44, 44, Ink);
                Color arrow = active ? Mint : steel;
                Rect(18, 15, 28, 3, arrow);
                Rect(29, 21, 6, 23, arrow);
                for (int i = 0; i < 12; i++) Rect(21 + i / 2, 34 + i, 22 - 2 * (i / 2), 1, arrow);
                break;
            default:
                Rect(5, 5, 54, 54, Ink);
                Rect(8, 8, 48, 48, new Color32(89, 30, 48, 255));
                for (int i = 15; i < 48; i += 2)
                { Rect(i, i, 4, 4, red); Rect(62 - i, i, 4, 4, red); }
                break;
        }
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64);
        art[kind] = sprite;
        return sprite;
    }
}
