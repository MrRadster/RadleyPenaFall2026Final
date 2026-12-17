using UnityEngine;
using static GuiDrawing;

internal static class GuiDrawing
{
    public static void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}

internal sealed class NightHud
{
    private const float StaticDuration = 0.14f;
    private static readonly Color Amber = new(0.98f, 0.72f, 0.32f);
    private static readonly Color Panel = new(0.025f, 0.044f, 0.052f, 0.93f);
    private static readonly Color LowPower = new(1f, 0.35f, 0.22f);
    private GUIStyle clockStyle;
    private GUIStyle statusStyle;

    public void DrawStatus(float width, float height, NightShift shift)
    {
        clockStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 25,
            wordWrap = false,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleRight
        };
        statusStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };

        Fill(new Rect(width - 178, 16, 162, 50), Panel);
        GUI.Label(new Rect(width - 168, 20, 65, 42), "NIGHT 1", statusStyle);
        GUI.Label(new Rect(width - 109, 18, 88, 44), $"{shift.Hour} AM", clockStyle);

        Fill(new Rect(16, height - 66, 160, 50), Panel);
        GUI.Label(new Rect(28, height - 62, 142, 29), $"POWER   {Mathf.CeilToInt(shift.Power)}%", statusStyle);
        Fill(new Rect(28, height - 30, 136, 5), new Color(0.24f, 0.27f, 0.27f));
        float fillWidth = 136 * shift.Power / 100f;
        Fill(new Rect(28, height - 30, fillWidth, 5), shift.Power <= 20 ? LowPower : Amber);
    }

    public int DrawMonitor(float width, float height, SurveillanceMonitor.Feed[] feeds, int channel, float switchTime)
    {
        var feed = feeds[channel];
        Fill(new Rect(0, 0, width, height), feed.audioOnly ? Color.black : new Color(0.04f, 0.13f, 0.12f, 0.24f));
        DrawScanlines(width, height, Time.unscaledTime - switchTime < StaticDuration);

        Fill(new Rect(20, 20, 238, 52), new Color(0.025f, 0.05f, 0.06f, 0.94f));
        Fill(new Rect(20, 20, 4, 52), Amber);
        GUI.Label(new Rect(34, 23, 220, 22), "SECURITY   /   CH " + feed.id);
        GUI.Label(new Rect(34, 44, 220, 22), feed.room.ToUpperInvariant());
        if (feed.audioOnly)
            GUI.Label(new Rect(width * 0.38f, height * 0.46f, 220, 30), "KITCHEN   /   AUDIO ONLY");

        GUI.BeginGroup(new Rect(width - 319, height - 387, 305, 335));
        int selection = DrawCameraMap(feeds, channel);
        GUI.EndGroup();
        return selection;
    }

    private static void DrawScanlines(float width, float height, bool switching)
    {
        for (int y = 0; y < height; y += 5)
        {
            Color line = switching
                ? new Color(0.8f, 0.87f, 0.82f, 0.38f * Mathf.PerlinNoise(y, Time.unscaledTime * 70))
                : new Color(0, 0, 0, 0.13f);
            Fill(new Rect(0, y, width, 1), line);
        }
    }

    private static int DrawCameraMap(SurveillanceMonitor.Feed[] feeds, int channel)
    {
        Fill(new Rect(0, 0, 305, 335), new Color(0.024f, 0.044f, 0.052f, 0.94f));
        GUI.Label(new Rect(12, 3, 130, 20), "CAMERA NETWORK");
        Fill(new Rect(143, 44, 2, 143), Color.gray);
        Fill(new Rect(37, 91, 224, 2), Color.gray);
        Fill(new Rect(98, 186, 111, 2), Color.gray);
        Fill(new Rect(98, 186, 2, 92), Color.gray);
        Fill(new Rect(208, 186, 2, 92), Color.gray);

        int selected = -1;
        Color previous = GUI.backgroundColor;
        for (int i = 0; i < feeds.Length; i++)
        {
            Vector2 point = feeds[i].map;
            GUI.backgroundColor = i == channel ? Amber : Color.gray;
            if (GUI.Button(new Rect(point.x, point.y + 14, 48, 28), feeds[i].id))
                selected = i;
        }
        GUI.backgroundColor = previous;
        GUI.Label(new Rect(123, 310, 80, 22), "OFFICE");
        return selected;
    }

    public void DrawCrosshair(float width, float height)
    {
        Fill(new Rect(width * 0.5f - 2, height * 0.5f - 2, 4, 4), new Color(0, 0, 0, 0.65f));
        Fill(new Rect(width * 0.5f - 1, height * 0.5f - 1, 2, 2), Color.white);
    }

    public void DrawBlackout(float width, float height)
    {
        Fill(new Rect(0, 0, width, height), new Color(0, 0, 0, 0.55f));
    }

    public bool DrawMonitorButton(float width, float height, bool raised, bool available)
    {
        var button = new Rect(width / 2 - 92, height - 40, 184, 32);
        if (raised) return GUI.Button(button, "LOWER MONITOR   [TAB]");
        if (available) GUI.Box(button, "CAMERAS   [TAB]");
        return false;
    }

    public bool DrawResult(string outcome)
    {
        float x = Screen.width / 2f;
        float y = Screen.height / 2f;
        Fill(new Rect(0, 0, Screen.width, Screen.height), Color.black);
        GUI.Box(new Rect(x - 145, y - 40, 290, 38), outcome);
        return GUI.Button(new Rect(x - 90, y + 8, 180, 36), "Restart night");
    }
}
