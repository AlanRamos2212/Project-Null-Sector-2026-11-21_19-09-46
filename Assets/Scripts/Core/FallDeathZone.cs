using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class FallDeathZone : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null)
            return;

        bool isPlayer = other.CompareTag("Player") || other.GetComponentInParent<PlayerController>() != null;
        if (!isPlayer)
            return;

        GameManager manager = GameManager.Instance;
        if (manager == null)
        {
            Debug.LogError("[FallDeathZone] GameManager.Instance is missing; the player cannot respawn.", this);
            return;
        }

        manager.HandlePlayerFall();
    }
}
