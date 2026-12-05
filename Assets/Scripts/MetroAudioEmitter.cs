using UnityEngine;

public static class MetroAudioEmitter
{
    public static AudioSource Create(Transform anchor, string label, float near = 0f, float range = 0f)
    {
        var emitter = new GameObject(label);
        emitter.transform.SetParent(anchor, false);
        var source = emitter.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.dopplerLevel = 0f;
        if (range > 0f)
        {
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = near;
            source.maxDistance = range;
        }
        return source;
    }
}
