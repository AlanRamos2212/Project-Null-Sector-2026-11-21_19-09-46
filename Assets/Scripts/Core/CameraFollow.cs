using UnityEngine;

/// <summary>
/// Sigue al objetivo (Player) con suavizado.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.5f, -10f);
    [SerializeField] private float smoothTime = 0.15f;
    [SerializeField] private bool useBounds = false;
    [SerializeField] private Vector2 minBounds = new Vector2(-20f, -10f);
    [SerializeField] private Vector2 maxBounds = new Vector2(100f, 20f);
    [Header("Camera shake")]
    [SerializeField, Min(0f)] private float maxShakeIntensity = 0.35f;

    private Vector3 velocity;
    private float shakeRemaining;
    private float shakeDuration;
    private float shakeIntensity;
    private Transform focusTarget;
    private float focusRemaining;
    private SpriteRenderer[] alarmLights;
    private bool alarmPhaseTwo;

    private void Awake()
    {
        if (gameObject.scene.name == "04_BossArena")
            EnsureArenaDressing();
    }

    private void EnsureArenaDressing()
    {
        GameObject existing = GameObject.Find("ArenaDressing_Runtime");
        if (existing == null || existing.scene != gameObject.scene)
        {
            GameObject leftWall = GameObject.Find("Wall_Left");
            SpriteRenderer wallRenderer = leftWall != null ? leftWall.GetComponent<SpriteRenderer>() : null;
            if (wallRenderer == null || wallRenderer.sprite == null) return;

            existing = new GameObject("ArenaDressing_Runtime");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(existing, gameObject.scene);
            Color steel = new Color(0.16f, 0.2f, 0.25f, 1f);
            CreateDressingPiece(existing.transform, "OverheadBeam", wallRenderer.sprite, new Vector3(12f, 4.7f, 0f), new Vector3(25f, 0.42f, 1f), steel, 2);
            CreateDressingPiece(existing.transform, "PipeLeft", wallRenderer.sprite, new Vector3(3f, 2.5f, 0f), new Vector3(0.42f, 4.1f, 1f), new Color(0.12f, 0.17f, 0.22f, 1f), 2);
            CreateDressingPiece(existing.transform, "PipeRight", wallRenderer.sprite, new Vector3(27f, 2.5f, 0f), new Vector3(0.42f, 4.1f, 1f), new Color(0.12f, 0.17f, 0.22f, 1f), 2);

            for (int x = -3; x <= 27; x += 6)
            {
                CreateDressingPiece(existing.transform, "AlarmGlow_" + x, wallRenderer.sprite,
                    new Vector3(x, 4.34f, -0.02f), new Vector3(1.35f, 0.28f, 1f), new Color(1f, 0.12f, 0.035f, 0.22f), 4);
                CreateDressingPiece(existing.transform, "AlarmCore_" + x, wallRenderer.sprite,
                    new Vector3(x, 4.34f, -0.03f), new Vector3(0.62f, 0.09f, 1f), new Color(1f, 0.25f, 0.06f, 0.95f), 5);
            }
        }

        alarmLights = existing.GetComponentsInChildren<SpriteRenderer>(true);
    }

    public void SetAlarmPhaseTwo(bool active) => alarmPhaseTwo = active;

    private static void CreateDressingPiece(Transform parent, string pieceName, Sprite sprite, Vector3 position,
        Vector3 scale, Color color, int sortingOrder)
    {
        var piece = new GameObject(pieceName);
        piece.transform.SetParent(parent, false);
        piece.transform.position = position;
        piece.transform.localScale = scale;
        var renderer = piece.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
    }

    public void FocusOn(Transform focus, float duration)
    {
        if (focus == null || duration <= 0f) return;
        focusTarget = focus;
        focusRemaining = duration;
    }

    public void Shake(float duration, float intensity)
    {
        if (duration <= 0f || intensity <= 0f) return;
        shakeDuration = Mathf.Max(shakeDuration, duration);
        shakeRemaining = Mathf.Max(shakeRemaining, duration);
        shakeIntensity = Mathf.Clamp(intensity, 0f, maxShakeIntensity);
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    public void SetBounds(Vector2 min, Vector2 max)
    {
        useBounds = true;
        minBounds = min;
        maxBounds = max;
    }

    private void LateUpdate()
    {
        UpdateAlarmLights();
        if (target == null) return;
        Transform followedTarget = target;
        if (focusTarget != null && focusRemaining > 0f)
        {
            followedTarget = focusTarget;
            focusRemaining = Mathf.Max(0f, focusRemaining - Time.unscaledDeltaTime);
            if (focusRemaining <= 0f) focusTarget = null;
        }
        Vector3 desired = followedTarget.position + offset;
        if (useBounds)
        {
            desired.x = Mathf.Clamp(desired.x, minBounds.x, maxBounds.x);
            desired.y = Mathf.Clamp(desired.y, minBounds.y, maxBounds.y);
        }
        Vector3 followedPosition = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
        Vector3 shakeOffset = Vector3.zero;
        if (shakeRemaining > 0f)
        {
            shakeRemaining = Mathf.Max(0f, shakeRemaining - Time.unscaledDeltaTime);
            float strength = shakeDuration > 0f ? shakeIntensity * shakeRemaining / shakeDuration : 0f;
            Vector2 offset2D = Random.insideUnitCircle * strength;
            shakeOffset = new Vector3(offset2D.x, offset2D.y, 0f);
        }
        transform.position = followedPosition + shakeOffset;
    }

    private void UpdateAlarmLights()
    {
        if (alarmLights == null) return;
        float pulse = 0.65f + Mathf.PingPong(Time.unscaledTime * (alarmPhaseTwo ? 2.8f : 0.6f), 0.35f);
        foreach (SpriteRenderer lightRenderer in alarmLights)
        {
            if (lightRenderer == null || !lightRenderer.name.StartsWith("Alarm")) continue;
            bool core = lightRenderer.name.StartsWith("AlarmCore");
            if (alarmPhaseTwo)
                lightRenderer.color = core
                    ? Color.Lerp(new Color(0.95f, 0.08f, 0.025f, 1f), new Color(1f, 0.55f, 0.12f, 1f), pulse)
                    : new Color(1f, 0.04f, 0.015f, 0.16f + pulse * 0.22f);
            else
                lightRenderer.color = core
                    ? new Color(1f, 0.25f, 0.06f, 0.95f)
                    : new Color(1f, 0.12f, 0.035f, 0.22f);
        }
    }
}
