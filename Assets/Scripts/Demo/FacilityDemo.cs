using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Autoplay demo (-facility-demo audio.wav): plays the menu, training, intro and all eight
/// chapters at a human-like pace for the gameplay video. Uses an in-memory profile and
/// never writes the player's save. A corner label marks the footage as an autoplay run.
/// </summary>
public sealed partial class FacilityGame
{
    bool demo;
    DemoAudioRecorder demoAudio;
    const float DemoBeat = .08f;

    static WaitForSecondsRealtime Hold(float seconds) => new WaitForSecondsRealtime(seconds);

    IEnumerator RunDemo(string wavPath)
    {
        Application.runInBackground = true;
        var overlay = new GameObject("Demo overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)).transform;
        var canvasOverlay = overlay.GetComponent<Canvas>();
        canvasOverlay.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasOverlay.sortingOrder = 100;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;
        // A black frame marks the sync point: audio starts exactly when it disappears.
        var black = ColorBox(overlay, "Sync black", 0, 0, 0, 0, Color.black);
        Stretch(black.rectTransform);
        var tag = TextAt(overlay, "Autoplay demo", 0, 0, 200, 24, 13, new Color(.92f, .96f, .97f, .55f), TextAnchor.MiddleRight);
        tag.rectTransform.anchorMin = tag.rectTransform.anchorMax = new Vector2(1, 0);
        tag.rectTransform.anchoredPosition = new Vector2(-112, 18);

        training = false;
        Show(Mode.Menu);
        // Long enough for the recorder to start before the sync frame ends.
        yield return Hold(8);
        black.enabled = false;
        demoAudio?.Begin(wavPath);
        Debug.Log("DEMO START");
        StartCoroutine(DemoHeartbeat());
        yield return Hold(3.5f);

        StartTraining();
        yield return DemoTraining();
        yield return Hold(2.2f);
        Purchase(0);
        yield return Hold(1.6f);
        LeaveShop();
        yield return Until(() => mode == Mode.Play && sector.Index == 0, 20, "intro handoff");
        yield return Hold(.8f);

        for (int i = 0; i < FacilitySector.Count; i++)
        {
            yield return DemoChapter(i);
            Debug.Log("DEMO CHAPTER " + (i + 1));
            if (i < FacilitySector.Count - 1)
            {
                yield return Hold(3);
                OpenDirectory();
                yield return Hold(1.8f);
            }
        }
        yield return Hold(4);
        EnterHub(FacilitySector.Count - 1);
        yield return Hold(3);
        demoAudio?.Finish();
        Debug.Log("DEMO COMPLETE");
        yield return Hold(.5f);
        Application.Quit();
    }

    IEnumerator Settle(float extra = DemoBeat)
    {
        // Step animation only advances in Play and Hub; other screens freeze it.
        while (motion > 0 && (mode == Mode.Play || mode == Mode.Hub)) yield return null;
        yield return Hold(extra);
    }

    IEnumerator DemoHeartbeat()
    {
        while (true)
        {
            yield return Hold(5);
            Debug.Log($"DEMO STATE t={Time.unscaledTime:0} mode={mode} training={training} lesson={lesson} " +
                $"player={player} motion={motion:0.00} pulse={pulseTime:0.0}");
        }
    }

    // Waits for a game state; if it never comes, the demo reports where it stopped and quits.
    IEnumerator Until(Func<bool> condition, float timeout, string what)
    {
        float end = Time.unscaledTime + timeout;
        while (!condition())
        {
            if (Time.unscaledTime > end)
            {
                Debug.LogError($"DEMO STUCK at {what} (mode {mode}, lesson {lesson}, player {player})");
                demoAudio?.Finish();
                Application.Quit(2);
                while (true) yield return null;
            }
            yield return null;
        }
    }

    IEnumerator TrainWalk(Vector2Int direction, int count = 1)
    {
        for (int i = 0; i < count; i++)
        {
            TrainStep(direction, true);
            yield return Settle();
        }
    }

    IEnumerator DemoTraining()
    {
        var right = Vector2Int.right;
        yield return Hold(1.2f);
        yield return TrainWalk(right, 5);
        yield return Hold(.6f);
        yield return Until(() => lesson == 3, 3, "training cart");
        yield return TrainWalk(Vector2Int.down, 2);
        yield return TrainWalk(right);
        yield return TrainWalk(Vector2Int.up);
        yield return Hold(.5f);
        TrainingKey(KeyCode.E);
        yield return Until(() => lesson == 4, 2, "training switch");
        yield return Hold(1);
        yield return TrainWalk(right, 2);
        yield return TrainWalk(Vector2Int.up, 3);
        yield return TrainWalk(right);
        yield return Until(() => lesson == 5, 8, "training charge");
        yield return Hold(.8f);
        yield return TrainWalk(right);
        yield return TrainWalk(Vector2Int.down, 3);
        yield return TrainWalk(Vector2Int.left, 2);
        yield return TrainWalk(Vector2Int.up);
        yield return Hold(.5f);
        TrainingKey(KeyCode.E);
        yield return Until(() => mode == Mode.Repair, 2, "training panel");
        yield return DemoWiring();
        yield return Until(() => lesson == 7 && mode == Mode.Play, 3, "training repair");
        yield return Hold(.5f);
        yield return TrainWalk(right);
        yield return TrainWalk(Vector2Int.up, 2);
        yield return Until(() => lesson == 8, StationCircuit.BootSeconds + 4, "training startup");
        yield return Hold(.6f);
        yield return TrainWalk(Vector2Int.down);
        yield return TrainWalk(right, 5);
        yield return Until(() => !PulseLive && pulseTime < 1.2f, 7, "training grid window");
        yield return TrainWalk(right, 2);
        yield return Until(() => lesson == 9, 2, "training grid");
        yield return Hold(.8f);
        TrainingKey(KeyCode.Tab);
        yield return Hold(2.2f);
        TrainingKey(KeyCode.H);
        yield return Until(() => lesson == 11, 2, "training map and hint");
        yield return Hold(1.4f);
        yield return TrainWalk(right, 4);
        yield return Until(() => mode == Mode.Shop, 3, "graduation");
    }

    IEnumerator DemoWiring()
    {
        yield return Hold(1);
        for (int wire = 0; wire < 4; wire++)
        {
            if (mode != Mode.Repair) yield break;
            if (station.Connected(wire)) continue;
            int socket = Array.IndexOf(station.Ports, wire);
            PickLead(wire, true);
            Vector2 from = new Vector2(-150, Row(wire)), to = Jack(socket) - Vector2.right * 18;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .8f)
            {
                targetPort = t > .85f ? socket : -1;
                UpdateLeads(Vector2.Lerp(from, to, Mathf.SmoothStep(0, 1, t)) + Vector2.up * 26 * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            targetPort = socket;
            UpdateLeads(to);
            yield return Hold(.2f);
            DropLead(socket);
            yield return Hold(.45f);
        }
    }

    List<Vector2Int> DemoRoute(Vector2Int destination)
    {
        var queue = new Queue<Vector2Int>();
        var previous = new Dictionary<Vector2Int, Vector2Int> { [player] = player };
        queue.Enqueue(player);
        while (queue.Count != 0 && !previous.ContainsKey(destination))
        {
            var cell = queue.Dequeue();
            foreach (var offset in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                var next = cell + offset;
                if (previous.ContainsKey(next) || !sector.Walkable(next) || carts.Contains(next) || next == sector.Machine ||
                    next == sector.Exit && !ExitReady || station != null && next == station.Console) continue;
                if (Array.Exists(sector.Panels, p => p.Cell == next) || power.Hazard && Array.IndexOf(sector.Hazards, next) >= 0) continue;
                previous.Add(next, cell);
                queue.Enqueue(next);
            }
        }
        if (!previous.ContainsKey(destination)) return null;
        var route = new List<Vector2Int>();
        for (var p = destination; p != player; p = previous[p]) route.Add(p);
        route.Reverse();
        return route;
    }

    IEnumerator DemoWalk(Vector2Int destination)
    {
        var route = DemoRoute(destination);
        if (route == null) yield return Until(() => false, 0, "route to " + destination);
        foreach (var next in route)
        {
            if (mode != Mode.Play) break;
            // Wait for a safe window before stepping onto the pulse grid.
            if (OnTrap(next)) yield return Until(() => !PulseLive && pulseTime < 1.2f, 7, "grid window");
            if (!Step(next - player)) break;
            yield return Settle();
        }
        yield return Until(() => player == destination || mode != Mode.Play, .5f, "walk to " + destination);
    }

    IEnumerator DemoSwitch(string gate, bool continuityView = false)
    {
        var panel = Array.Find(sector.Panels, p => p.Gate == gate);
        foreach (var offset in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
        {
            if (DemoRoute(panel.Cell + offset) == null) continue;
            yield return DemoWalk(panel.Cell + offset);
            break;
        }
        facing = panel.Cell - player;
        yield return Hold(.35f);
        activePanel = panel;
        continuity = continuityView;
        Show(Mode.Diagnostics);
        yield return Hold(1.5f);
        OperatePanel();
        yield return Hold(1.2f);
        Show(Mode.Play);
        yield return Hold(.3f);
    }

    IEnumerator DemoMap(float seconds)
    {
        scan = true; DrawUi(); RefreshPower();
        yield return Hold(seconds);
        scan = false; DrawUi(); RefreshPower();
    }

    IEnumerator DemoChapter(int index)
    {
        if (index > 0 || sector.Index != 0) LoadSector(index, false);
        yield return Hold(1.4f);
        if (index == 0 || index == 4) yield return DemoMap(2.4f);
        if (index > 0 && station != null)
        {
            for (int i = 0; i < 3; i++)
                if (station.Needed(i)) yield return DemoWalk(station.Locations[i]);
            if (index == 2) yield return DemoMap(2);
            yield return DemoWalk(station.Console + Vector2Int.up);
            facing = Vector2Int.down;
            yield return Hold(.4f);
            Show(Mode.Repair);
            yield return DemoWiring();
            yield return Until(() => mode == Mode.Play && station.Startup >= 0, 3, "station wiring");
            yield return DemoWalk(station.Pad);
            yield return Until(() => station.Ready && charged && battery >= 100, StationCircuit.BootSeconds + 40, "station charge");
            yield return Hold(.5f);
        }
        foreach (var cart in sector.Carts)
        {
            yield return DemoWalk(cart + Vector2Int.left);
            for (int i = 0; i < 3; i++)
            {
                Step(Vector2Int.right);
                yield return Settle(.12f);
            }
        }
        switch (index)
        {
            case 0: case 1:
                yield return DemoSwitch("source");
                yield return DemoSwitch("return0", true);
                if (index == 1) yield return DemoSwitch("junction", true);
                yield return DemoSwitch("source");
                break;
            case 2:
                yield return DemoSwitch("source");
                yield return DemoSwitch("feed0");
                yield return DemoSwitch("source");
                break;
            case 3: yield return DemoSwitch("control"); break;
            case 4: case 7:
                yield return DemoSwitch("feed0");
                yield return DemoSwitch("feed1");
                break;
            case 5: yield return DemoSwitch("hazard"); break;
            case 6:
                yield return DemoSwitch("damaged");
                yield return DemoSwitch("transfer");
                break;
        }
        yield return Hold(.6f);
        yield return DemoWalk(sector.Exit);
        yield return Until(() => mode == Mode.Hub || mode == Mode.Won, 2, $"chapter {index + 1} exit");
    }
}
