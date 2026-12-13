using UnityEngine;
using UnityEngine.UI;

public class CombatFeedback : MonoBehaviour
{
    private static CombatFeedback instance;
    private readonly AudioSource[] voices = new AudioSource[8];
    private readonly ParticleSystem[] bursts = new ParticleSystem[4];
    private AudioClip throwClip;
    private AudioClip hitClip;
    private AudioClip surfaceClip;
    private AudioClip hurtClip;
    private AudioClip pickupClip;
    private AudioClip panelClip;
    private AudioClip gateClip;
    private AudioClip deliveryClip;
    private Material burstMaterial;
    private Health playerHealth;
    private GameObject markerCanvas;
    private CanvasGroup marker;
    private float markerUntil;
    private int nextVoice;
    private int nextBurst;

    public static void Initialize(Health health)
    {
        if (instance != null)
            return;

        GameObject host = new GameObject("CombatFeedback");
        instance = host.AddComponent<CombatFeedback>();
        instance.playerHealth = health;
        if (health != null)
            health.Damaged += instance.PlayHurt;
    }

    private void Awake()
    {
        throwClip = CreateSound("BagWhoosh", 0.18f, 0);
        hitClip = CreateSound("BagZombieImpact", 0.16f, 1);
        surfaceClip = CreateSound("BagSurfaceImpact", 0.13f, 2);
        hurtClip = CreateSound("CourierHurt", 0.23f, 3);
        pickupClip = CreateInteractionSound("MedkitPickup", 0.42f, 0);
        panelClip = CreateInteractionSound("ControlPanelConfirm", 0.24f, 1);
        gateClip = CreateInteractionSound("GateHinge", 1.1f, 2);
        deliveryClip = CreateInteractionSound("OrderDelivered", 0.72f, 3);
        for (int i = 0; i < voices.Length; i++)
        {
            GameObject voice = new GameObject("EffectVoice" + i);
            voice.transform.SetParent(transform, false);
            AudioSource source = voice.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 3f;
            source.maxDistance = 24f;
            source.ignoreListenerPause = false;
            voices[i] = source;
        }

        Shader shader = Resources.Load<Shader>("BagImpact");
        if (shader != null)
        {
            burstMaterial = new Material(shader);
            for (int i = 0; i < bursts.Length; i++)
                bursts[i] = CreateBurst(i);
        }

        BuildMarker();
    }

    public static void Throw(Vector3 position)
    {
        if (instance != null)
            instance.Play(instance.throwClip, position, 0.22f, 0.25f);
    }

    public static void Impact(Vector3 position, Vector3 normal, bool enemy, bool lethal)
    {
        if (instance == null)
            return;

        instance.Play(enemy ? instance.hitClip : instance.surfaceClip,
            position, enemy ? 0.40f : 0.24f, 0.85f, lethal ? 0.87f : 1f);
        ParticleSystem burst = instance.bursts[instance.nextBurst];
        instance.nextBurst = (instance.nextBurst + 1) % instance.bursts.Length;
        if (burst != null)
        {
            burst.transform.position = position + normal * 0.035f;
            burst.transform.rotation = Quaternion.LookRotation(
                normal.sqrMagnitude > 0.001f ? normal : Vector3.up);
            ParticleSystem.MainModule main = burst.main;
            main.startColor = enemy
                ? new Color(0.48f, 1f, 0.66f, 0.9f)
                : new Color(0.85f, 0.76f, 0.57f, 0.7f);
            burst.Play();
            burst.Emit(enemy ? 10 : 6);
        }

        if (enemy)
        {
            instance.markerUntil = Time.time + 0.16f;
            instance.marker.alpha = 1f;
        }
    }

    public static void Pickup(Vector3 position)
    {
        if (instance != null)
            instance.Play(instance.pickupClip, position, 0.30f, 0.15f);
    }

    public static void ActivatePanel(Vector3 position)
    {
        if (instance != null)
            instance.Play(instance.panelClip, position, 0.32f, 0.45f);
    }

    public static void OpenGate(Vector3 position)
    {
        if (instance != null)
            instance.Play(instance.gateClip, position, 0.35f, 0.8f);
    }

    public static void Deliver(Vector3 position)
    {
        if (instance != null)
            instance.Play(instance.deliveryClip, position, 0.32f, 0f);
    }

    private void PlayHurt()
    {
        Play(hurtClip, playerHealth.transform.position, 0.38f, 0f);
    }

    private void Play(AudioClip clip, Vector3 position, float volume, float spatial, float pitch = 1f)
    {
        AudioSource source = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        source.transform.position = position;
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = spatial;
        source.pitch = pitch * Random.Range(0.95f, 1.05f);
        source.Play();
    }

