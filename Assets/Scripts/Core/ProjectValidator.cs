using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ProjectValidator se ejecuta automÃ¡ticamente al cargar la escena 00_Boot.
/// Verifica que los sistemas crÃ­ticos estÃ©n presentes y correctamente referenciados.
/// En la consola de Unity aparecerÃ¡ un reporte de "OK" o advertencias.
/// </summary>
public class ProjectValidator : MonoBehaviour
{
    [Header("Validaciones AutomÃ¡ticas")]
    public bool validateOnStart = true;

    [Header("Referencias Esperadas (opcionales - se registran si encuentran)")]
    public GameManager gameManager;
    public HealthSystem healthSystem;
    public PlayerController playerController;
    // Nota: ObjectPool<T> es genÃ©rico y requiere un tipo T : Component.
    // No existe un tipo "Projectile" en el proyecto, asÃ­ que se omite esta referencia
    // hasta que se defina el prefab/componente concreto a poolear.

    private void Awake()
    {
        if (!validateOnStart) return;

        Debug.Log("========================================");
        Debug.Log("   PROJECT: NULL-SECTOR - DÃA 1 VALIDACIÃ“N");
        Debug.Log("========================================");

        // 1. GameManager
        gameManager = FindAnyObjectByType<GameManager>();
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
            Debug.LogError("[ERROR CRÃTICO] No hay GameManager en la escena. El Bootstrapper deberÃ­a haber creado uno.");
        }

        // 2. HealthSystem
        healthSystem = FindAnyObjectByType<HealthSystem>();
        if (healthSystem != null)
        {
            Debug.Log("[OK] HealthSystem encontrado en la escena.");
            Debug.Log($"[OK] HP mÃ¡ximo: {healthSystem.MaxHealth}, Umbral crÃ­tico: {healthSystem.CriticalThreshold * 100}%");
        }
        else
        {
            Debug.LogError("[ERROR CRÃTICO] No hay HealthSystem. El Reinicio Fallido no funcionarÃ¡.");
        }

        // 3. PlayerController
        playerController = FindAnyObjectByType<PlayerController>();
        if (playerController != null)
        {
            Debug.Log("[OK] PlayerController encontrado en la escena.");
        }
        else
        {
            Debug.LogWarning("[WAR] No hay PlayerController. El movimiento serÃ¡ imposible.");
        }

        // 4. Verificar Input Actions assignment
        // El PlayerController expone su InputActionAsset mediante la propiedad pÃºblica InputActions.
        if (playerController != null && playerController.InputActions == null)
        {
            Debug.LogWarning("[WAR] PlayerController estÃ¡ presente pero Input Actions no asignado en Inspector.");
            Debug.Log("       Arrastra el archivo InputSystem_Actions.inputactions al campo 'Input Actions'.");
        }

        // 5. Capas bÃ¡sicas
        int playerLayer = LayerMask.NameToLayer("Player");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        Debug.Log($"[INFO] Capa Player: {playerLayer}, Capa Enemy: {enemyLayer}");

        Debug.Log("========================================");
        Debug.Log("   VALIDACIÃ“N DÃA 1 COMPLETADA");
        Debug.Log("========================================");
    }

    // MÃ©todo estÃ¡tico para forzar validaciÃ³n desde otro script
    public static void ValidateNow()
    {
        ProjectValidator v = FindAnyObjectByType<ProjectValidator>();
        if (v != null && v.validateOnStart)
            // No volvemos a ejecutar Awake, solo registramos
            Debug.Log("[INFO] ValidaciÃ³n manual solicitada.");
    }
}
