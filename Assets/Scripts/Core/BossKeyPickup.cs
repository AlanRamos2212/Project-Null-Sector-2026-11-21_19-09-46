using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BossKeyPickup : MonoBehaviour
{
    [SerializeField] private bool destroyOnCollect = true;

    private bool collected;

    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void Start()
    {
        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm != null && gm.HasBossKey)
        {
            SetCollected(true);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player")) return;

        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm == null) return;

        if (gm.HasBossKey)
        {
            SetCollected(true);
            return;
        }

        gm.CollectBossKey();
        if (!gm.HasBossKey) return;

        AudioManager.Instance?.PlayPickup();
        UIManager ui = FindAnyObjectByType<UIManager>();
        if (ui != null) ui.ShowTutorialMessage("Llave del jefe obtenida. La arena aguarda.", 4f);

        SetCollected(true);
    }

    private void SetCollected(bool value)
    {
        collected = value;
        if (destroyOnCollect)
        {
            if (collected) Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(!collected);
        }
    }
}
