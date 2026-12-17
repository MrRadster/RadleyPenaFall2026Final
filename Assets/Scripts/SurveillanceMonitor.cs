using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Camera))]
public sealed class SurveillanceMonitor : MonoBehaviour
{
    private const string OfficeScene = "Assets/Scenes/SampleScene.unity";
    private const float FeedFieldOfView = 65f;

    [System.Serializable]
    public struct Feed
    {
        public string id, room;
        public Vector3 position, target;
        public Vector2 map;
        public bool audioOnly;

        public Feed(string id, string room, Vector3 position, Vector3 target, Vector2 map, bool audioOnly = false)
        {
            this.id = id;
            this.room = room;
            this.position = position;
            this.target = target;
            this.map = map;
            this.audioOnly = audioOnly;
        }
    }

    [SerializeField] private Feed[] feeds =
    {
        new("1A", "Show Stage", new(2, 1.4f, -19), new(-0.3f, 0.1f, -25), new(120, 16)),
        new("1B", "Dining Area", new(-6, 1.9f, -10), new(2, -0.5f, -18), new(120, 64)),
        new("1C", "Pirate Cove", new(4, 1.5f, -10), new(8, 0.2f, -9.5f), new(58, 114)),
        new("2A", "West Hall", new(4.7f, 1.8f, -3), new(4.7f, 0, 4), new(75, 215)),
        new("2B", "West Hall Corner", new(4.7f, 1.8f, 6), new(4.7f, 0, 1), new(75, 264)),
        new("3", "Supply Closet", new(6.7f, 1.6f, -3.1f), new(8, -0.4f, -4.5f), new(14, 180)),
        new("4A", "East Hall", new(-4.7f, 1.8f, -3), new(-4.7f, 0, 4), new(184, 215)),
        new("4B", "East Hall Corner", new(-4.7f, 1.8f, 6), new(-4.7f, 0, 1), new(184, 264)),
        new("5", "Dining Aisle", new(-0.3f, 2.1f, -11.7f), new(-1.38f, -0.18f, -16.5f), new(12, 66)),
        new("6", "Kitchen", new(-11, 1.8f, 0), new(-11, 0, -2), new(239, 158), true),
        new("7", "Restrooms", new(-17, 1.7f, -19), new(-21, 0, -23), new(238, 75))
    };

    private readonly NightShift shift = new();
    private readonly NightHud hud = new();
    private NightIntruder[] intruders = Array.Empty<NightIntruder>();
    private OfficeDoorPanel[] panels;
    private OfficeLook look;
    private OfficeMarionette marionette;
    private NightSoundscape soundscape;
    private Camera view;
    private Pose officePose;
    private float officeFov;
    private float switchTime;
    private int channel;
    private bool raised;
    private bool usingPanel;
    private string outcome;

    internal NightIntruder[] Intruders => intruders;
    private bool FacingRear => !raised && look.FacingRear;
    private bool PanelOpen => FacingRear && marionette && marionette.Active;

    private string WatchedFeed
    {
        get
        {
            if (!raised || feeds[channel].audioOnly) return null;

            string id = feeds[channel].id;
            return id == "5" ? "1B" : id;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ConnectOfficeMonitor()
    {
        SceneManager.sceneLoaded -= OnOfficeLoaded;
        SceneManager.sceneLoaded += OnOfficeLoaded;
    }

    private static void OnOfficeLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != OfficeScene) return;

        var camera = Camera.main;
        if (camera && camera.gameObject.scene == scene && !camera.TryGetComponent<SurveillanceMonitor>(out _))
            camera.gameObject.AddComponent<SurveillanceMonitor>();
    }

    private void Awake()
    {
        view = GetComponent<Camera>();
        marionette = GetComponent<OfficeMarionette>();
        soundscape = GetComponent<NightSoundscape>();
        panels = OfficeDoorPanel.InstallPair(GameObject.Find("FNAF1Map_Unity"));
        look = new OfficeLook(view, panels);
        if (panels.Length == 2)
            intruders = NightIntruder.Create(panels[0], panels[1]);
    }

