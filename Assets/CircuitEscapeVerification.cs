using System;
using System.Collections;
using System.IO;
using UnityEngine;

public sealed partial class CircuitEscape
{
    void Start()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-circuit-verify");
        if (index >= 0 && index + 1 < args.Length)
            StartCoroutine(VerifyPlayer(args[index + 1]));
    }

    IEnumerator VerifyPlayer(string screenshots)
    {
        Directory.CreateDirectory(screenshots);
        yield return new WaitForSecondsRealtime(.6f);
        ScreenCapture.CaptureScreenshot(Path.Combine(screenshots, "menu.png"));
        yield return new WaitForEndOfFrame();
        LoadRoom(0);
        yield return new WaitForSecondsRealtime(.35f);
        ScreenCapture.CaptureScreenshot(Path.Combine(screenshots, "relay.png"));
        yield return new WaitForEndOfFrame();
        string[] paths = { "dddsdds", "ddsddds", "dddaassddddd", "dddssddd", "dddaaassdddsdddd", "dddaaassddddsddd", "ddddaaasssddwdddds", "ddddsssaawddsdddd" };
        for (int i = 0; i < paths.Length; i++)
        {
            LoadRoom(i);
            foreach (char key in paths[i])
            {
                Move(key == 'd' ? Vector2Int.right : key == 'a' ? Vector2Int.left :
                    key == 'w' ? Vector2Int.down : Vector2Int.up);
                yield return new WaitForSecondsRealtime(MoveTime + .03f);
            }
            if (screen != (i == 7 ? Screen.Won : Screen.Cleared))
            {
                Debug.LogError("Circuit verification failed in room " + (i + 1));
                Application.Quit(1);
                yield break;
            }
        }
        ScreenCapture.CaptureScreenshot(Path.Combine(screenshots, "victory.png"));
        yield return new WaitForSecondsRealtime(.4f);
        LoadRoom(4);
        Show(Screen.Paused);
        float before = remaining;
        yield return new WaitForSecondsRealtime(.3f);
        if (remaining != before) { Debug.LogError("Pause timer failure"); Application.Quit(1); yield break; }
        Show(Screen.Play);
        remaining = 5.05f;
        yield return new WaitForSecondsRealtime(.2f);
        remaining = .05f;
        yield return new WaitForSecondsRealtime(.2f);
        if (screen != Screen.Failed || failure != "Time expired")
        { Debug.LogError("Timeout failure"); Application.Quit(1); yield break; }
        LoadRoom(3);
        Move(Vector2Int.right);
        Move(Vector2Int.right);
        Move(Vector2Int.up);
        if (screen != Screen.Failed || failure != "Static hazard")
        { Debug.LogError("Hazard failure"); Application.Quit(1); yield break; }
        LoadRoom(3);
        if (screen != Screen.Play || failure != null || DoorOpen)
        { Debug.LogError("Restart failure"); Application.Quit(1); yield break; }
        if (ambience.clip == null || clips.Count != 7)
        { Debug.LogError("Audio coverage failure: " + clips.Count); Application.Quit(1); yield break; }
        Debug.Log($"CIRCUIT VERIFIED {UnityEngine.Screen.width}x{UnityEngine.Screen.height}: eight rooms, pause, timeout, hazard, restart and audio");
        Application.Quit();
    }
}
