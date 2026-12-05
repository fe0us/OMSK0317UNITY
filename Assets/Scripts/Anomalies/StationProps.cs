using UnityEngine;
using OmskMetroPassenger;
using Effect = PassageAnomalies.Effect;

public sealed class StationProps : MonoBehaviour
{
    [System.Serializable] private class Variant
    {
        public Effect effect;
        public GameObject additions;
        public GameObject[] originals;
    }
    [SerializeField] private Variant[] variants;
    [SerializeField] private PassengerHeadMotion passenger;
    [SerializeField] private Transform[] prints;
    [SerializeField] private Light[] lights;
    [SerializeField] private Renderer[] diffusers;
    private Vector3[] scale;
    private Quaternion[] rotation;
    private Color[] lightColors;
    private Effect current;
    private float growth;

    private void Awake()
    {
        scale = new Vector3[prints.Length]; rotation = new Quaternion[prints.Length];
        for(int i=0;i<prints.Length;i++){ scale[i]=prints[i].localScale; rotation[i]=prints[i].rotation; }
        lightColors = new Color[lights.Length];
        for(int i=0;i<lights.Length;i++) lightColors[i]=lights[i].color;
    }

    public void Apply(Effect next)
    {
        foreach(var v in variants)
        {
            bool active = next==v.effect;
            v.additions.SetActive(active);
            foreach(var o in v.originals) o.SetActive(!active);
        }
        passenger.ResetHeadTurn();
        passenger.motion=next==Effect.Passenger? PassengerHeadMotion.MotionMode.OnGaze : PassengerHeadMotion.MotionMode.Manual;
        for(int i=0;i<prints.Length;i++)
        {
            prints[i].localScale=scale[i]*(next==Effect.LargePrints?1.8f:1f);
            prints[i].rotation=rotation[i];
        }
        if(next==Effect.UpsideDown) prints[0].Rotate(Vector3.right,180f,Space.World);
        if(next==Effect.ColoredLights || current==Effect.ColoredLights)
        {
            var block=new MaterialPropertyBlock();
            block.SetColor("_Color",new Color(.66f,.25f,.19f));block.SetColor("_EmissionColor",new Color(1f,.14f,.065f));
            foreach(var r in diffusers)r.SetPropertyBlock(next==Effect.ColoredLights?block:null);
            for(int i=0;i<lights.Length;i++)lights[i].color=next==Effect.ColoredLights?new Color(1f,.24f,.13f):lightColors[i];
        }
        current=next;growth=0f;
    }

    private void Update()
    {
        if(current!=Effect.GrowingPrints)return;
        // Start growing in sight, so the change can be observed even after a slow approach.
        if(growth==0f && Vector3.Distance(Camera.main.transform.position,prints[0].position)>9f)return;
        growth=Mathf.Min(1f,growth+Time.deltaTime*.18f);
        for(int i=0;i<prints.Length;i++)prints[i].localScale=scale[i]*(1f+.78f*growth);
    }
}
