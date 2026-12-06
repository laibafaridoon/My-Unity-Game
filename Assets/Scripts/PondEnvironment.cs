using UnityEngine;

/// <summary>
/// Controls the Polluted Pond's visible state transitions (Polluted -> Recovering -> Restored).
/// Smoothly blends the SimpleWaterURP material colors, ripple clarity, pollution sludge,
/// and triggers restoration particle sparkles when complete.
/// </summary>
public class PondEnvironment : MonoBehaviour
{
    [Header("Water Rendering")]
    public Renderer waterRenderer;
    public Renderer pondBedRenderer;
    public GameObject pollutionSludgeGroup;
    public ParticleSystem restorationParticles;
    public ParticleSystem loopRestoredSparkles;
    public Light pondMagicalLight;

    [Header("Polluted Water Look (Damaged)")]
    public Color pollutedShallow = new Color(0.36f, 0.34f, 0.16f, 0.85f);
    public Color pollutedDeep = new Color(0.14f, 0.16f, 0.08f, 0.96f);
    public Color pollutedFoam = new Color(0.55f, 0.52f, 0.30f, 0.8f);

    [Header("Restored Water Look (Healthy)")]
    public Color restoredShallow = new Color(0.16f, 0.95f, 0.92f, 0.45f);
    public Color restoredDeep = new Color(0.02f, 0.56f, 0.74f, 0.88f);
    public Color restoredFoam = new Color(0.95f, 1.0f, 1.0f, 0.98f);

    [Header("Shoreline Vegetation")]
    public Renderer[] shoreGrassRenderers;
    public Color pollutedGrassTint = new Color(0.58f, 0.55f, 0.34f, 1f);
    public Color healthyGrassTint = new Color(0.88f, 1.0f, 0.85f, 1f);

    public EnvironmentState CurrentState { get; private set; } = EnvironmentState.Polluted;

    private float targetProgress = 0f;
    private float currentProgress = 0f;
    private Material runtimeWaterMat;
    private bool sparklesPlayed = false;

    void Start()
    {
        if (waterRenderer != null)
        {
            runtimeWaterMat = waterRenderer.material;
            ApplyVisualProgress(0f);
        }
    }

    void Update()
    {
        if (Mathf.Abs(currentProgress - targetProgress) > 0.001f)
        {
            currentProgress = Mathf.MoveTowards(currentProgress, targetProgress, Time.deltaTime * 0.45f);
            ApplyVisualProgress(currentProgress);
        }
    }

    public void SetRestorationProgress(float normalizedProgress)
    {
        targetProgress = Mathf.Clamp01(normalizedProgress);

        if (targetProgress >= 0.999f)
            CurrentState = EnvironmentState.Restored;
        else if (targetProgress > 0.05f)
            CurrentState = EnvironmentState.Recovering;
        else
            CurrentState = EnvironmentState.Polluted;

        if (CurrentState == EnvironmentState.Restored && !sparklesPlayed)
        {
            sparklesPlayed = true;
            if (restorationParticles != null)
                restorationParticles.Play();
            if (loopRestoredSparkles != null)
                loopRestoredSparkles.Play();
        }
    }

    private void ApplyVisualProgress(float t)
    {
        if (runtimeWaterMat != null)
        {
            Color shallow = Color.Lerp(pollutedShallow, restoredShallow, t);
            Color deep = Color.Lerp(pollutedDeep, restoredDeep, t);
            Color foam = Color.Lerp(pollutedFoam, restoredFoam, t);

            if (runtimeWaterMat.HasProperty("_ShallowColor"))
                runtimeWaterMat.SetColor("_ShallowColor", shallow);
            if (runtimeWaterMat.HasProperty("_DeepColor"))
                runtimeWaterMat.SetColor("_DeepColor", deep);
            if (runtimeWaterMat.HasProperty("_FoamColor"))
                runtimeWaterMat.SetColor("_FoamColor", foam);
            if (runtimeWaterMat.HasProperty("_ReflectionStrength"))
                runtimeWaterMat.SetFloat("_ReflectionStrength", Mathf.Lerp(0.22f, 0.72f, t));
            if (runtimeWaterMat.HasProperty("_NormalStrength"))
                runtimeWaterMat.SetFloat("_NormalStrength", Mathf.Lerp(0.18f, 0.48f, t));
            if (runtimeWaterMat.HasProperty("_BaseColor"))
                runtimeWaterMat.SetColor("_BaseColor", shallow);
        }

        if (pollutionSludgeGroup != null)
        {
            // Hide murky sludge patches progressively as pond cleans up
            int count = pollutionSludgeGroup.transform.childCount;
            for (int i = 0; i < count; i++)
            {
                float threshold = (float)(i + 1) / (count + 1);
                pollutionSludgeGroup.transform.GetChild(i).gameObject.SetActive(t < threshold);
            }
        }

        if (pondMagicalLight != null)
        {
            pondMagicalLight.intensity = Mathf.Lerp(0f, 6.5f, t);
        }

        if (pondBedRenderer != null && pondBedRenderer.material != null)
        {
            Material bm = pondBedRenderer.material;
            Color bedColor = Color.Lerp(new Color(0.26f, 0.23f, 0.17f), new Color(0.22f, 0.72f, 0.76f), t);
            if (bm.HasProperty("_BaseColor"))
                bm.SetColor("_BaseColor", bedColor);
            if (bm.HasProperty("_EmissionColor"))
            {
                bm.EnableKeyword("_EMISSION");
                bm.SetColor("_EmissionColor", Color.Lerp(Color.black, new Color(0.10f, 0.58f, 0.65f) * 1.35f, t));
            }
        }

        if (shoreGrassRenderers != null)
        {
            Color grassColor = Color.Lerp(pollutedGrassTint, healthyGrassTint, t);
            foreach (var r in shoreGrassRenderers)
            {
                if (r != null && r.material != null && r.material.HasProperty("_BaseColor"))
                    r.material.SetColor("_BaseColor", grassColor);
            }
        }
    }
}
