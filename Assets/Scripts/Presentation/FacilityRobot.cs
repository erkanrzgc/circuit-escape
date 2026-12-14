using System.Collections.Generic;
using UnityEngine;

/// <summary>Original articulated two-dimensional maintenance robot.</summary>
[DisallowMultipleComponent]
public sealed class FacilityRobot : MonoBehaviour
{
    private const int FrameCount = 8;
    private const int ActionCount = 5;
    private const float PixelsPerUnit = 110f;
    private static readonly Dictionary<int, Sprite> Frames = new Dictionary<int, Sprite>();

    private static readonly Color32 Outline = new Color32(10, 19, 27, 255);
    private static readonly Color32 Shadow = new Color32(18, 30, 40, 255);
    private static readonly Color32 Steel = new Color32(66, 86, 99, 255);
    private static readonly Color32 Silver = new Color32(143, 159, 161, 255);
    private static readonly Color32 Porcelain = new Color32(212, 218, 197, 255);
    private static readonly Color32 Ivory = new Color32(242, 243, 220, 255);
    private static readonly Color32 Jade = new Color32(25, 112, 111, 255);
    private static readonly Color32 Teal = new Color32(47, 174, 156, 255);
    private static readonly Color32 Mint = new Color32(138, 255, 229, 255);
    private static readonly Color32 Amber = new Color32(250, 174, 72, 255);

    public SpriteRenderer Renderer { get; private set; }
    public static Sprite Portrait => Frame(0, 0, 0);

    public static FacilityRobot Create(Transform parent)
    {
        var root = new GameObject("Rook · maintenance robot");
        root.transform.SetParent(parent, false);
        var robot = root.AddComponent<FacilityRobot>();
        robot.Renderer = root.AddComponent<SpriteRenderer>();
        robot.Renderer.sortingOrder = 30;
        robot.Pose(Vector2Int.down, -1, false);
        return robot;
    }

    /// <param name="direction">Facing in grid coordinates with positive Y down the screen.</param>
    /// <param name="phase">A normalized walk cycle, or a negative value for idle.</param>
    public void Pose(Vector2Int direction, float phase, bool pushing, bool operating = false, bool overloaded = false)
    {
        int facing = direction.x > 0 ? 1 : direction.x < 0 ? 3 : direction.y < 0 ? 2 : 0;
        int action = overloaded ? 4 : operating ? 3 : pushing ? 2 : phase >= 0 ? 1 : 0;
        int frame = phase < 0 || action == 0 ? 0 : Mathf.FloorToInt(Mathf.Repeat(phase, 1f) * FrameCount);
        var sprite = Frame(facing, action, frame);
        if (Renderer.sprite != sprite) Renderer.sprite = sprite;
    }

    private static Sprite Frame(int facing, int action, int frame)
    {
        int key = (facing * ActionCount + action) * FrameCount + frame;
        if (Frames.TryGetValue(key, out Sprite existing)) return existing;

        var paint = new RobotCanvas();
        float side = facing == 1 || facing == 3 ? 1f : 0f;
        float front = facing == 2 ? -1f : 1f;
        float bodyWidth = side == 0 ? 1f : .70f;
        float stride = action == 1 || action == 2 ? Mathf.Sin(frame * Mathf.PI * 2f / FrameCount) : 0f;
        float toolMotion = action == 3 ? Mathf.Sin(frame * Mathf.PI / (FrameCount - 1)) : 0f;
        float bob = Mathf.Abs(stride) * 3f;
        if (action == 4) bob -= 4f + frame % 2 * 2f;
        float lean = action == 4 ? 3f * (frame % 2 == 0 ? 1 : -1) : side * (action >= 2 ? 11f : 3f);
        bool back = facing == 2;

        paint.Oval(0, 1, 57, 12, new Color32(3, 8, 12, 72));
        paint.Oval(0, 2, 42, 7, new Color32(2, 6, 10, 80));

        Vector2 Hip(float hand) => V(hand * (side == 0 ? 18 : 10) + lean * .40f, 61 + bob);
        Vector2 Shoulder(float hand) => V(hand * (side == 0 ? 32 : 21) - side * 7f * hand + lean, 113 + bob - hand * side * 4f);
        Vector2 Foot(float hand)
        {
            float step = stride * hand;
            return V(hand * (side == 0 ? 23 : 16) + side * (4f + step * 12f), 11 + (side == 0 ? front * step * 7f : step * 4f - hand * 3f));
        }

        // The rear arm passes behind the chest when facing sideways.
        if (side != 0) Arm(paint, Shoulder(side), side, side, front, stride, action, toolMotion, true);
        float firstFoot = side == 0 ? (front * stride > 0 ? 1 : -1) : side;
        Leg(paint, Hip(firstFoot), Foot(firstFoot), side, firstFoot, front);
        Leg(paint, Hip(-firstFoot), Foot(-firstFoot), side, -firstFoot, front);

        Vector2 pelvis = V(lean * .45f, 65 + bob);
        paint.Bevel(pelvis.x, pelvis.y, 26 * bodyWidth, 11, 6, Outline, Shadow, Steel);
        paint.Bevel(pelvis.x, pelvis.y - 1, 17 * bodyWidth, 6, 3, Steel, Shadow, Silver);
        paint.Oval(pelvis.x + 2f * side, pelvis.y - 1, 2.5f, 2f, Amber);

        Chassis(paint, lean, 98 + bob, bodyWidth, side, back);
        Head(paint, lean + side * 7f, 144 + bob, side, back);

        if (side == 0) Arm(paint, Shoulder(1), 1, side, front, stride, action, toolMotion, false);
        Arm(paint, Shoulder(side == 0 ? -1 : -side), side == 0 ? -1 : -side, side, front, stride, action, toolMotion, false);
        if (action == 4) DrawArcs(paint, frame);

        Sprite sprite = paint.Finish(PixelsPerUnit, facing == 3);
        sprite.name = $"rook-{facing}-{action}-{frame}";
        Frames.Add(key, sprite);
        return sprite;
    }

