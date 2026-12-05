using UnityEngine;

/// <summary>
/// Animates one fire: loops its flame frames and steps its glow between hand-painted light sizes.
/// Glow frames must be ordered from smallest to largest.
/// </summary>
public class FireFlicker : MonoBehaviour
{
    [Header("Flame")]
    [SerializeField] private SpriteRenderer flameRenderer;
    [SerializeField] private Sprite[] flameFrames;
    [SerializeField] private float flameFps = 8f;

    [Header("Glow")]
    [SerializeField] private SpriteRenderer glowRenderer;
    [SerializeField] private Sprite[] glowFrames;
    [SerializeField] private float minGlowDelay = 0.08f;
    [SerializeField] private float maxGlowDelay = 0.16f;
    [SerializeField] private float flareDuration = 0.12f;

    private int _flameIndex;
    private float _flameTimer;
    private int _glowIndex;
    private float _glowTimer;
    private float _flareTimer;

    private bool HasFlame => flameRenderer != null && flameFrames != null && flameFrames.Length > 0;
    private bool HasGlow => glowRenderer != null && glowFrames != null && glowFrames.Length > 0;

    private void Awake()
    {
        if (HasFlame)
        {
            _flameIndex = Random.Range(0, flameFrames.Length);
            flameRenderer.sprite = flameFrames[_flameIndex];
            _flameTimer = Random.Range(0f, 1f / flameFps);
        }

        if (HasGlow)
        {
            _glowIndex = Random.Range(0, glowFrames.Length);
            glowRenderer.sprite = glowFrames[_glowIndex];
            _glowTimer = Random.Range(minGlowDelay, maxGlowDelay);
        }
    }

    private void Update()
    {
        if (HasFlame) UpdateFlame();
        if (HasGlow) UpdateGlow();
    }

    /// <summary>
    /// Jumps the glow to its largest frame for a moment. Call this on a beat.
    /// </summary>
    public void Flare()
    {
        if (!HasGlow) return;

        _glowIndex = glowFrames.Length - 1;
        glowRenderer.sprite = glowFrames[_glowIndex];
        _flareTimer = flareDuration;
    }

    /// <summary>
    /// Shows a random flame frame (never the same one twice) with a slightly uneven rhythm.
    /// </summary>
    private void UpdateFlame()
    {
        _flameTimer -= Time.deltaTime;
        if (_flameTimer > 0f) return;

        _flameTimer = Random.Range(0.8f, 1.2f) / flameFps;
        if (flameFrames.Length < 2) return;

        int next = Random.Range(0, flameFrames.Length - 1);
        if (next >= _flameIndex) next++;
        _flameIndex = next;
        flameRenderer.sprite = flameFrames[_flameIndex];
    }

    /// <summary>
    /// Steps the glow one size up or down so the light grows and shrinks instead of jumping.
    /// </summary>
    private void UpdateGlow()
    {
        if (_flareTimer > 0f)
        {
            _flareTimer -= Time.deltaTime;
            return;
        }

        _glowTimer -= Time.deltaTime;
        if (_glowTimer > 0f) return;

        _glowTimer = Random.Range(minGlowDelay, maxGlowDelay);
        int step = Random.value < 0.5f ? -1 : 1;
        _glowIndex = Mathf.Clamp(_glowIndex + step, 0, glowFrames.Length - 1);
        glowRenderer.sprite = glowFrames[_glowIndex];
    }
}
