using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SecretKeyPickup : MonoBehaviour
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
        if (gm != null && gm.HasSecretKey)
        {
            SetCollected(true);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player")) return;

        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm == null) return;

        if (gm.HasSecretKey)
        {
            SetCollected(true);
            return;
        }

        gm.CollectSecretKey();
        if (!gm.HasSecretKey) return;

        AudioManager.Instance?.PlayPickup();
        UIManager ui = FindAnyObjectByType<UIManager>();
        if (ui != null) ui.ShowTutorialMessage("Llave secreta obtenida. Busca la puerta oculta.", 4f);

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