    private static Vector2 V(float x, float y) => new Vector2(x, y);

    private static void Leg(RobotCanvas p, Vector2 hip, Vector2 foot, float side, float hand, float front)
    {
        Vector2 knee = Vector2.Lerp(hip, foot, .48f) + V(side * 7f + hand * 2f, front * 2f);
        p.Shaft(hip, knee, 10f, Outline, Shadow);
        p.Shaft(hip, knee, 6.5f, Steel, Silver);
        p.Pin(knee, 9f);
        p.Shaft(knee, foot + V(0, 4), 10f, Outline, Shadow);
        p.Shaft(knee + V(0, -3), foot + V(0, 7), 7.5f, Silver, Porcelain);
        p.Shaft(knee + V(-3, -5), foot + V(-3, 8), 1.5f, Ivory, Ivory);
        p.Shaft(knee + V(side * 3, -10), foot + V(side * 3, 9), 1.6f, Jade, Teal);
        p.Pin(knee + V(2f * side, 0), 5.6f);
        if (front > 0)
            p.Bevel(knee.x, knee.y + 1, 5.5f, 4f, 2f, Outline, Jade, Teal);

        Vector2 shoe = foot + V(side * 5f, -2);
        p.Bevel(shoe.x, shoe.y, side == 0 ? 11 : 14, 7, 4, Outline, Shadow, Steel);
        p.Bevel(shoe.x + side * 4, shoe.y + 3, 9, 4, 3, Steel, Silver, Porcelain);
        for (int i = -1; i <= 1; i++)
            p.Shaft(shoe + V(4 * i, -3), shoe + V(4 * i + 1, -1), .8f, Steel, Silver);
    }

