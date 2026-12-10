using System.Collections.Generic;
using UnityEngine;

public sealed partial class FacilityGame
{
    readonly List<SpriteRenderer> hazardLights = new List<SpriteRenderer>();
    Sprite glowSprite;
    SpriteRenderer socketLight, exitLight, floorMarker;
    SpriteRenderer[] sparks;

    SpriteRenderer LightAt(Vector2Int cell, float diameter, Color tint)
    {
        if (glowSprite == null)
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x + .5f) / size - .5f, (y + .5f) / size - .5f);
                float falloff = Mathf.Max(0, 1 - 4 * p.sqrMagnitude);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * falloff * falloff * falloff));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            glowSprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one / 2, size);
        }
        var glow = new GameObject("Local light").AddComponent<SpriteRenderer>();
        glow.transform.SetParent(board, false);
        glow.transform.position = At(cell);
        glow.transform.localScale = Vector3.one * diameter;
        glow.sprite = glowSprite;
        glow.color = tint;
        glow.sortingOrder = -5;
        return glow;
    }

    void CreateLighting()
    {
        hazardLights.Clear();
        Color area = sector.Theme == 0 ? new Color(1, .63f, .26f, .14f) :
            sector.Theme == 1 ? new Color(.32f, .71f, 1, .14f) : new Color(.64f, .47f, 1, .14f);
        for (int x = 3; x < sector.Width - 2; x += 5)
            LightAt(new Vector2Int(x, sector.Height / 2), 5, area);
        socketLight = LightAt(sector.Sockets[0], 3.3f, area);
        exitLight = LightAt(sector.Exit, 4.2f, area);
        floorMarker = LightAt(sector.Entry, 3.0f, area);
        foreach (var tile in sector.Hazards) hazardLights.Add(LightAt(tile, 2.8f, area));
        sparks = new SpriteRenderer[sector.Hazards.Length * 4];
        for (int i = 0; i < sparks.Length; i++)
        {
            var particle = new GameObject("Arc spark").AddComponent<SpriteRenderer>();
            particle.transform.SetParent(board, false);
            particle.sprite = line;
            particle.sortingOrder = sector.Hazards[i / 4].y * 3 + 1;
            sparks[i] = particle;
        }
    }

    void UpdateLighting()
    {
        if (walkingHub || socketLight == null || power == null) return;
        socketLight.color = DockCount() > 0 ? new Color(.25f, 1, .76f, .30f) : new Color(1, .58f, .19f, .25f);
        exitLight.color = power.Exit ? new Color(.22f, 1, .71f, .35f) : new Color(1, .39f, .18f, .17f);
        var target = sector.Entry;
        if(sector.Index==0)
        {
            if(power.Exit) target=sector.Exit;
            else if(DockCount()==0) target=sector.Sockets[0];
            else target=power.Active("return0") || power.SourceEnabled ? sector.Panels[0].Cell : sector.Panels[1].Cell;
        }
        else if(sector.Index==5 && DockCount()>0)
            target=power.Hazard ? sector.Panels[1].Cell : sector.Exit;
        floorMarker.transform.position=At(target);
        floorMarker.color = new Color(.33f, .74f, 1, .16f + .045f * Mathf.Sin(Time.unscaledTime * 3));
        float time = Time.unscaledTime;
        for (int i = 0; i < hazardLights.Count; i++)
            hazardLights[i].color = power.Hazard
                ? new Color(.40f, .72f, 1, .24f + .09f * Mathf.Sin(time * 5 + i))
                : new Color(.20f, .84f, .57f, .12f);
        for (int i = 0; i < sparks.Length; i++)
        {
            var spark = sparks[i];
            float phase = Mathf.Repeat(time * 1.55f + i * .173f, 1);
            spark.enabled = power.Hazard && mode == Mode.Play && phase < .35f;
            if (!spark.enabled) continue;
            float angle = i * 2.39996f;
            var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
            spark.transform.position = At(sector.Hazards[i / 4]) + direction * (.19f + phase * .80f);
            spark.transform.localScale = new Vector3(.14f - phase * .2f, .024f, 1);
            spark.transform.rotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg);
            spark.color = new Color(.72f, .93f, 1, 1 - phase * 2.5f);
        }
    }
}
