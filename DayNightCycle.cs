using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
[RequireComponent(typeof(Light))]
public class DayNightCycle : MonoBehaviour
{
    private Light sun;

    //Time settings
    [Header("Time")]
    [Tooltip("Current time in hours, 6 = sunrise, 12 = noon, 18 = sunset, 0/24 = midnight")]
    [Range(0f,24f)]
    [SerializeField] private  float timeOfDay = 12f;

    [Tooltip("Time auto advances in playmode")]
    [SerializeField] private bool autoAdvance = true;

    [Tooltip("How many real time mins a full in game day lasts")]
    //[Min(0.1f)]
    [SerializeField] private float dayLength = 2f;

    // Sun orientation settings
    [Header("Sun Orientation")]
    [Tooltip("Compass direction the sun travels along (-30f for realism)")]
    [SerializeField] private float yRotation = -30f;

    // Sun lighting settings
    [Header("Lighting")]
    [Tooltip("Fade lighting when the sun is below the horizon")]
    [SerializeField] private bool adjustIntenisty = true;
    [Range(0.5f, 5f)]
    [SerializeField] private float maxIntensity = 1f;

    [Tooltip("The colour gradient for the sun")]
    [SerializeField] private Gradient sunColour = DefaultGradient();

    [Tooltip("The colour gradient for the sun")]
    [SerializeField] private Gradient ambientColour = DefaultAmbientGradient(); //Unity has ambient lighting so all objects are visible even when no light is present, using this, the script changes the ambient lighting for correct lighting on objects during darkness

    public float TimeOfDay
    {
        get => timeOfDay;
        set
        {
            timeOfDay = Mathf.Repeat(value, 24f);
            UpdateSun();
        }
    }
        
    private void Reset()
    {
        GetComponent<Light>().type = LightType.Directional;    
    }

    private void OnValidate()
    {
        UpdateSun();
    }

    private void Update()
    {
        if (autoAdvance && Application.isPlaying)
        {
            float hoursPerSecond = 24f / (dayLength * 60f);

            timeOfDay = Mathf.Repeat(timeOfDay + hoursPerSecond * Time.deltaTime, 24f);
        }
        UpdateSun();
    }

    private void UpdateSun()
    {
        if (sun == null) sun = GetComponent<Light>();
        if (sun == null) return;

        float t = timeOfDay / 24f;
        float xRot = t * 360f - 90f;

        sun.transform.rotation = Quaternion.Euler(xRot, yRotation, 0f);

        if (adjustIntenisty)
        {
            float sunHeight = Vector3.Dot(sun.transform.forward, Vector3.down);
            sun.intensity = maxIntensity * Mathf.Clamp01(sunHeight * 4f); // 4 gives a quick fade at dawn/dusk
        }

        if (sunColour != null)
        {
            sun.color = sunColour.Evaluate(t);
        }

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambientColour.Evaluate(t);
    }

    private static Gradient DefaultGradient()
    {
        var g = new Gradient();
            
        g.SetKeys(new[]
        {
            new GradientColorKey(new Color(0.2f, 0.25f, 0.4f), 0f), // midnight
            new GradientColorKey(new Color(1f, 0.55f, 0.3f), 0.25f), // sunrise
            new GradientColorKey(new Color(1f, 0.96f, 0.88f), 0.5f), // noon
            new GradientColorKey(new Color(1f, 0.5f, 0.25f), 0.75f), // sunset
            new GradientColorKey(new Color(0.2f, 0.25f, 0.4f), 1f), // midnight
        },
        new[]
        {
            new GradientAlphaKey(1f, 0f), 
            new GradientAlphaKey(1f, 1f)
        });
        return g;
    }

    private static Gradient DefaultAmbientGradient()
    {
        var g = new Gradient();
            
        g.SetKeys(new[]
        {
            new GradientColorKey(new Color(0.03f, 0.04f, 0.08f), 0f), // midnight
            new GradientColorKey(new Color(0.35f, 0.3f, 0.3f), 0.25f), // sunrise
            new GradientColorKey(new Color(0.5f, 0.55f, 0.86f), 0.5f), // noon
            new GradientColorKey(new Color(0.35f, 0.28f, 0.28f), 0.75f), // sunset
            new GradientColorKey(new Color(0.03f, 0.04f, 0.08f), 1f), // midnight
        },
        new[]
        {
            new GradientAlphaKey(1f, 0f), 
            new GradientAlphaKey(1f, 1f)
        });
        return g;
    }
}