    private static void Arm(RobotCanvas p, Vector2 shoulder, float hand, float side, float front, float stride, int action, float toolMotion, bool far)
    {
        float swing = stride * hand;
        bool workingArm = action == 3 && !far && (side != 0 || hand < 0);
        float reach = action == 2 ? 22f : workingArm ? 12f + 16f * toolMotion : swing * 10f;
        float rise = action == 4 ? 28f : action == 2 ? 23f : workingArm ? 11f + 16f * toolMotion : 0f;
        float brightness = far ? .73f : 1f;
        Vector2 elbow = shoulder + V(hand * (side == 0 ? 9 : 5) + side * reach * .45f + (action == 4 ? hand * 7f : 0f), -24 + rise * .26f + (side == 0 ? front * swing * 3f : 0));
        Vector2 wrist = elbow + V(hand * 3f + side * reach * .75f, -23 + rise + (side == 0 ? front * swing * 9f : 0));
        p.Shaft(shoulder, elbow, 10, Outline, Shadow);
        p.Shaft(shoulder, elbow, 7, Tone(Steel, brightness), Tone(Silver, brightness));
        p.Pin(elbow, 8);
        p.Shaft(elbow, wrist, 10, Outline, Shadow);
        p.Shaft(elbow + V(0, -1), wrist + V(0, 1), 7.5f, Tone(Silver, brightness), Tone(Porcelain, brightness));
        p.Shaft(elbow + V(-3, -5), wrist + V(-3, 4), 1.3f, Tone(Ivory, brightness), Tone(Ivory, brightness));
        p.Bevel(elbow.x * .42f + wrist.x * .58f, elbow.y * .42f + wrist.y * .58f, 4, 4, 2, Outline, Shadow, hand < 0 ? Mint : Amber);
        p.Bevel(shoulder.x, shoulder.y, 12, 12, 5, Outline, Tone(Silver, brightness), Tone(Porcelain, brightness));
        p.Shaft(shoulder + V(-5, 6), shoulder + V(5, 7), 1, Tone(Ivory, brightness), Tone(Ivory, brightness));
        p.Oval(shoulder.x + hand * 4, shoulder.y - 3, 2, 2, Steel);
        p.Pin(wrist, 5.8f);

        Vector2 forward = (wrist - elbow).normalized;
        Vector2 width = new Vector2(-forward.y, forward.x);
        for (int i = -1; i <= 1; i++)
        {
            Vector2 knuckle = wrist + forward * 4 + width * (i * 3.5f);
            Vector2 tip = wrist + forward * (i == 0 ? 10 : 8) + width * (i * 4.5f);
            p.Shaft(knuckle, tip, 2.5f, Outline, Shadow);
            p.Shaft(knuckle, tip, 1.1f, Steel, Silver);
        }
    }

    private static void DrawArcs(RobotCanvas p, int frame)
    {
        float pulse = frame % 2 == 0 ? 1f : -1f;
        Vector2 a = V(-57, 56 + pulse * 6);
        Vector2 b = V(-48, 75 + pulse * 4);
        Vector2 c = V(-59, 77 + pulse * 4);
        Vector2 d = V(-45, 99 + pulse * 8);
        p.Shaft(a, b, 3.4f, Jade, Teal);
        p.Shaft(b, c, 3.4f, Jade, Teal);
        p.Shaft(c, d, 3.4f, Jade, Teal);
        p.Shaft(a, b, 1.2f, Mint, Ivory);
        p.Shaft(b, c, 1.2f, Mint, Ivory);
        p.Shaft(c, d, 1.2f, Mint, Ivory);
        p.Shaft(V(48, 132 - pulse * 7), V(56, 143 - pulse * 7), 1.3f, Amber, Ivory);
        p.Oval(61, 128 + pulse * 9, 2, 2, Mint);
    }

    private static void Chassis(RobotCanvas p, float x, float y, float w, float side, bool back)
    {
        Vector2 At(float dx, float dy) => V(x + w * dx, y + dy);
        p.Poly(Outline, Shadow, At(-32, 20), At(-24, 26), At(23, 26), At(33, 18), At(29, -18), At(17, -28), At(-19, -27), At(-30, -17));
        p.Poly(Steel, Porcelain, At(-30, 17), At(-23, 23), At(22, 23), At(30, 17), At(25, -14), At(15, -23), At(-17, -23), At(-26, -15));
        p.Poly(Silver, Ivory, At(-27, 17), At(-21, 21), At(22, 21), At(26, 16), At(23, -1), At(-24, -1));
        p.Shaft(At(-19, 22), At(20, 22), 1, Ivory, Ivory);
        p.Shaft(At(-27, 14), At(-24, -10), 1.25f, Ivory, Ivory);
        p.Poly(Outline, Shadow, At(-18, -5), At(18, -5), At(16, -16), At(10, -19), At(-11, -19), At(-16, -15));
        for (int i = 0; i < 4; i++) p.Shaft(At(-11 + 7 * i, -10), At(-10 + 7 * i, -15), 1.2f, Steel, Silver);

        if (back)
        {
            p.Bevel(x, y + 6, 22 * w, 13, 4, Outline, Shadow, Steel);
            p.Bevel(x, y + 8, 13 * w, 8, 3, Steel, Jade, Teal);
            for (int i = -1; i <= 1; i++) p.Shaft(At(-9, 8 + i * 4), At(9, 8 + i * 4), 1, Shadow, Steel);
            p.Oval(x + 16, y - 1, 2, 2, Amber);
        }
        else
        {
            float label = x + side * 6;
            p.Bevel(label, y + 9, 14 * w, 8, 3, Shadow, Jade, Teal);
            p.Shaft(V(label - 7, y + 8), V(label - 1, y + 8), 1, Mint, Mint);
            p.Shaft(V(label + 1, y + 8), V(label + 5, y + 8), 1, Mint, Mint);
            p.Oval(label + 8, y + 9, 1.8f, 1.8f, Amber);
        }
        p.Pin(At(-22, 9), 3);
        p.Pin(At(22, 9), 3);
    }

