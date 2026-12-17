using UnityEngine;

[DisallowMultipleComponent]
public sealed class NightSoundscape : MonoBehaviour
{
    private const float FullVolumeRadius = 3f;
    private const float DistanceFalloff = 0.13f;
    private const float MinPanDistance = 5f;
    private const float MaxPan = 0.8f;
    private const float FeedChangeGain = 0.72f;

    [Header("Office")]
    [SerializeField] private AudioClip ambience;
    [SerializeField] private AudioClip monitorUp;
    [SerializeField] private AudioClip feedChange;

    [Header("Movement")]
    [SerializeField] private AudioClip freddySteps;

    [Header("Levels")]
    [Range(0, 1)] [SerializeField] private float roomLevel = 0.095f;
    [Range(0, 1)] [SerializeField] private float monitorLevel = 0.31f;
    [Range(0, 1)] [SerializeField] private float stepLevel = 0.78f;

    private AudioSource room, monitor, footsteps;
    private NightIntruder freddy;
    private Vector3 office, right;

    private AudioSource NewSource(AudioClip clip = null)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.clip = clip;
        return source;
    }

    private void Awake()
    {
        office = transform.position;
        right = transform.right;
        room = NewSource(ambience);
        room.loop = true;
        room.volume = roomLevel;
        monitor = NewSource();
        footsteps = NewSource(freddySteps);
    }

    private void Start()
    {
        if (!freddySteps || !TryGetComponent(out SurveillanceMonitor view)) return;
        freddy = System.Array.Find(view.Intruders, actor => actor.Name == "Freddy");
        if (freddy != null) freddy.Moved += PlayFootsteps;
    }

    private void PlayFootsteps()
    {
        if (!isActiveAndEnabled) return;

        Vector3 delta = freddy.Actor.position - office;
        delta.y = 0; 
        float distance = delta.magnitude;
        float beyondRadius = Mathf.Max(0f, distance - FullVolumeRadius);
        float pan = Vector3.Dot(delta, right) / Mathf.Max(MinPanDistance, distance);

        footsteps.volume = stepLevel / (1f + DistanceFalloff * beyondRadius);
        footsteps.panStereo = Mathf.Clamp(pan, -MaxPan, MaxPan);
        footsteps.Play();
    }

    public void OpenMonitor()
    {
        if (isActiveAndEnabled) monitor.PlayOneShot(monitorUp, monitorLevel);
    }

    public void ChangeFeed()
    {
        if (!isActiveAndEnabled) return;
        monitor.Stop();
        monitor.PlayOneShot(feedChange, monitorLevel * FeedChangeGain);
    }

    private void OnEnable()
    {
        if (room.clip) room.Play();
    }

    private void OnDisable()
    {
        room.Stop();
        monitor.Stop();
        footsteps.Stop();
    }

    private void OnDestroy()
    {
        if (freddy != null) freddy.Moved -= PlayFootsteps;
    }
}
