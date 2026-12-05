using System;
using UnityEngine;
using Effect = PassageAnomalies.Effect;

public sealed class CorridorEffects : MonoBehaviour
{
    [Serializable] private class Fixture
    {
        public Transform body, detail;
        public bool inCentralHall;
        [NonSerialized] public Transform pivot;
        [NonSerialized] public Quaternion rest;
        [NonSerialized] public Vector3 basePosition;
        public void Mount(bool aim)
        {
            var a = body.GetComponent<Renderer>().bounds.center;
            var b = detail.GetComponent<Renderer>().bounds.center;
            pivot = new GameObject(body.name + " pivot").transform;
            pivot.SetParent(body.parent, true);
            pivot.position = a;
            basePosition = a;
            pivot.rotation = aim ? Quaternion.LookRotation(b-a,Vector3.up) : Quaternion.identity;
            rest = pivot.rotation;
            body.SetParent(pivot,true);
            detail.SetParent(pivot,true);
        }
    }

    [SerializeField] private Fixture[] lamps, cameras;
    [SerializeField] private Transform playerView;
    [SerializeField] private GameObject door, posters;
    [SerializeField] private GameObject[] doorFrameParts;
    [SerializeField] private Transform[] exits;
    [SerializeField] private Light daylight;
    [SerializeField] private Material unlitLamp;
    private Material[] original;
    private Effect current;
    private bool armed, dark;
    [SerializeField] private GameObject corridorLighting;
    [SerializeField] private Light[] routeLights = Array.Empty<Light>();
    [Serializable] private class EmissiveSurface
    {
        public Renderer renderer;
        public int slot;
        [NonSerialized] private MaterialPropertyBlock saved;
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        public void SetDark(bool value)
        {
            if (!value)
            {
                renderer.SetPropertyBlock(saved, slot);
                return;
            }

            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block, slot);
            saved = null;
            if (block.isEmpty)
                renderer.GetPropertyBlock(block);
            else
            {
                saved = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(saved, slot);
            }
            block.SetColor(Emission, Color.black);
            renderer.SetPropertyBlock(block, slot);
        }
    }

    [SerializeField] private EmissiveSurface[] poweredSurfaces = Array.Empty<EmissiveSurface>();
    private bool[] lightWasEnabled;
    [Header("Освещение и звук")]
    [SerializeField] private AudioClip fluorescentHum;
    [SerializeField, Range(0f, 1f)] private float ventilationVolume = .038f;
    [SerializeField] private AudioClip lampRelayOff;
    private AudioSource humEmitter, relayEmitter;
    private Color ambient, equator, ground;
    private float sunlight;

    private void Awake()
    {
        if (fluorescentHum != null)
        {
            humEmitter = MetroAudioEmitter.Create(transform, "Гул светильников");
            humEmitter.clip = fluorescentHum;
            humEmitter.loop = true;
            humEmitter.volume = 0f;
        }
        if (lampRelayOff != null)
            relayEmitter = MetroAudioEmitter.Create(transform, "Реле освещения");
        lightWasEnabled = new bool[routeLights.Length];
        original = new Material[lamps.Length];
        for (int i=0;i<lamps.Length;i++)
        {
            lamps[i].Mount(false);
            original[i]=lamps[i].detail.GetComponent<Renderer>().sharedMaterial;
        }
        foreach(var cameraRig in cameras) cameraRig.Mount(true);
    }

    public void Apply(Effect effect)
    {
        if (dark) SetDark(false);
        current = effect;
        armed = false;
        door.SetActive(effect != Effect.MissingDoor);
        foreach (var part in doorFrameParts) part.SetActive(effect != Effect.MissingDoor);
        posters.SetActive(effect == Effect.Posters);
        for(int i=0;i<lamps.Length;i++)
        {
            var f=lamps[i];
            f.pivot.position=f.basePosition;
            f.pivot.rotation=f.rest;
            if(effect == Effect.CrookedLights && f.inCentralHall)
            {
                f.pivot.position += Vector3.down*.14f;
                f.pivot.rotation = Quaternion.Euler(i%2==0?17:-15, i%3*13, i%2==0?-12:16)*f.rest;
            }
        }
        foreach(var rig in cameras) rig.pivot.rotation=rig.rest;
    }

    private void LateUpdate()
    {
        if(Time.deltaTime<=0f) return;
        if (humEmitter != null && !dark)
        {
            if (!humEmitter.isPlaying)
                humEmitter.Play();
            float interior = 1f - Mathf.InverseLerp(2.45f, 4.0f, playerView.position.y);
            humEmitter.volume = Mathf.MoveTowards(humEmitter.volume, ventilationVolume * interior, .40f * Time.deltaTime);
        }
        if(current == Effect.Watching)
            foreach(var rig in cameras)
            {
                var look=Quaternion.LookRotation(playerView.position-rig.pivot.position,Vector3.up);
                rig.pivot.rotation=Quaternion.RotateTowards(rig.pivot.rotation,look,150f*Time.deltaTime);
            }
        if(current != Effect.Blackout || dark) return;
        float nearest=float.MaxValue;
        foreach(var exit in exits)
            nearest=Mathf.Min(nearest,Vector3.ProjectOnPlane(playerView.position-exit.position,Vector3.up).magnitude);
        if(nearest>8f) armed=true;
        if(armed && nearest<6.5f) SetDark(true);
    }

    private void SetDark(bool value)
    {
        dark=value;
        if (value)
        {
            if (humEmitter != null)
            {
                humEmitter.Stop();
                humEmitter.volume = 0f;
            }
            if (relayEmitter != null)
                relayEmitter.PlayOneShot(lampRelayOff, .37f);
        }
        if(value){ambient=RenderSettings.ambientSkyColor; equator=RenderSettings.ambientEquatorColor; ground=RenderSettings.ambientGroundColor; sunlight=daylight.intensity;}
        for (int i = 0; i < routeLights.Length; i++)
        {
            if (value) lightWasEnabled[i] = routeLights[i].enabled;
            routeLights[i].enabled = !value && lightWasEnabled[i];
        }
        foreach (var surface in poweredSurfaces) surface.SetDark(value);
        corridorLighting.SetActive(!value);
        RenderSettings.ambientEquatorColor=value?equator*.16f:equator;
        RenderSettings.ambientGroundColor=value?ground*.16f:ground;
        RenderSettings.ambientSkyColor=value?ambient*.16f:ambient;
        daylight.intensity=value?sunlight*.18f:sunlight;
        for(int i=0;i<lamps.Length;i++)
            lamps[i].detail.GetComponent<Renderer>().sharedMaterial=value?unlitLamp:original[i];
    }

    private void OnDisable()
    {
        if (dark)
            SetDark(false);
        if (humEmitter != null)
        {
            humEmitter.Stop();
            humEmitter.volume = 0f;
        }
    }
}