    private static void Head(RobotCanvas p, float x, float y, float side, bool back)
    {
        float w = side == 0 ? 1 : .89f;
        p.Bevel(x - side * 3, y - 24, 14, 5, 3, Outline, Shadow, Steel);
        p.Shaft(V(x - 12, y + 4), V(x - 21, y + 23), 3.1f, Outline, Shadow);
        p.Shaft(V(x - 14, y + 8), V(x - 21, y + 23), 1.2f, Steel, Silver);
        p.Oval(x - 21, y + 23, 3.2f, 3.2f, Amber);
        p.Oval(x - 21.4f, y + 23.8f, 1.2f, 1.2f, Ivory);
        p.Bevel(x, y, 23 * w, 20, 9, Outline, Shadow, Steel);
        p.Bevel(x, y + 2, 20 * w, 16, 7, Steel, Silver, Porcelain);
        p.Bevel(x + side * 2, y + 9, 14.5f * w, 5, 3, Porcelain, Porcelain, Ivory);
        p.Shaft(V(x - 10, y + 16), V(x + 8, y + 17), .8f, Ivory, Ivory);
        p.Shaft(V(x + 4, y + 6), V(x + 10, y + 6), .8f, Silver, Silver);
        p.Pin(V(x - side * 14, y - 2), side == 0 ? 3.3f : 7.2f);

        float visor = x + side * 8;
        if (back)
        {
            p.Bevel(x, y - 3, 15, 8, 3, Outline, Shadow, Steel);
            p.Shaft(V(x - 9, y), V(x + 9, y), 1, Silver, Silver);
            p.Shaft(V(x - 7, y - 4), V(x + 7, y - 4), 1, Jade, Teal);
            p.Oval(x + 12, y + 3, 1.5f, 1.5f, Amber);
        }
        else
        {
            float vw = side == 0 ? 17 : 10;
            p.Bevel(visor, y - 4, vw, 10, 4, Outline, Shadow, Outline);
            p.Bevel(visor, y - 4, vw - 2, 7.5f, 3, Outline, Shadow, Jade);
            p.Shaft(V(visor - vw + 5, y - 9), V(visor + vw - 5, y - 9), .8f, Teal, Teal);
            if (side == 0)
            {
                p.Bevel(visor - 6, y - 3, 3.4f, 2.7f, 1.1f, Jade, Teal, Mint);
                p.Bevel(visor + 6, y - 3, 3.4f, 2.7f, 1.1f, Jade, Teal, Mint);
            }
            else p.Bevel(visor + side * 2, y - 3, 3.1f, 2.7f, 1.1f, Jade, Teal, Mint);
        }
    }

    private static Color32 Tone(Color32 c, float scale) => new Color32((byte)(c.r * scale), (byte)(c.g * scale), (byte)(c.b * scale), c.a);

    // Rasterizes the small vector drawing at the asset resolution. Each pose
    // is baked once and reused by the SpriteRenderer.
    private sealed class RobotCanvas
    {
        private const int Width = 178;
        private const int Height = 190;
        private const int PivotX = Width / 2;
        private const int PivotY = 15;
        private readonly Color32[] pixels = new Color32[Width * Height];

        public Sprite Finish(float ppu, bool mirror)
        {
            if (mirror)
            {
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width / 2; x++)
                {
                    int left = y * Width + x;
                    int right = y * Width + Width - 1 - x;
                    Color32 pixel = pixels[left];
                    pixels[left] = pixels[right];
                    pixels[right] = pixel;
                }
            }
            var image = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            image.SetPixels32(pixels);
            image.filterMode = FilterMode.Bilinear;
            image.wrapMode = TextureWrapMode.Clamp;
            image.Apply(false, true);
            return Sprite.Create(image, new Rect(0, 0, Width, Height), V(PivotX / (float)Width, PivotY / (float)Height), ppu, 0, SpriteMeshType.FullRect);
        }

        public void Pin(Vector2 center, float radius)
        {
            Oval(center.x, center.y, radius, radius, Outline);
            Oval(center.x, center.y, radius - 1, radius - 1, Steel);
            if (radius < 3.5f) return;
            Oval(center.x - .6f, center.y + 1, radius * .62f, radius * .62f, Silver);
            Oval(center.x, center.y, radius * .34f, radius * .34f, Shadow);
        }

