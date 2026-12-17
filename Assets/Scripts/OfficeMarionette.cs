using UnityEngine;
using UnityEngine.InputSystem;

public sealed class OfficeMarionette : MonoBehaviour
{
    [SerializeField] private Transform model;
    [SerializeField] private GameObject riseModel;
    [SerializeField] private bool previewRisePoses = true;
    [SerializeField] private Light[] officeLights;
    [SerializeField, Min(1)] private float rollInterval = 10f;
    [SerializeField] private Vector3[] positions =
    {
        new(-0.15f, -1.51f, 7.02f),
        new(0.22f, -1.51f, 6.54f),
        new(-0.12f, -1.51f, 6.04f),
        new(0, -1.51f, 5.56f)
    };

    private const float FlickerDuration = 0.48f;
    private const int MovementOdds = 4;
    private const float ShutdownWindow = 10f;
    private const float DimmedIntensity = 0.035f;

    private readonly MaintenancePanel panel = new();
    private Transform[] poses;
    private Transform visibleModel;
    private readonly System.Random random = new();
    private float[] intensities;
    private float rollTimer;
    private float flickerTime;
    private float messageTime;
    private int phase;
    private string code;
    private string entry = string.Empty;
    private float secondsLeft;
    private bool Critical => phase == positions.Length;
    public bool Active => phase > 0;
    public bool Dimmed { get; private set; }
    private bool UsePoses => previewRisePoses && poses != null;
    internal float RearPitch => UsePoses ? phase switch
    {
        1 => 21f,
        2 => 10f,
        3 => 3f,
        _ => -36f
    } : -6f;

    private void Awake()
    {
        model.gameObject.SetActive(false);
        if (riseModel) LoadPoses();
        intensities = new float[officeLights.Length];
        rollTimer = rollInterval;
    }

    private void LoadPoses()
    {
        var root = Instantiate(riseModel, model.parent).transform;
        root.SetPositionAndRotation(model.position, model.rotation);
        root.localScale = model.localScale;
        poses = new Transform[positions.Length];
        for (int i = 0; i < poses.Length; i++)
        {
            poses[i] = root.Find($"Rise{i + 1}");
            if (!poses[i])
            {
                Destroy(root.gameObject);
                poses = null;
                return;
            }
            poses[i].gameObject.SetActive(false);
        }
    }

    public bool Tick(float seconds)
    {
        messageTime = Mathf.Max(0, messageTime - seconds);
        UpdateFlicker(seconds);

        if (Critical)
        {
            secondsLeft = Mathf.Max(0, secondsLeft - seconds);
            return secondsLeft <= 0;
        }

        rollTimer -= seconds;
        if (rollTimer > 0) return false;

        rollTimer += rollInterval;
        if (random.Next(MovementOdds) == 0) Advance();
        return false;
    }

    private void Advance()
    {
        if (!Active)
        {
            messageTime = 0;
            code = random.Next(10000).ToString("D4");
        }

        phase++;
        RefreshPose();
        if (Critical) secondsLeft = ShutdownWindow;
        flickerTime = FlickerDuration;
        SetDimmed(true);
    }

    private void LateUpdate()
    {
        if (Active && visibleModel != (UsePoses ? poses[phase - 1] : model)) RefreshPose();
    }

    private void RefreshPose()
    {
        if (visibleModel) visibleModel.gameObject.SetActive(false);
        visibleModel = null;
        if (!Active) return;
        visibleModel = UsePoses ? poses[phase - 1] : model;
        visibleModel.position = positions[phase - 1];
        visibleModel.gameObject.SetActive(true);
    }

    private void UpdateFlicker(float seconds)
    {
        if (flickerTime <= 0) return;

        flickerTime = Mathf.Max(0f, flickerTime - seconds);
        bool firstPulse = flickerTime > 0.36f;
        bool secondPulse = flickerTime > 0.09f && flickerTime < 0.23f;
        SetDimmed(firstPulse || secondPulse);
    }

    private void SetDimmed(bool dim)
    {
        if (dim == Dimmed) return;
        Dimmed = dim;
        for (int i = 0; i < officeLights.Length; i++)
        {
            var lamp = officeLights[i];
            if (!lamp) continue;
            if (dim) intensities[i] = lamp.intensity;
            lamp.intensity = dim ? intensities[i] * DimmedIntensity : intensities[i];
        }
    }

    public void StopFlicker()
    {
        flickerTime = 0;
        SetDimmed(false);
    }

    private void OnDisable() => StopFlicker();

    public void ReadCode(Keyboard keys)
    {
        if (!Active) return;
        if (keys.backspaceKey.wasPressedThisFrame) DeleteDigit();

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

    private void DeleteDigit()
    {
        if (entry.Length > 0) entry = entry.Substring(0, entry.Length - 1);
    }

    private void EnterDigit(int digit)
    {
        messageTime = 0;
        entry += digit.ToString();
        if (entry.Length < code.Length) return;

        bool accepted = entry == code;
        entry = "";
        messageTime = accepted ? 2f : 1f;
        if (!accepted) return;

        secondsLeft = 0;
        phase = 0;
        RefreshPose();
        rollTimer = rollInterval;
        StopFlicker();
    }

    public void DrawPanel(float width, float height, bool facingRear)
    {
        if (!facingRear) return;
        if (!Active)
        {
            if (messageTime > 0) panel.DrawDisabled(width);
            return;
        }

        string key = panel.DrawKeypad(height, code, entry, messageTime > 0);
        if (key == null) return;

        switch (key)
        {
            case "CLR":
                entry = "";
                break;
            case "DEL":
                DeleteDigit();
                break;
            default:
                EnterDigit(key[0] - '0');
                break;
        }
    }
}
