using System.Collections.Generic;
using UnityEngine;

public sealed partial class CircuitEscape : MonoBehaviour
{
    static readonly string[][] Rooms =
    {
        new[] {"########","#@ B P #","#      #","#    DE#","########"},
        new[] {"########","#@     #","#  B   #","#  P DE#","########"},
        new[] {"#########","#@ B P  #","#  ###  #","#   S DE#","#########"},
        new[] {"#########","#@ B P  #","#  X X  #","#     DE#","#########"},
        new[] {"##########","#@ B P   #","# ###  X #","#  B P   #","#     SDE#","##########"},
        new[] {"##########","#@ B P   #","# ###    #","#   B P  #","# X   SDE#","##########"},
        new[] {"##########","#@  B P  #","#  X###  #","# S      #","#  B P DE#","##########"},
        new[] {"###########","#@  B P   #","# ### X   #","#   B P   #","# X  S  DE#","###########"}
    };
    readonly HashSet<Vector2Int> batteries = new HashSet<Vector2Int>();
    readonly HashSet<Vector2Int> plates = new HashSet<Vector2Int>();
    string[] room;
    Vector2Int robot;
    int level;
    bool poweredSwitch;
    bool hasSwitch;
    float remaining;
    int warning;
    string failure;
    enum Screen { Menu, Play, Won, Paused, Failed, Cleared, Settings }
    Screen screen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartGame() => new GameObject("Circuit Escape").AddComponent<CircuitEscape>();

    void LoadRoom(int index)
    {
        level = index;
        room = Rooms[level];
        batteries.Clear();
        plates.Clear();
        poweredSwitch = hasSwitch = false;
        for (int y = 0; y < room.Length; y++)
        for (int x = 0; x < room[y].Length; x++)
        {
            var position = new Vector2Int(x, y);
            switch (room[y][x])
            {
                case '@': robot = position; break;
                case 'B': batteries.Add(position); break;
                case 'P': plates.Add(position); break;
                case 'S': hasSwitch = true; break;
            }
        }
        remaining = index < 4 ? float.PositiveInfinity : 45;
        warning = 6;
        failure = null;
        screen = Screen.Play;
        DrawRoom();
        DrawInterface();
    }

    bool DoorOpen => (!hasSwitch || poweredSwitch) && plates.IsSubsetOf(batteries);
    char Tile(Vector2Int p) => p.y < 0 || p.y >= room.Length || p.x < 0 || p.x >= room[p.y].Length ? '#' : room[p.y][p.x];

    void Update()
    {
        Animate();
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (screen == Screen.Play || screen == Screen.Paused)
                Show(screen == Screen.Play ? Screen.Paused : Screen.Play);
            else if (screen == Screen.Settings) Show(settingsReturn);
            return;
        }
        if (Input.GetKeyDown(KeyCode.R) && (screen == Screen.Play || screen == Screen.Failed))
        {
            LoadRoom(level);
            return;
        }
        if (screen != Screen.Play) return;
        if (!float.IsInfinity(remaining))
        {
            remaining = Mathf.Max(0, remaining - Time.unscaledDeltaTime);
            int seconds = Mathf.CeilToInt(remaining);
            UpdateStatus();
            if (remaining == 0) { Fail("Time expired"); return; }
            if (seconds < warning) { warning = seconds; Sound("countdown"); }
        }
        if (motion > 0) return;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) Move(Vector2Int.down);
        else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) Move(Vector2Int.up);
        else if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) Move(Vector2Int.left);
        else if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) Move(Vector2Int.right);
    }

    void Move(Vector2Int direction)
    {
        var next = robot + direction;
        char tile = Tile(next);
        if (tile == '#' || (tile == 'D' && !DoorOpen)) return;
        bool wasOpen = DoorOpen;
        bool pushed = batteries.Contains(next);
        if (pushed)
        {
            var beyond = next + direction;
            char destination = Tile(beyond);
            if (batteries.Contains(beyond) || "#XDE".Contains(destination.ToString())) return;
            batteries.Remove(next);
            batteries.Add(beyond);
            ShiftBattery(next, beyond);
            Sound("push");
            if (plates.Contains(next) != plates.Contains(beyond)) Sound("activate");
        }
        else Sound("step");
        robot = next;
        motion = MoveTime;
        if (tile == 'S' && !poweredSwitch)
        {
            poweredSwitch = true;
            Sound("activate");
        }
        if (wasOpen != DoorOpen) Sound("door");
        RefreshTiles();
        UpdateStatus();
        if (tile == 'X') Fail("Static hazard");
        if (tile == 'E' && DoorOpen)
        {
            Sound("clear");
            Show(level == Rooms.Length - 1 ? Screen.Won : Screen.Cleared);
        }
    }

    void Fail(string reason)
    {
        failure = reason;
        Sound("failure");
        Show(Screen.Failed);
    }
}
