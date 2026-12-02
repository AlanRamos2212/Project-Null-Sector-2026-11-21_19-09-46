using UnityEngine;

/// <summary>
/// Spawns/activates enemy groups when boss HP crosses thresholds (e.g. 75/50/25%).
/// Assign inactive enemy GameObjects in groups; they activate once per threshold.
/// </summary>
public sealed class BossHealthThresholdSpawner : MonoBehaviour
{
    [System.Serializable]
    private class ThresholdGroup
    {
        [Range(0f, 1f)] public float healthPercent = 0.75f;
        public GameObject[] enemies = new GameObject[0];
        [HideInInspector] public bool triggered;
    }

    [SerializeField] private HealthSystem bossHealth;
    [SerializeField] private ThresholdGroup[] groups = new ThresholdGroup[0];
    [SerializeField] private string messagePrefix = "LA VOZ: Refuerzos detectados.";

    private void Awake()
    {
        if (bossHealth == null) bossHealth = GetComponent<HealthSystem>();
    }

    private void OnEnable()
    {
        if (bossHealth != null)
            bossHealth.OnHealthChanged += HandleHealthChanged;
    }

    private void OnDisable()
    {
        if (bossHealth != null)
            bossHealth.OnHealthChanged -= HandleHealthChanged;
    }

    private void HandleHealthChanged(float current, float max)
    {
        if (bossHealth == null || max <= 0f || groups == null) return;
        float pct = Mathf.Clamp01(current / max);
        for (int i = 0; i < groups.Length; i++)
        {
            ThresholdGroup g = groups[i];
            if (g == null || g.triggered) continue;
            if (pct > g.healthPercent) continue;
            g.triggered = true;
            ActivateGroup(g);
        }
    }

    private void ActivateGroup(ThresholdGroup g)
    {
        if (g.enemies == null) return;
        int activated = 0;
        for (int i = 0; i < g.enemies.Length; i++)
        {
            GameObject enemy = g.enemies[i];
            if (enemy == null) continue;
            enemy.SetActive(true);
            activated++;
        }
        if (activated > 0)
        {
            UIManager ui = GameManager.Instance != null ? GameManager.Instance.uiManager : FindAnyObjectByType<UIManager>();
            ui?.ShowVoiceMessage(messagePrefix, 2f);
        }
    }

    public void ResetTriggers()
    {
        if (groups == null) return;
        for (int i = 0; i < groups.Length; i++)
            if (groups[i] != null) groups[i].triggered = false;
    }
}