        public void Bevel(float x, float y, float hw, float hh, float cut, Color32 low, Color32 middle, Color32 high)
        {
            cut = Mathf.Min(cut, Mathf.Min(hw, hh));
            Poly(low, middle, V(x - hw, y - hh + cut), V(x - hw + cut, y - hh), V(x + hw - cut, y - hh), V(x + hw, y - hh + cut), V(x + hw, y + hh - cut), V(x + hw - cut, y + hh), V(x - hw + cut, y + hh), V(x - hw, y + hh - cut));
            if (hw > 2 && hh > 2)
            {
                float inset = Mathf.Min(1.2f, hh * .4f);
                Shaft(V(x - hw + cut, y + hh - inset), V(x + hw - cut, y + hh - inset), .9f, high, high);
            }
        }

        public void Shaft(Vector2 start, Vector2 end, float radius, Color32 low, Color32 high)
        {
            Vector2 delta = end - start;
            if (delta.sqrMagnitude < .0001f)
            {
                Oval(start.x, start.y, radius, radius, high);
                return;
            }
            Vector2 offset = V(-delta.y, delta.x).normalized * radius;
            Poly(low, high, start - offset, end - offset, end + offset, start + offset);
            Oval(start.x, start.y, radius, radius, low);
            Oval(end.x, end.y, radius, radius, high);
        }

        public void Oval(float cx, float cy, float rx, float ry, Color32 color)
        {
            float edge = Mathf.Min(rx, ry);
            for (int y = Mathf.FloorToInt(cy - ry - 1); y <= Mathf.CeilToInt(cy + ry + 1); y++)
            for (int x = Mathf.FloorToInt(cx - rx - 1); x <= Mathf.CeilToInt(cx + rx + 1); x++)
            {
                float dx = (x + .5f - cx) / rx;
                float dy = (y + .5f - cy) / ry;
                float coverage = .5f + (1 - Mathf.Sqrt(dx * dx + dy * dy)) * edge;
                if (coverage > 0) Blend(x, y, color, coverage);
            }
        }

        public void Poly(Color32 low, Color32 high, params Vector2[] vertices)
        {
            float minX = vertices[0].x, maxX = minX, minY = vertices[0].y, maxY = minY;
            float area = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector2 p = vertices[i], q = vertices[(i + 1) % vertices.Length];
                area += p.x * q.y - p.y * q.x;
                minX = Mathf.Min(minX, p.x);
                minY = Mathf.Min(minY, p.y);
                maxX = Mathf.Max(maxX, p.x);
                maxY = Mathf.Max(maxY, p.y);
            }
            var normals = new Vector2[vertices.Length];
            var offsets = new float[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector2 d = vertices[(i + 1) % vertices.Length] - vertices[i];
                if (d.sqrMagnitude < .0001f) { offsets[i] = -1000; continue; }
                normals[i] = V(-d.y, d.x).normalized * (area < 0 ? -1 : 1);
                offsets[i] = Vector2.Dot(vertices[i], normals[i]);
            }
            float invHeight = 1f / Mathf.Max(maxY - minY, 1f);
            for (int y = Mathf.FloorToInt(minY - 1); y <= Mathf.CeilToInt(maxY + 1); y++)
            {
                var color = (Color32)Color.Lerp(low, high, Mathf.Clamp01((y + .5f - minY) * invHeight));
                for (int x = Mathf.FloorToInt(minX - 1); x <= Mathf.CeilToInt(maxX + 1); x++)
                {
                    float d = 1000;
                    for (int i = 0; i < vertices.Length && d > -.5f; i++)
                        d = Mathf.Min(d, (x + .5f) * normals[i].x + (y + .5f) * normals[i].y - offsets[i]);
                    if (d > -.5f) Blend(x, y, color, .5f + d);
                }
            }
        }

        private void Blend(int x, int y, Color32 color, float coverage)
        {
            x += PivotX;
            y += PivotY;
            if (x < 0 || x >= Width || y < 0 || y >= Height) return;
            int index = y * Width + x;
            float a = Mathf.Clamp01(coverage) * color.a / 255f;
            if (a >= .999f) { pixels[index] = color; return; }
            Color32 old = pixels[index];
            float oldWeight = old.a / 255f * (1f - a);
            float full = a + oldWeight;
            if (full <= 0f) return;
            pixels[index] = new Color32(
                (byte)((color.r * a + old.r * oldWeight) / full),
                (byte)((color.g * a + old.g * oldWeight) / full),
                (byte)((color.b * a + old.b * oldWeight) / full),
                (byte)Mathf.RoundToInt(full * 255));
        }
    }
}
