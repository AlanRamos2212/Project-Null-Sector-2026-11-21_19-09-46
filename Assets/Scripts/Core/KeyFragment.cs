using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class KeyFragment : MonoBehaviour
{
    [SerializeField, Range(0, 4)] private int id;
    private bool collected;

    public int Id => id;

    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void Start()
    {
        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm != null && gm.HasKey(id)) SetCollected(true);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player")) return;
        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm == null) return;
        if (gm.HasKey(id))
        {
            SetCollected(true);
            return;
        }

        gm.CollectKey(id);
        if (!gm.HasKey(id)) return;
        AudioManager.Instance?.PlayPickup();
        SetCollected(true);
    }

    public void SetCollected(bool value)
    {
        collected = value;
        gameObject.SetActive(!collected);
    }
}
