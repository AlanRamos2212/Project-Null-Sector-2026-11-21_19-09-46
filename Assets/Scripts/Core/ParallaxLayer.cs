using UnityEngine;

/// <summary>
/// Parallax simple basado en la posición de la cámara.
/// </summary>
public class ParallaxLayer : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Vector2 parallaxMultiplier = new Vector2(0.5f, 0.2f);
    [SerializeField] private bool infiniteX = false;
    [SerializeField] private float textureUnitSizeX;

    private Vector3 lastCameraPos;

    public void Init(Transform cam, Vector2 multiplier, bool infinite = false, float unitSizeX = 0f)
    {
        cameraTransform = cam;
        parallaxMultiplier = multiplier;
        infiniteX = infinite;
        textureUnitSizeX = unitSizeX;
        lastCameraPos = cameraTransform != null ? cameraTransform.position : transform.position;
    }

    private void Start()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
        if (cameraTransform != null)
            lastCameraPos = cameraTransform.position;
    }

    private void LateUpdate()
    {
        if (cameraTransform == null) return;
        Vector3 delta = cameraTransform.position - lastCameraPos;
        transform.position += new Vector3(delta.x * parallaxMultiplier.x, delta.y * parallaxMultiplier.y, 0f);
        lastCameraPos = cameraTransform.position;

        if (infiniteX && textureUnitSizeX > 0f)
        {
            float diff = cameraTransform.position.x - transform.position.x;
            if (Mathf.Abs(diff) >= textureUnitSizeX)
            {
                float offset = diff % textureUnitSizeX;
                transform.position = new Vector3(cameraTransform.position.x + offset, transform.position.y, transform.position.z);
            }
        }
    }
}
