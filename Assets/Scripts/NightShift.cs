using UnityEngine;

internal sealed class NightShift
{
    private const float SecondsPerHour = 60f;
    private const float Duration = 6 * SecondsPerHour;
    private const float OfficeDrain = 0.16f;
    private const float MonitorDrain = 0.30f;

    private float elapsed;

    public float Power { get; private set; } = 100f;
    public bool Complete => elapsed >= Duration;
    public int Hour => elapsed < SecondsPerHour ? 12 : Mathf.FloorToInt(elapsed / SecondsPerHour);

    public void Advance(float seconds, bool monitorRaised)
    {
        float step = Mathf.Min(seconds, Duration - elapsed);
        elapsed += step;

        float drain = monitorRaised ? MonitorDrain : OfficeDrain;
        Power = Mathf.Max(0f, Power - step * drain);
    }
}
