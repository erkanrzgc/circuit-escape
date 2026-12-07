using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class CircuitEscape
{
    static readonly Color Ink = new Color32(9, 16, 24, 255);
    static readonly Color Panel = new Color32(19, 33, 45, 255);
    static readonly Color Mint = new Color32(78, 239, 211, 255);
    static readonly Color Amber = new Color32(255, 190, 78, 255);
    static readonly Color White = new Color32(226, 240, 247, 255);
    static readonly Color Muted = new Color32(153, 182, 197, 255);
    static readonly string[] Names = { "Power relay", "Transfer bay", "Override", "Static field", "Emergency power", "Dual circuit", "Isolation wing", "Last light" };
    const float MoveTime = .12f;
    readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    readonly Dictionary<Vector2Int, SpriteRenderer> objects = new Dictionary<Vector2Int, SpriteRenderer>();
    readonly Dictionary<Vector2Int, SpriteRenderer> tileViews = new Dictionary<Vector2Int, SpriteRenderer>();
    Camera view;
    Transform board;
    Transform robotView;
    SpriteRenderer pushedView;
    Vector3 pushFrom, pushTo, robotFrom;
    float motion;
    Transform canvas, interfaceRoot;
    Text status;
    AudioSource ambience, effects;
    float ambienceVolume, effectsVolume;
    Screen settingsReturn;

    void Awake()
    {
        view = new GameObject("Board camera").AddComponent<Camera>();
        view.gameObject.AddComponent<AudioListener>();
        view.orthographic = true;
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = Ink;
        view.transform.position = new Vector3(0, 0, -10);
        var ui = new GameObject("Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = ui.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;
        canvas = ui.transform;
        if (EventSystem.current == null)
            new GameObject("Input events", typeof(EventSystem), typeof(StandaloneInputModule));
        ambience = gameObject.AddComponent<AudioSource>();
        effects = gameObject.AddComponent<AudioSource>();
        ambienceVolume = PlayerPrefs.GetFloat("Ambience", .42f);
        effectsVolume = PlayerPrefs.GetFloat("Effects", .72f);
        ambience.clip = Resources.Load<AudioClip>("Audio/ambience");
        ambience.loop = true;
        ambience.volume = ambienceVolume;
        if (ambience.clip != null) ambience.Play();
        Show(Screen.Menu);
    }

    void Sound(string name)
    {
        if (!clips.TryGetValue(name, out var clip))
            clips[name] = clip = Resources.Load<AudioClip>("Audio/" + name);
        if (clip != null) effects.PlayOneShot(clip, effectsVolume);
    }

    Vector3 World(Vector2Int p) => new Vector3(p.x - (room[0].Length - 1) * .5f, (room.Length - 1) * .5f - p.y - .12f);

    SpriteRenderer Spawn(string kind, Vector2Int p, int layer)
    {
        var item = new GameObject(kind).AddComponent<SpriteRenderer>();
        item.transform.SetParent(board, false);
        item.transform.position = World(p);
        item.sprite = Art(kind);
        item.sortingOrder = layer;
        return item;
    }

    void DrawRoom()
    {
        if (board != null) { board.gameObject.SetActive(false); Destroy(board.gameObject); }
        board = new GameObject("Laboratory board").transform;
        objects.Clear();
        tileViews.Clear();
        for (int y = 0; y < room.Length; y++)
        for (int x = 0; x < room[y].Length; x++)
        {
            var p = new Vector2Int(x, y);
            char symbol = Tile(p);
            Spawn(symbol == '#' ? "wall" : ((x + y) % 2 == 0 ? "floor" : "floor-alt"), p, 0);
            if ("PSDEX".Contains(symbol.ToString())) tileViews[p] = Spawn(TileArt(p), p, 1);
        }
        foreach (var p in batteries) objects[p] = Spawn("battery", p, 2);
        robotView = Spawn("robot", robot, 3).transform;
        motion = 0;
        pushedView = null;
        FitBoard();
    }

    string TileArt(Vector2Int p)
    {
        switch (Tile(p))
        {
            case 'P': return batteries.Contains(p) ? "plate-on" : "plate";
            case 'S': return poweredSwitch ? "switch-on" : "switch";
            case 'D': return DoorOpen ? "door-on" : "door";
            case 'E': return DoorOpen ? "exit-on" : "exit";
            default: return "hazard";
        }
    }

    void RefreshTiles()
    {
        foreach (var tile in tileViews) tile.Value.sprite = Art(TileArt(tile.Key));
        robotFrom = robotView.position;
    }

    void ShiftBattery(Vector2Int from, Vector2Int to)
    {
        pushedView = objects[from];
        objects.Remove(from);
        objects[to] = pushedView;
        pushFrom = World(from);
        pushTo = World(to);
    }

    void FitBoard()
    {
        view.orthographicSize = Mathf.Max((room.Length + 2.05f) * .5f, (room[0].Length + 1.3f) / (2 * view.aspect));
    }

    void Animate()
    {
        if (room != null) FitBoard();
        if (motion <= 0 || screen == Screen.Paused || screen == Screen.Settings) return;
        motion = Mathf.Max(0, motion - Time.unscaledDeltaTime);
        float t = Mathf.SmoothStep(0, 1, 1 - motion / MoveTime);
        robotView.position = Vector3.Lerp(robotFrom, World(robot), t);
        if (pushedView != null) pushedView.transform.position = Vector3.Lerp(pushFrom, pushTo, t);
        if (motion == 0) pushedView = null;
    }

    void Show(Screen state)
    {
        screen = state;
        DrawInterface();
    }

    RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    Image Surface(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var image = Box(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    Text Label(Transform parent, string value, float x, float y, float w, float h, int size, Color color)
    {
        var text = Box(parent, value, x, y, w, h).gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.text = value;
        text.raycastTarget = false;
        return text;
    }

    void Action(Transform parent, string value, float y, UnityEngine.Events.UnityAction callback, bool primary = false)
    {
        var image = Surface(parent, value, 0, y, 300, 45, primary ? Mint : new Color32(36, 55, 68, 255));
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(.82f, .93f, .95f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(callback);
        Label(image.transform, value, 0, 0, 290, 45, 17, primary ? Ink : White);
    }

    void LevelSettings(Screen back)
    {
        settingsReturn = back;
        Show(Screen.Settings);
    }

    void Volume(Transform parent, string name, float y, float value, UnityEngine.Events.UnityAction<float> changed)
    {
        Label(parent, name, 0, y + 28, 300, 28, 17, White);
        var track = Surface(parent, name + " slider", 0, y, 270, 20, Ink);
        track.raycastTarget = true;
        var slider = track.gameObject.AddComponent<Slider>();
        var handle = Surface(track.transform, "Handle", 0, 0, 14, 26, Mint);
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.value = value;
        slider.onValueChanged.AddListener(changed);
    }

    void DrawInterface()
    {
        StatusReset();
        if (board != null) board.gameObject.SetActive(screen != Screen.Menu && screen != Screen.Won);
        if (screen == Screen.Play)
        {
            var header = Band("Mission header", 1, -48, 96);
            Label(header, $"RELAY {level + 1:00} / 08  ·  {Names[level].ToUpperInvariant()}", 0, 17, 820, 38, 26, White);
            status = Label(header, "", 0, -22, 810, 30, 17, Mint);
            var footer = Band("Controls", 0, 35, 70);
            string[] hints = {
                "Push the glowing battery onto the recessed pressure plate.",
                "Approach from the side you need to push from.",
                "Power the pressure plate and step onto the switch.",
                "Route around red static cells."
            };
            Label(footer, level < 4 ? hints[level] : "Restore power and reach the airlock before lockdown.", 0, 13, 950, 28, 17, White);
            Label(footer, "WASD / ARROWS   MOVE          R   RESTART          ESC   PAUSE", 0, -16, 900, 24, 14, Muted);
            UpdateStatus();
            return;
        }
        var shade = Surface(interfaceRoot, "Backdrop", 0, 0, 0, 0, new Color(.033f, .06f, .09f, .93f));
        Stretch(shade.rectTransform);
        var panel = Surface(shade.transform, "Control panel", 0, 0, 560, 480, Panel);
        var p = panel.transform;
        Surface(p, "Accent", 0, 238, 560, 4, Mint);
        Label(p, "P I X E L   F O R G E   S T U D I O", 0, 199, 520, 30, 15, Muted);
        if (screen == Screen.Menu)
        {
            var icon = Surface(p, "Maintenance robot", 0, 127, 100, 100, Color.white);
            icon.sprite = Art("robot");
            Label(p, "CIRCUIT ESCAPE", 0, 53, 530, 66, 47, White);
            Label(p, "Light the Way. Find the Way.", 0, 8, 510, 28, 20, Mint);
            Action(p, "Start mission", -59, () => LoadRoom(0), true);
            Action(p, "Audio settings", -114, () => LevelSettings(Screen.Menu));
            Action(p, "Quit", -169, Application.Quit);
        }
        else if (screen == Screen.Settings)
        {
            Label(p, "AUDIO SETTINGS", 0, 125, 520, 62, 37, White);
            Volume(p, "Laboratory ambience", 35, ambienceVolume, value => {
                ambienceVolume = ambience.volume = value;
                PlayerPrefs.SetFloat("Ambience", value);
                PlayerPrefs.Save();
            });
            Volume(p, "Sound effects", -55, effectsVolume, value => {
                effectsVolume = value;
                PlayerPrefs.SetFloat("Effects", value);
                PlayerPrefs.Save();
            });
            Action(p, "Back", -160, () => Show(settingsReturn), true);
        }
        else
        {
            string title = screen == Screen.Paused ? "MISSION PAUSED" : screen == Screen.Failed ? "SIGNAL LOST" :
                screen == Screen.Won ? "FACILITY CLEARED" : "RELAY RESTORED";
            Label(p, title, 0, 113, 530, 62, 38, White);
            Label(p, screen == Screen.Failed ? failure : screen == Screen.Won ? "All eight rooms cleared" : Names[level],
                0, 55, 500, 30, 21, screen == Screen.Failed ? Amber : Mint);
            if (screen == Screen.Paused)
            {
                Action(p, "Resume", -3, () => Show(Screen.Play), true);
                Action(p, "Restart room", -58, () => LoadRoom(level));
                Action(p, "Audio settings", -113, () => LevelSettings(Screen.Paused));
            }
            if (screen == Screen.Failed) Action(p, "Retry room", -30, () => LoadRoom(level), true);
            if (screen == Screen.Cleared) Action(p, "Next room", -30, () => LoadRoom(level + 1), true);
            Action(p, "Main menu", -168, () => Show(Screen.Menu), screen == Screen.Won);
        }
    }

    void StatusReset()
    {
        if (interfaceRoot != null) { interfaceRoot.gameObject.SetActive(false); Destroy(interfaceRoot.gameObject); }
        var root = Box(canvas, "Current screen", 0, 0, 0, 0);
        Stretch(root);
        interfaceRoot = root;
        status = null;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    Transform Band(string name, float vertical, float y, float h)
    {
        var band = Surface(interfaceRoot, name, 0, y, 0, h, Panel).rectTransform;
        band.anchorMin = new Vector2(0, vertical);
        band.anchorMax = new Vector2(1, vertical);
        return band;
    }

    void UpdateStatus()
    {
        if (status == null) return;
        string clock = float.IsInfinity(remaining) ? "UNTIMED" : $"{Mathf.CeilToInt(remaining):00} s";
        status.color = remaining <= 5 ? Amber : Mint;
        status.text = (DoorOpen ? "AIRLOCK OPEN" : "AIRLOCK LOCKED") + "     /     " + clock;
    }
}
