using UnityEngine;

public class SecretDoor : MonoBehaviour
{
    [SerializeField] private GameObject doorVisual;
    [SerializeField] private Collider2D blockingCollider;
    [SerializeField] private bool disableWholeObjectOnOpen = false;
    [SerializeField] private string lockedMessage = "Puerta cerrada. Necesitas la llave secreta.";

    private bool opened;

    private void Start()
    {
        RefreshState();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (opened || !other.CompareTag("Player")) return;

        if (GameManager.Instance != null && GameManager.Instance.HasSecretKey)
        {
            Open();
        }
        else
        {
            FindAnyObjectByType<UIManager>()?.ShowTutorialMessage(lockedMessage, 2f);
        }
    }

    private void RefreshState()
    {
        if (GameManager.Instance != null && GameManager.Instance.HasSecretKey)
        {
            Open();
        }
    }

    private void Open()
    {
        if (opened) return;
        opened = true;

        if (disableWholeObjectOnOpen)
        {
            gameObject.SetActive(false);
            return;
        }

        if (blockingCollider != null)
        {
            blockingCollider.enabled = false;
        }
        else
        {
            var colliders = GetComponents<Collider2D>();
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null && !colliders[i].isTrigger)
                {
                    colliders[i].enabled = false;
                }
            }
        }

        if (doorVisual != null)
        {
            doorVisual.SetActive(false);
        }
    }
}
