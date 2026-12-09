using System;
using System.Collections;
using UnityEngine;

public class ServiceDoorEvent : MonoBehaviour
{
    [SerializeField] private ZombieSpawner spawner;
    [SerializeField] private Transform doorHinge;
    [SerializeField] private Transform spawnPointsRoot;
    [SerializeField, Min(1)] private int triggerAfterKills = 5;
    [SerializeField] private float openingAngle = -95f;
    [SerializeField, Min(0.1f)] private float openingDuration = 0.9f;

    private Quaternion closedRotation;
    private AudioSource knockSource;
    private AudioClip knockClip;

    public event Action Opened;

    public bool HasStarted { get; private set; }
    public bool IsOpen { get; private set; }
    public int TriggerAfterKills => triggerAfterKills;
    public Transform SpawnPointsRoot => spawnPointsRoot;
    public bool IsConfigured => doorHinge != null &&
        spawnPointsRoot != null && spawnPointsRoot.childCount > 0;

    private void Awake()
    {
        if (doorHinge != null)
            closedRotation = doorHinge.localRotation;

        knockSource = GetComponent<AudioSource>();

        if (knockSource == null)
            knockSource = gameObject.AddComponent<AudioSource>();

        knockSource.playOnAwake = false;
        knockSource.loop = false;
        knockSource.spatialBlend = 1f;
        knockSource.rolloffMode = AudioRolloffMode.Linear;
        knockSource.minDistance = 2f;
        knockSource.maxDistance = 45f;
        knockSource.volume = 0.9f;
        knockClip = CreateKnock();
    }

    public void Begin()
    {
        if (HasStarted || !IsConfigured || !isActiveAndEnabled)
            return;

        HasStarted = true;
        StartCoroutine(OpenRoutine());
    }

    private bool CanContinue()
    {
        return spawner != null && !spawner.IsFinished;
    }

    private IEnumerator OpenRoutine()
    {
        for (int knock = 0; knock < 3; knock++)
        {
            if (!CanContinue())
                yield break;

            knockSource.PlayOneShot(knockClip);
            float elapsed = 0f;

            while (elapsed < 0.18f)
            {
                if (!CanContinue())
                    yield break;

                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / 0.18f);
                float shake = Mathf.Sin(progress * Mathf.PI * 4f)
                    * (1f - progress) * 1.2f;

                doorHinge.localRotation = closedRotation *
                    Quaternion.Euler(0f, shake, 0f);

                yield return null;
            }

            doorHinge.localRotation = closedRotation;
            yield return new WaitForSeconds(0.22f);
        }

        yield return new WaitForSeconds(0.6f);

        Quaternion openRotation = closedRotation *
            Quaternion.Euler(0f, openingAngle, 0f);

        float duration = Mathf.Max(0.1f, openingDuration);
        float openingTime = 0f;

        while (openingTime < duration)
        {
            if (!CanContinue())
                yield break;

            openingTime += Time.deltaTime;
            float progress = Mathf.SmoothStep(
                0f, 1f, Mathf.Clamp01(openingTime / duration)
            );

            doorHinge.localRotation = Quaternion.Slerp(
                closedRotation, openRotation, progress
            );

            yield return null;
        }

        doorHinge.localRotation = openRotation;

        // Allow stationary obstacle carving to update after the leaf stops.
        yield return new WaitForSeconds(0.6f);

        if (!CanContinue())
            yield break;

        IsOpen = true;
        Opened?.Invoke();
    }

    private AudioClip CreateKnock()
    {
        const int sampleRate = 22050;
        float[] samples = new float[(int)(sampleRate * 0.16f)];
        System.Random noise = new System.Random(17);

        for (int i = 0; i < samples.Length; i++)
        {
            float time = (float)i / sampleRate;
            float attack = Mathf.Clamp01(time / 0.002f);
            float envelope = attack * Mathf.Exp(-time * 28f);
            float tone = Mathf.Sin(time * Mathf.PI * 2f * 125f);
            float click = (float)(noise.NextDouble() * 2.0 - 1.0);
            samples[i] = (tone * 0.7f + click * 0.3f) * envelope * 0.8f;
        }

        AudioClip clip = AudioClip.Create(
            "ServiceDoorKnock", samples.Length, 1, sampleRate, false
        );

        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        if (knockSource != null)
            knockSource.Stop();
    }

    private void OnDestroy()
    {
        if (knockClip != null)
            Destroy(knockClip);
    }
}
