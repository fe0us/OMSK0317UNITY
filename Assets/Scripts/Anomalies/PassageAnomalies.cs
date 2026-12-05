using UnityEngine;

public sealed class PassageAnomalies : MonoBehaviour
{
    public enum Effect
    {
        Normal,
        OpenShutter,
        DoorHandle,
        ReverseClock,
        Blackout,
        MissingDoor,
        Posters = 7, // Keep the IDs used by the scene's serialized anomaly variants.
        Watching,
        CrookedLights,
        GrowingPrints,
        EyePoster,
        SlidingPoster,
        LargePrints,
        ColoredLights,
        Passenger,
        UpsideDown,
        Footprints,
        CeilingBench,
        Locks,
        MiniKiosks,
        Handles,
        Bins,
        CameraCluster
    }
    [SerializeField] private StationProps station;
    [SerializeField] private OmskMetroRoute.EyePosterTracking eyePoster;
    [SerializeField] private CorridorEffects corridor;
    [SerializeField] private Transform hour, minute, second;
    [SerializeField] private Transform shutterCloth, shutterRail, handle;
    [SerializeField, Range(.03f,.4f)] private float shutterGap = .18f;
    [SerializeField, Range(5f,45f)] private float handleAngle = 26f;
    [Header("Часы и служебная дверь")]
    [SerializeField] private AudioClip[] clockTicks;
    [SerializeField] private AudioClip[] handleRattles;
    public Effect Current { get; private set; }

    private AudioSource clockEmitter, handleEmitter;
    private int tickIndex;

    private Quaternion hourStart, minuteStart, secondStart, handleStart;
    private Vector3 clothStart, railStart, clothScale;
    private float clothHeight, attemptTime;
    private double elapsed;
    private int clothVerticalAxis;

    private void Awake()
    {
        if (clockTicks != null && clockTicks.Length > 0)
        {
            clockEmitter = MetroAudioEmitter.Create(second.parent, "Механизм часов", .55f, 6f);
            clockEmitter.transform.position = second.position;
        }
        if (handleRattles != null && handleRattles.Length > 0)
            handleEmitter = MetroAudioEmitter.Create(handle, "Ручка служебной двери", .7f, 8f);

        hourStart = hour.rotation;
        minuteStart = minute.rotation;
        secondStart = second.rotation;
        handleStart = handle.rotation;
        railStart = shutterRail.position;
        clothStart = shutterCloth.position;
        clothScale = shutterCloth.localScale;
        clothTop = shutterCloth.GetComponent<Renderer>().bounds.max.y;
        clothHeight = shutterCloth.GetComponent<Renderer>().bounds.size.y;
        Vector3 up = shutterCloth.InverseTransformDirection(Vector3.up);
        clothVerticalAxis = Mathf.Abs(up.x) > .9f ? 0 : Mathf.Abs(up.y) > .9f ? 1 : 2;
    }

    public void SetEffect(Effect effect)
    {
        Current = effect;
        corridor.Apply(effect);
        station.Apply(effect);
        eyePoster.SetTracking(effect == Effect.EyePoster, effect == Effect.SlidingPoster);
        attemptTime = 0f;
        handle.rotation = handleStart;
        float gap = effect == Effect.OpenShutter ? shutterGap : 0f;
        var scale = clothScale;
        scale[clothVerticalAxis] *= 1f - gap / clothHeight;
        shutterCloth.localScale = scale;
        shutterCloth.position = clothStart;
        // Hold the top edge fixed while the bottom rail rises.
        float top = shutterCloth.GetComponent<Renderer>().bounds.max.y;
        shutterCloth.position += Vector3.up * (clothTop - top);
        shutterRail.position = railStart + Vector3.up * gap;
    }

    private float clothTop;


    private void Update()
    {
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f)
            return;

        double previousSecond = elapsed;
        elapsed += deltaTime * (Current == Effect.ReverseClock ? -1 : 1);
        if (clockEmitter != null && System.Math.Floor(previousSecond) != System.Math.Floor(elapsed))
        {
            AudioClip tick = clockTicks[tickIndex];
            tickIndex = (tickIndex + 1) % clockTicks.Length;
            if (tick != null)
                clockEmitter.PlayOneShot(tick, .22f);
        }
        second.rotation = Quaternion.AngleAxis((float)(elapsed % 60) * 6f, Vector3.left) * secondStart;
        minute.rotation = Quaternion.AngleAxis((float)(elapsed % 3600) * .1f, Vector3.left) * minuteStart;
        hour.rotation = Quaternion.AngleAxis((float)(elapsed % 43200) / 120f, Vector3.left) * hourStart;
        if (Current != Effect.DoorHandle) return;
        const float attemptPeriod = 2.85f;
        float previousAttempt = attemptTime;
        float end = attemptTime + deltaTime;
        attemptTime = Mathf.Repeat(end, attemptPeriod);
        if (handleEmitter != null)
        {
            PlayHandleStroke(previousAttempt, end, attemptPeriod, .05f, 0, .49f);
            PlayHandleStroke(previousAttempt, end, attemptPeriod, .37f, 1, .34f);
            PlayHandleStroke(previousAttempt, end, attemptPeriod, 1.22f, 2, .44f);
        }
        float press = Stroke(attemptTime,.05f,.26f) + .75f * Stroke(attemptTime,.37f,.19f)
                    + .9f * Stroke(attemptTime,1.22f,.33f);
        handle.rotation = Quaternion.AngleAxis(handleAngle * press, Vector3.left) * handleStart;
    }

    private void PlayHandleStroke(float start, float end, float period, float cue, int strike, float volume)
    {
        if (cue < start)
            cue += period;
        if (cue >= end)
            return;
        AudioClip clip = handleRattles[strike % handleRattles.Length];
        if (clip != null)
            handleEmitter.PlayOneShot(clip, volume);
    }

    private static float Stroke(float t,float start,float duration)
    {
        float phase = Mathf.Clamp01((t-start)/duration);
        return Mathf.Sin(Mathf.PI * phase);
    }
}