    private void Update()
    {
        if (outcome != null) return;

        AdvanceNight(Time.unscaledDeltaTime);
        if (outcome != null || Keyboard.current == null) return;

        HandleInput(Keyboard.current);
    }

    private void AdvanceNight(float seconds)
    {
        shift.Advance(seconds, raised);
        if (shift.Complete)
        {
            FinishNight("6 AM   /   Shift complete");
            return;
        }

        if (marionette && marionette.Tick(seconds))
        {
            FinishNight("The Marionette caught you");
            return;
        }

        string watched = WatchedFeed;
        foreach (var intruder in intruders)
        {
            if (!intruder.Tick(seconds, watched)) continue;

            FinishNight(intruder.Name + " entered the office");
            return;
        }
    }

    private void HandleInput(Keyboard keys)
    {
        if (keys.tabKey.wasPressedThisFrame || (raised && keys.escapeKey.wasPressedThisFrame))
            Toggle();

        if (raised)
        {
            if (keys.rightArrowKey.wasPressedThisFrame) Tune((channel + 1) % feeds.Length);
            if (keys.leftArrowKey.wasPressedThisFrame) Tune((channel + feeds.Length - 1) % feeds.Length);
            return;
        }

        look.Update(keys, marionette, Time.deltaTime);
        if (marionette && FacingRear) marionette.ReadCode(keys);
        if (usingPanel != PanelOpen) SyncCursor();
    }

    private void Toggle()
    {
        if (raised)
        {
            Lower();
            return;
        }

        if (!look.CanRaiseMonitor || feeds.Length == 0) return;

        officePose = new Pose(transform.position, transform.rotation);
        officeFov = view.fieldOfView;
        raised = true;
        if (soundscape) soundscape.OpenMonitor();
        SyncCursor();
        Tune(channel);
    }

    private void Lower()
    {
        raised = false;
        SyncCursor();
        transform.SetPositionAndRotation(officePose.position, officePose.rotation);
        view.fieldOfView = officeFov;
    }

    private void Tune(int index)
    {
        if (soundscape && index != channel) soundscape.ChangeFeed();

        channel = index;
        Feed feed = feeds[index];
        transform.SetPositionAndRotation(feed.position, Quaternion.LookRotation(feed.target - feed.position));
        view.fieldOfView = FeedFieldOfView;
        switchTime = Time.unscaledTime;
    }

    private void FinishNight(string message)
    {
        if (raised) Lower();
        if (marionette) marionette.StopFlicker();
        if (soundscape) soundscape.enabled = false;
        outcome = message;
        SyncCursor();
    }

    private void SyncCursor()
    {
        usingPanel = PanelOpen;
        bool free = raised || usingPanel || outcome != null;
        Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = free;
    }

    private void OnEnable() => SyncCursor();

    private void OnApplicationFocus(bool focused)
    {
        if (focused && isActiveAndEnabled) SyncCursor();
    }

    private void OnDisable()
    {
        if (raised) Lower();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnGUI()
    {
        if (outcome != null)
        {
            if (hud.DrawResult(outcome)) SceneManager.LoadScene(gameObject.scene.name);
            return;
        }

        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        if (scale <= 0) return;

        var previous = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float width = Screen.width / scale;
        float height = Screen.height / scale;

        if (raised)
        {
            int selection = hud.DrawMonitor(width, height, feeds, channel, switchTime);
            if (selection >= 0) Tune(selection);
            if (marionette && marionette.Dimmed) hud.DrawBlackout(width, height);
        }
        else if (!PanelOpen)
        {
            hud.DrawCrosshair(width, height);
        }

        if (marionette) marionette.DrawPanel(width, height, FacingRear);
        hud.DrawStatus(width, height, shift);
        if (hud.DrawMonitorButton(width, height, raised, look.CanRaiseMonitor)) Lower();
        GUI.matrix = previous;
    }
}
