using UnityEngine;

[DisallowMultipleComponent]
public sealed class ExteriorAmbience : MonoBehaviour
{
    [SerializeField] private Transform viewer;
    [SerializeField] private AudioClip streetA;
    [SerializeField] private AudioClip streetB;
    [SerializeField] private AudioClip wind;
    [SerializeField, Range(0f, 1f)] private float streetVolume = .25f;
    [SerializeField, Range(0f, 1f)] private float windVolume = .13f;

    private AudioSource firstStreet;
    private AudioSource secondStreet;
    private AudioSource windSource;

    private void Awake()
    {
        firstStreet = Setup(streetA, "Улица у входа А");
        secondStreet = Setup(streetB, "Улица у входа Б");
        windSource = Setup(wind, "Ветер на улице");
    }

    private AudioSource Setup(AudioClip clip, string label)
    {
        if (clip == null)
            return null;

        AudioSource source = MetroAudioEmitter.Create(transform, label);
        source.clip = clip;
        source.loop = true;
        source.volume = 0f;
        return source;
    }

    private void Update()
    {
        if (viewer == null || Time.deltaTime <= 0f)
            return;

        Vector3 position = viewer.position;
        float outside = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.65f, 4.12f, position.y));
        float sideB = Mathf.InverseLerp(-8f, 8f, position.z);
        Fade(firstStreet, outside * streetVolume * (1f - sideB));
        Fade(secondStreet, outside * streetVolume * sideB);
        Fade(windSource, outside * windVolume);
    }

    private static void Fade(AudioSource source, float target)
    {
        if (source == null)
            return;
        if (target > 0f && !source.isPlaying)
            source.Play();
        source.volume = Mathf.MoveTowards(source.volume, target, .36f * Time.deltaTime);
        if (source.volume <= 0f && source.isPlaying)
            source.Stop();
    }
}
