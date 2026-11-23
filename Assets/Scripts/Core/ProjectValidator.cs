using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ProjectValidator se ejecuta automáticamente al cargar la escena 00_Boot.
/// Verifica que los sistemas críticos estén presentes y correctamente referenciados.
/// En la consola de Unity aparecerá un reporte de "OK" o advertencias.
/// </summary>
public class ProjectValidator : MonoBehaviour
{
    [Header("Validaciones Automáticas")]
    public bool validateOnStart = true;

    [Header("Referencias Esperadas (opcionales - se registran si encuentran)")]
    public GameManager gameManager;
    public HealthSystem healthSystem;
    public PlayerController playerController;
    // Nota: ObjectPool<T> es genérico y requiere un tipo T : Component.
    // No existe un tipo "Projectile" en el proyecto, así que se omite esta referencia
    // hasta que se defina el prefab/componente concreto a poolear.

    private void Awake()
    {
        if (!validateOnStart) return;

        Debug.Log("========================================");
        Debug.Log("   PROJECT: NULL-SECTOR - DÍA 1 VALIDACIÓN");
        Debug.Log("========================================");

        // 1. GameManager
        gameManager = FindObjectOfType<GameManager>();
        if (gameManager != null)
        {
            Debug.Log("[OK] GameManager encontrado en la escena.");
            if (GameManager.Instance != null)
                Debug.Log("[OK] GameManager Singleton activo.");
            else
                Debug.LogWarning("[WAR] GameManager existe pero Instance es null.");
        }
        else
        {
            Debug.LogError("[ERROR CRÍTICO] No hay GameManager en la escena. El Bootstrapper debería haber creado uno.");
        }

        // 2. HealthSystem
        healthSystem = FindObjectOfType<HealthSystem>();
        if (healthSystem != null)
        {
            Debug.Log("[OK] HealthSystem encontrado en la escena.");
            Debug.Log($"[OK] HP máximo: {healthSystem.MaxHealth}, Umbral crítico: {healthSystem.CriticalThreshold * 100}%");
        }
        else
        {
            Debug.LogError("[ERROR CRÍTICO] No hay HealthSystem. El Reinicio Fallido no funcionará.");
        }

        // 3. PlayerController
        playerController = FindObjectOfType<PlayerController>();
        if (playerController != null)
        {
            Debug.Log("[OK] PlayerController encontrado en la escena.");
        }
        else
        {
            Debug.LogWarning("[WAR] No hay PlayerController. El movimiento será imposible.");
        }

        // 4. Verificar Input Actions assignment
        // El PlayerController expone su InputActionAsset mediante la propiedad pública InputActions.
        if (playerController != null && playerController.InputActions == null)
        {
            Debug.LogWarning("[WAR] PlayerController está presente pero Input Actions no asignado en Inspector.");
            Debug.Log("       Arrastra el archivo InputSystem_Actions.inputactions al campo 'Input Actions'.");
        }

        // 5. Capas básicas
        int playerLayer = LayerMask.NameToLayer("Player");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        Debug.Log($"[INFO] Capa Player: {playerLayer}, Capa Enemy: {enemyLayer}");

        Debug.Log("========================================");
        Debug.Log("   VALIDACIÓN DÍA 1 COMPLETADA");
        Debug.Log("========================================");
    }

    // Método estático para forzar validación desde otro script
    public static void ValidateNow()
    {
        ProjectValidator v = FindObjectOfType<ProjectValidator>();
        if (v != null && v.validateOnStart)
            // No volvemos a ejecutar Awake, solo registramos
            Debug.Log("[INFO] Validación manual solicitada.");
    }
}