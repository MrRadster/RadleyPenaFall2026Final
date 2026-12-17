using UnityEngine;
using static GuiDrawing;

internal sealed class MaintenancePanel
{
    private static readonly Color Green = new Color32(176, 236, 163, 255);
    private static readonly Color Alarm = new Color32(255, 105, 74, 255);
    private static readonly Color Steel = new Color32(57, 63, 59, 255);
    private static readonly Color ScreenBlack = new Color32(9, 19, 15, 255);
    private static readonly string[] Keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "CLR", "0", "DEL" };

    private GUIStyle label;
    private GUIStyle display;
    private GUIStyle small;

    private void InitializeStyles()
    {
        if (label != null) return;

        label = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            padding = new RectOffset(),
            wordWrap = false
        };
        display = new GUIStyle(label) { fontSize = 25 };
        small = new GUIStyle(label) { fontSize = 11 };
    }

    private static void Print(Rect rect, string text, GUIStyle style, Color color)
    {
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
    }

    public void DrawDisabled(float width)
    {
        InitializeStyles();
        var banner = new Rect((width - 260) / 2, 21, 260, 35);
        Fill(banner, ScreenBlack);
        Print(banner, "MARIONETTE   /   DISABLED", label, Green);
    }

    public string DrawKeypad(float height, string code, string entry, bool rejected)
    {
        InitializeStyles();
        GUI.BeginGroup(new Rect(20, (height - 376) / 2, 274, 338));
        DrawFrame();
        DrawDisplay(code, entry);
        string key = DrawButtons();
        string hint = rejected ? "INVALID CODE   /   RETRY" : "TYPE OR CLICK TO DISABLE";
        Print(new Rect(0, 299, 274, 27), hint, small, rejected ? Alarm : Color.white);
        GUI.EndGroup();
        return key;
    }

    private void DrawFrame()
    {
        Fill(new Rect(0, 0, 274, 338), Color.black);
        Fill(new Rect(2, 2, 270, 332), Steel);
        Fill(new Rect(3, 3, 268, 2), new Color(0.49f, 0.51f, 0.46f));
        Print(new Rect(0, 6, 274, 28), "M A I N T E N A N C E", label, Color.white);
        for (int i = 0; i < 2; i++)
        {
            float x = 12 + 244 * i;
            Fill(new Rect(x, 17, 6, 6), Color.black);
            Fill(new Rect(x, 19, 6, 1), Color.gray);
        }
    }

    private void DrawDisplay(string code, string entry)
    {
        Fill(new Rect(12, 36, 250, 100), Color.black);
        Fill(new Rect(15, 39, 244, 94), ScreenBlack);
        Print(new Rect(15, 45, 244, 18), "MARIONETTE", label, Green);
        Fill(new Rect(27, 70, 220, 1), Steel);
        Print(new Rect(26, 77, 104, 18), "RESET CODE", small, Green);
        Print(new Rect(144, 77, 104, 18), "INPUT", small, Green);
        Print(new Rect(26, 94, 104, 32), code, display, Green);
        Print(new Rect(144, 94, 104, 32), entry.PadRight(code.Length, '_'), display, Color.white);
        for (int y = 40; y < 132; y += 4)
            Fill(new Rect(15, y, 244, 1), new Color(0, 0, 0, 0.10f));
    }

    private string DrawButtons()
    {
        string pressed = null;
        for (int i = 0; i < Keys.Length; i++)
        {
            var rect = new Rect(15 + i % 3 * 83, 146 + i / 3 * 38, 78, 33);
            bool hover = rect.Contains(Event.current.mousePosition);
            Fill(rect, Color.black);
            Fill(new Rect(rect.x + 1, rect.y + 1, 76, 29), hover ? Green : new Color(0.15f, 0.18f, 0.17f));
            Fill(new Rect(rect.x + 1, rect.y + 1, 76, 1), new Color(0.5f, 0.55f, 0.54f));
            Print(rect, Keys[i], label, hover ? ScreenBlack : Color.white);
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) pressed = Keys[i];
        }
        return pressed;
    }
}
