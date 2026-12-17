using UnityEngine;

public sealed class NightIntruder
{
    private const int Stage = -1;
    private const float MinMoveDelay = 13f;
    private const float MaxMoveDelay = 23f;
    private const float WatchDuration = 3f;
    private const float FreddyAttackDelay = 2.5f;
    private const float FreddyReopenDelay = 1.5f;
    private const float MinAttackDelay = 3.5f;
    private const float MaxAttackDelay = 5.5f;

    public readonly struct Stop
    {
        public readonly string feed;
        public readonly Vector3 feet;

        public Stop(string feed, float x, float z)
        {
            this.feed = feed;
            feet = new Vector3(x, -1.51f, z);
        }
    }

    public static NightIntruder[] Create(OfficeDoorPanel left, OfficeDoorPanel right)
    {
        return new[]
        {
            new NightIntruder("Bonnie", "toybonnieV2 (1)", left, 24, false,
                new Stop("1B", 1, -16),
                new Stop("3", 7.8f, -4.5f),
                new Stop("2A", 4.5f, 0.6f),
                new Stop("2B", 4.5f, 3.6f),
                new Stop(null, 3.25f, 5.45f)),

            new NightIntruder("Chica", "T.Chica", right, 33, false,
                new Stop("1B", -2.7f, -17),
                new Stop("7", -20, -22),
                new Stop("6", -10, -2),
                new Stop("4A", -4.8f, 1),
                new Stop(null, -3.85f, 5.15f)),

            new NightIntruder("Freddy", "Toy freddy", right, 47, true,
                new Stop("1B", 2.4f, -16.5f),
                new Stop("4A", -4.6f, 2.8f),
                new Stop("4B", -4.6f, 3.9f),
                new Stop(null, -4f, 5.95f))
        };
    }

    public string Name { get; }
    internal Transform Actor => actor;
    internal string Location => phase == Stage ? "Stage" : route[phase].feed ?? "Door";
    internal event System.Action Moved;
    private bool AtDoor => phase == route.Length - 1;

    private readonly Transform actor;
    private readonly OfficeDoorPanel door;
    private readonly Stop[] route;
    private readonly Vector3 home, pivotOffset;
    private readonly Quaternion homeRotation;
    private readonly bool persistent;
    private int phase = Stage;
    private float remaining, observed;

    private NightIntruder(string name, string root, OfficeDoorPanel door, float delay, bool persistent, params Stop[] route)
    {
        Name = name;
        actor = GameObject.Find(root).transform;
        home = actor.position;
        homeRotation = actor.rotation;
        pivotOffset = home - FindFeet(actor);
        this.door = door;
        this.persistent = persistent;
        this.route = route;
        remaining = delay;
    }

    private static Vector3 FindFeet(Transform root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
        {
            if (renderer.enabled) bounds.Encapsulate(renderer.bounds);
        }
        return new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
    }

    public bool Tick(float dt, string watchedFeed)
    {
        if (AtDoor) return TickDoor(dt);

        if (persistent && phase != Stage && watchedFeed == route[phase].feed)
        {
            observed += dt;
            if (observed >= WatchDuration) MoveTo(phase - 1);
            return false;
        }

        observed = 0;
        remaining -= dt;
        if (remaining <= 0) MoveTo(phase + 1);
        return false;
    }

    private bool TickDoor(float seconds)
    {
        if (persistent && door.IsClosed)
        {
            remaining = FreddyReopenDelay;
            return false;
        }

        remaining -= seconds;
        if (remaining > 0) return false;
        if (!door.IsClosed) return true;

        MoveTo(Stage);
        return false;
    }

    private void MoveTo(int next)
    {
        phase = next;
        observed = 0;
        remaining = Random.Range(MinMoveDelay, MaxMoveDelay);
        if (AtDoor)
            remaining = persistent ? FreddyAttackDelay : Random.Range(MinAttackDelay, MaxAttackDelay);

        PlaceActor();
        Moved?.Invoke();
    }

    private void PlaceActor()
    {
        if (phase == Stage)
        {
            actor.SetPositionAndRotation(home, homeRotation);
            return;
        }

        Vector3 feet = route[phase].feet;
        Quaternion facing = homeRotation;
        if (AtDoor)
        {
            float turn = feet.x > 0 ? -90f : 90f;
            facing = Quaternion.Euler(0, turn, 0) * homeRotation;
        }

        actor.SetPositionAndRotation(feet + pivotOffset, facing);
    }
}
