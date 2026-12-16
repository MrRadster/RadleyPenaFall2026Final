using UnityEngine;
using UnityEngine.InputSystem;

public sealed class OfficeMarionette : MonoBehaviour
{
    [SerializeField] Transform model;
    [SerializeField] Light[] officeLights;
    [SerializeField, Min(1)] float rollInterval = 10f;
    [SerializeField] Vector3[] positions =
    {
        new(-.15f, -1.51f, 7.02f),
        new(.22f, -1.51f, 6.54f),
        new(-.12f, -1.51f, 6.04f),
        new(0, -1.51f, 5.56f)
    };

    const float FlickerDuration = .48f;
    const int CodeLength = 4;
    readonly System.Random random = new();
    float[] intensities;
    float rollTimer, flickerTime, messageTime;
    int phase;
    string code, entry = "";
    const float ShutdownWindow = 10f;
    float secondsLeft;
    bool Critical => phase == positions.Length;
    GUIStyle label, display, small;
    static readonly Color Green = new Color32(176, 236, 163, 255);
    static readonly Color Alarm = new Color32(255, 105, 74, 255);
    static readonly Color Steel = new Color32(57, 63, 59, 255);
    static readonly Color ScreenBlack = new Color32(9, 19, 15, 255);
    static readonly string[] Keys = { "1","2","3","4","5","6","7","8","9","CLR","0","DEL" };

    public bool Active => phase > 0;
    public bool Dimmed { get; private set; }

    void Awake()
    {
        model.gameObject.SetActive(false);
        intensities = new float[officeLights.Length];
        rollTimer = rollInterval;
    }

    public bool Tick(float seconds)
    {
        messageTime = Mathf.Max(0, messageTime - seconds);
        if (flickerTime > 0)
        {
            flickerTime = Mathf.Max(0, flickerTime - seconds);
            SetDimmed(flickerTime > .36f || (flickerTime > .09f && flickerTime < .23f));
        }

        if (Critical)
        {
            secondsLeft = Mathf.Max(0, secondsLeft - seconds);
            return secondsLeft <= 0;
        }
        rollTimer -= seconds;
        if (rollTimer > 0) return false;
        rollTimer += rollInterval;
        if (random.Next(4) == 0) Advance();
        return false;
    }

    void Advance()
    {
        if (!Active)
        {
            messageTime = 0;
            code = random.Next(10000).ToString("D4");
            model.gameObject.SetActive(true);
        }
        model.position = positions[phase];
        phase++;
        if (Critical) secondsLeft = ShutdownWindow;
        flickerTime = FlickerDuration;
        SetDimmed(true);
    }

    void SetDimmed(bool dim)
    {
        if (dim == Dimmed) return;
        Dimmed = dim;
        for (int i = 0; i < officeLights.Length; i++)
        {
            var lamp = officeLights[i];
            if (!lamp) continue;
            if (dim) intensities[i] = lamp.intensity;
            lamp.intensity = dim ? intensities[i] * .035f : intensities[i];
        }
    }

    public void StopFlicker()
    {
        flickerTime = 0;
        SetDimmed(false);
    }

    void OnDisable() => StopFlicker();

    public void ReadCode(Keyboard keys)
    {
        if (!Active) return;
        if (keys.backspaceKey.wasPressedThisFrame && entry.Length > 0)
            entry = entry.Substring(0, entry.Length - 1);

        for (int i = 0; i < 10; i++)
        {
            var digit = i == 0 ? Key.Digit0 : Key.Digit1 + (i - 1);
            if (keys[digit].wasPressedThisFrame || keys[Key.Numpad0 + i].wasPressedThisFrame)
            {
                EnterDigit(i);
                break;
            }
        }
    }

    void EnterDigit(int digit)
    {
        messageTime = 0;
        entry += digit.ToString();
        if (entry.Length < CodeLength) return;
        bool accepted = entry == code;
        entry = "";
        messageTime = accepted ? 2f : 1f;
        if (!accepted) return;
        secondsLeft = 0;
        phase = 0;
        model.gameObject.SetActive(false);
        rollTimer = rollInterval;
        StopFlicker();
    }

    static void Paint(Rect rect, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    static void Print(Rect rect, string text, GUIStyle style, Color color)
    {
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
    }

    public void DrawPanel(float width, float height, bool facingRear)
    {
        if (!facingRear || (!Active && messageTime <= 0)) return;
        label ??= new GUIStyle(GUI.skin.label) {
            alignment = TextAnchor.MiddleCenter, fontSize = 14, fontStyle = FontStyle.Bold,
            padding = new RectOffset(), wordWrap = false
        };
        display ??= new GUIStyle(label) { fontSize = 25 };
        small ??= new GUIStyle(label) { fontSize = 11 };
        if (!Active)
        {
            var banner = new Rect((width-260)/2, 21, 260, 35);
            Paint(banner, ScreenBlack);
            Print(banner, "MARIONETTE   /   DISABLED", label, Green);
            return;
        }
        GUI.BeginGroup(new Rect(20, (height - 376) / 2, 274, 338));
        Paint(new Rect(0,0,274,338), Color.black);
        Paint(new Rect(2,2,270,332), Steel);
        Paint(new Rect(3,3,268,2), new Color(.49f,.51f,.46f));
        Print(new Rect(0,6,274,28), "M A I N T E N A N C E", label, Color.white);
        for (int i=0; i<2; i++)
        {
            float x = 12 + 244*i;
            Paint(new Rect(x,17,6,6), Color.black);
            Paint(new Rect(x,19,6,1), Color.gray);
        }

        Paint(new Rect(12,36,250,100), Color.black);
        Paint(new Rect(15,39,244,94), ScreenBlack);
        Print(new Rect(15,45,244,18), "MARIONETTE", label, Green);
        Paint(new Rect(27,70,220,1), Steel);
        Print(new Rect(26,77,104,18), "RESET CODE", small, Green);
        Print(new Rect(144,77,104,18), "INPUT", small, Green);
        Print(new Rect(26,94,104,32), code, display, Green);
        Print(new Rect(144,94,104,32), entry.PadRight(CodeLength,'_'), display, Color.white);
        for (int y=40; y<132; y+=4) Paint(new Rect(15,y,244,1),new Color(0,0,0,.10f));

        for (int i=0; i<Keys.Length; i++)
        {
            var rect = new Rect(15 + i%3*83, 146 + i/3*38, 78, 33);
            bool hover = rect.Contains(Event.current.mousePosition);
            Paint(rect, Color.black);
            Paint(new Rect(rect.x+1,rect.y+1,76,29), hover ? Green : new Color(.15f,.18f,.17f));
            Paint(new Rect(rect.x+1,rect.y+1,76,1), new Color(.5f,.55f,.54f));
            Print(rect, Keys[i], label, hover ? ScreenBlack : Color.white);
            if (!GUI.Button(rect, GUIContent.none, GUIStyle.none)) continue;
            if (Keys[i] == "CLR") entry = "";
            else if (Keys[i] == "DEL") entry = entry.Length == 0 ? "" : entry.Substring(0,entry.Length-1);
            else EnterDigit(Keys[i][0] - '0');
        }
        bool rejected = Active && messageTime > 0;
        Print(new Rect(0,299,274,27), rejected ? "INVALID CODE   /   RETRY" : "TYPE OR CLICK TO DISABLE", small, rejected ? Alarm : Color.white);
        GUI.EndGroup();
    }
}


