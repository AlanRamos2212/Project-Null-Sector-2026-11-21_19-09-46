using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Bootstrapper asegura que los sistemas críticos (GameManager, HealthSystem)
/// estén presentes en la escena al iniciar. Se coloca en la escena 00_Boot.
/// En un flujo de trabajo normal, el usuario arrastraría este script a un GameObject
/// en la escena Boot, y al jugar, este script crearía los objetos necesarios.
/// </summary>
public class Bootstrapper : MonoBehaviour
{
    [Header("Configuración Inicial")]
    [Tooltip("Nombre del GameObject que contendrá el GameManager.")]
    [SerializeField] private string gameManagerName = "GameManager";

    [Tooltip("Nombre del GameObject para HealthSystem.")]
    [SerializeField] private string healthSystemName = "HealthSystem";

    private void Awake()
    {
        // 1. Asegurar que haya un GameManager en la escena
        GameManager gm = FindAnyObjectByType<GameManager>();
        if (gm == null)
        {
            // Crear un nuevo GameObject y añadir GameManager
            GameObject gmObj = new GameObject(gameManagerName);
            gm = gmObj.AddComponent<GameManager>();
            // DontDestroyOnLoad para que persista entre escenas
            DontDestroyOnLoad(gmObj);
            Debug.Log("[Bootstrapper] GameManager creado automáticamente.");
        }
        else
        {
            // Asegurarse de que no se destruya al cargar nueva escena
            DontDestroyOnLoad(gm.gameObject);
        }

        // 2. Asegurar que haya un HealthSystem
        HealthSystem hs = FindAnyObjectByType<HealthSystem>();
        if (hs == null)
        {
            // Crear un nuevo GameObject y añadir HealthSystem
            GameObject hsObj = new GameObject(healthSystemName);
            hs = hsObj.AddComponent<HealthSystem>();
            DontDestroyOnLoad(hsObj);
            Debug.Log("[Bootstrapper] HealthSystem creado automáticamente.");
        }
        else
        {
            DontDestroyOnLoad(hs.gameObject);
        }

        // 2b. Asegurar AudioManager
        AudioManager am = FindAnyObjectByType<AudioManager>();
        if (am == null)
        {
            GameObject amObj = new GameObject("AudioManager");
            amObj.AddComponent<AudioManager>();
            DontDestroyOnLoad(amObj);
            Debug.Log("[Bootstrapper] AudioManager creado automáticamente.");
        }
        else
        {
            DontDestroyOnLoad(am.gameObject);
        }

        // 3. Cargar intro narrativa (luego va al menú principal)
        Invoke(nameof(LoadStoryIntro), 2f);
    }

    private void LoadStoryIntro()
    {
        if (SceneManager.GetActiveScene().buildIndex == 0)
        {
            if (Application.CanStreamedLevelBeLoaded("00a_StoryIntro"))
                SceneManager.LoadScene("00a_StoryIntro");
            else
                SceneManager.LoadScene("01_MainMenu");
        }
        else
        {
            SceneManager.LoadScene(0);
        }
    }

    // Este método puede ser llamado desde el inspector o por otro script
    // para recargar los sistemas si se pierde la persistencia.
    public static void ForceInitialize()
    {
        // Buscar objetos por nombre en caso de que el DontDestroyOnLoad fallen
        GameObject gmObj = GameObject.Find("GameManager");
        if (gmObj != null)
        {
            Debug.Log("[Bootstrapper] GameManager encontrado al forcear inicializacion.");
        }
        else
        {
            // Crear uno nuevo si no existe
            GameObject go = new GameObject("GameManager");
            go.AddComponent<GameManager>();
            DontDestroyOnLoad(go);
        }
    }
}