    private ParticleSystem CreateBurst(int index)
    {
        GameObject item = new GameObject("BagImpactBurst" + index);
        item.transform.SetParent(transform, false);
        ParticleSystem particles = item.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = particles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.4f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.085f);
        main.gravityModifier = 0.35f;
        main.maxParticles = 48;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 65f;
        shape.radius = 0.04f;
        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        ParticleSystemRenderer renderer = item.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = burstMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return particles;
    }

    private void BuildMarker()
    {
        markerCanvas = new GameObject("BagHitMarker", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(CanvasGroup));
        Canvas canvas = markerCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = markerCanvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 800);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        marker = markerCanvas.GetComponent<CanvasGroup>();
        marker.alpha = 0f;
        marker.blocksRaycasts = false;
        marker.interactable = false;
        for (int i = 0; i < 4; i++)
        {
            float angle = 45f + i * 90f;
            GameObject stroke = new GameObject("HitStroke", typeof(RectTransform), typeof(Image));
            RectTransform rect = stroke.GetComponent<RectTransform>();
            rect.SetParent(markerCanvas.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(9f, 2.5f);
            rect.anchoredPosition = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad),
                Mathf.Sin(angle * Mathf.Deg2Rad)) * 15f;
            rect.localRotation = Quaternion.Euler(0, 0, angle);
            Image image = stroke.GetComponent<Image>();
            image.color = new Color(0.4f, 0.93f, 0.63f);
            image.raycastTarget = false;
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;
        marker.alpha = Mathf.Clamp01((markerUntil - Time.time) / 0.08f);
        if (playerHealth != null && playerHealth.IsDead)
            marker.alpha = 0f;
    }

    private static AudioClip CreateSound(string name, float duration, int kind)
    {
        const int rate = 22050;
        float[] samples = new float[Mathf.CeilToInt(rate * duration)];
        System.Random noise = new System.Random(53 + kind);
        float low = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float x = t / duration;
            float random = (float)noise.NextDouble() * 2f - 1f;
            low += (random - low) * (kind == 0 ? 0.12f : 0.22f);
            float envelope = Mathf.Min(t / 0.004f, 1f) * Mathf.Pow(1f - x, 2f);
            float tone = Mathf.Sin(2f * Mathf.PI * (kind == 3 ? 80f : 125f) * t)
                * Mathf.Exp(-t * 30f);
            float sample = kind == 0
                ? (random - low) * Mathf.Sin(Mathf.PI * x) * 0.35f
                : low * 0.7f + tone * (kind == 2 ? 0.3f : 0.65f);
            samples[i] = sample * envelope * 0.75f;
        }
        AudioClip clip = AudioClip.Create(name, samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateInteractionSound(string name, float duration, int kind)
    {
        const int rate = 22050;
        float[] samples = new float[Mathf.CeilToInt(rate * duration)];
        System.Random noise = new System.Random(130 + kind);
        float low = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float x = t / duration;
            float sample;
            if (kind == 2)
            {
                float random = (float)noise.NextDouble() * 2f - 1f;
                low += (random - low) * 0.08f;
                float friction = Mathf.Sin(2f * Mathf.PI * (190f * t + 36f * t * t));
                float envelope = Mathf.Min(t / 0.025f, 1f) * Mathf.Pow(1f - x, 1.5f);
                sample = (low * 0.55f + friction * 0.12f) * envelope;
                // A short latch click precedes the softer hinge movement.
                sample += random * Mathf.Exp(-t * 70f) * Mathf.Min(t / 0.003f, 1f) * 0.25f;
            }
            else
            {
                int notes = kind == 1 ? 2 : 3;
                float step = duration / notes;
                int note = Mathf.Min(notes - 1, Mathf.FloorToInt(t / step));
                float localTime = t - note * step;
                float frequency = kind == 0 ? 523.25f : kind == 1 ? 392f : 659.25f;
                frequency *= Mathf.Pow(2f, (note == 0 ? 0f : note == 1 ? 4f : 7f) / 12f);
                float attack = Mathf.Min(localTime / 0.006f, 1f);
                float release = Mathf.Clamp01((step - localTime) / 0.03f);
                float envelope = attack * release * Mathf.Exp(-localTime * 12f);
                sample = (Mathf.Sin(2f * Mathf.PI * frequency * localTime)
                    + 0.12f * Mathf.Sin(4f * Mathf.PI * frequency * localTime)) * envelope * 0.38f;
            }
            samples[i] = sample;
        }
        AudioClip clip = AudioClip.Create(name, samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
            playerHealth.Damaged -= PlayHurt;
        if (markerCanvas != null)
            Destroy(markerCanvas);
        if (burstMaterial != null)
            Destroy(burstMaterial);
        Destroy(throwClip);
        Destroy(hitClip);
        Destroy(surfaceClip);
        Destroy(hurtClip);
        Destroy(pickupClip);
        Destroy(panelClip);
        Destroy(gateClip);
        Destroy(deliveryClip);
        if (instance == this)
            instance = null;
    }
}
