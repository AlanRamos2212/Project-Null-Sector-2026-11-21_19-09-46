using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ObjectPool<T> es un pool genérico reutilizable para proyectiles, partículas,
/// texto de daño (Damage Numbers) y cualquier otro objeto que se destruya y recreate
/// con frecuencia en el bucle de juego. Cumple la regla del GDD: "Queda estrictamente
/// prohibido el uso de Instantiate() y Destroy() durante la ejecución del bucle de juego".
/// </summary>
/// <typeparam name "T">Tipo de objeto a poolear (debe tener un componente Collider y/o Rigidbody2D).</typeparam>
public class ObjectPool<T> where T : Component
{
    [Header("Configuración del Pool")]
    [Tooltip("Prefab base a instanciar del pool.")]
    [SerializeField] private T prefab;

    [Tooltip("Cantidad inicial de objetos en el pool.")]
    [SerializeField] private int initialSize = 20;

    [Tooltip("Máximo de objetos que pueden existir simultáneamente.")]
    [SerializeField] private int maxSize = 50;

    // Almacenamiento internal
    private readonly Stack<T> availableObjects = new Stack<T>();
    private readonly List<T> activeObjects = new List<T>(); // Para tracking, no estrictamente necesario pero útil
    private GameObject poolContainer; // Contenedor vacío en la escena (se asigna en Initialize)

    // Propiedades públicas
    /// <summary>
    /// Cantidad total de objetos en el pool (disponibles + activos).
    /// </summary>
    public int TotalCount => availableObjects.Count + activeObjects.Count;

    /// <summary>
    /// Cuántos objetos están actualmente activos (usados en la escena).
    /// </summary>
    public int ActiveCount => activeObjects.Count;

    /// <summary>
    /// Cuántos objetos están disponibles (guardados, listos para usar).
    /// </summary>
    public int AvailableCount => availableObjects.Count;

    /// <summary>
    /// Instancia el pool. Debe llamarse una vez al inicio (ej. en GameManager Awake).
    /// </summary>
    /// <param name "prefab">El prefab a poolear.</param>
    /// <param name "initialSize">Cantidad inicial (recomendado: 20-30).</param>
    /// <param name "maxSize">Límite máximo.</param>
    /// <param name "containerName">Nombre del objeto vacío que servirá de padre en la escena.</param>
    public void Initialize(T prefab, int initialSize = 20, int maxSize = 50, string containerName = "ObjectPool")
    {
        this.prefab = prefab;
        this.maxSize = maxSize;

        // Crear container vacío en la escena si no existe
        GameObject existing = GameObject.Find(containerName);
        if (existing != null)
        {
            poolContainer = existing;
        }
        else
        {
            poolContainer = new GameObject(containerName);
            Object.DontDestroyOnLoad(poolContainer); // Persistir entre escenas si es necesario
        }

        // Llenar el pool con objetos inactivos
        for (int i = 0; i < initialSize; i++)
        {
            CreateAndDisableObject();
        }

        Debug.Log($"[ObjectPool<T>{typeof(T).Name}] Pool inicializado: {initialSize} disponibles (máx {maxSize})");
    }

    /// <summary>
    /// Obuelve un objeto del pool (saca uno disponible).
    /// Si no hay disponibles y está por debajo del máximo, crea uno nuevo.
    /// </summary>
    /// <returns>El objeto T activado y listo para usar.</returns>
    public T Get()
    {
        T obj;

        // Si hay objetos disponibles, sacar de la pila
        if (availableObjects.Count > 0)
        {
            obj = availableObjects.Pop();
        }
        // Si no hay y estamos por debajo del máximo, crear uno nuevo
        else if (TotalCount < maxSize)
        {
            obj = CreateNewObject();
        }
        // Si ya estamos al máximo, return null o el primero desactivado (para evitar errores)
        else
        {
            Debug.LogWarning($"[ObjectPool<{typeof(T).Name}>] Pool lleno! No hay más objetos disponibles.");
            return null;
        }

        // Activar el objeto y agregarlo a la lista activa
        obj.gameObject.SetActive(true);
        activeObjects.Add(obj);

        return obj;
    }

    /// <summary>
    /// Devuelve un objeto al pool (lo desactiva y lo guarda para reutilizar).
    /// </summary>
    /// <param "obj">El objeto T a devolver al pool.</param>
    public void Return(T obj)
    {
        if (obj == null) return;

        // Desactivar el objeto en lugar de Destroy
        obj.gameObject.SetActive(false);

        // Remover de la lista activa y añadir de nuevo al pool
        if (activeObjects.Remove(obj))
        {
            availableObjects.Push(obj);
        }

        Debug.Log($"[ObjectPool<{typeof(T).Name}>] Objeto devuelto al pool. Disponibles: {AvailableCount}");
    }

    /// <summary>
    /// Limpia todo el pool (usa para escenas que se reinician).
    /// </summary>
    public void Clear()
    {
        foreach (T obj in activeObjects)
        {
            if (obj != null)
                obj.gameObject.SetActive(false);
        }
        activeObjects.Clear();
        while (availableObjects.Count > 0)
        {
            T obj = availableObjects.Pop();
            if (obj != null)
                Object.Destroy(obj.gameObject); // Destruir el gameObject physically
        }
        availableObjects.Clear();
        Debug.Log("[ObjectPool] Pool limpiado.");
    }

    /// <summary>
    /// Crea un nuevo objeto del pool, lo desactiva y lo agrega a la colección.
    /// </summary>
    private T CreateAndDisableObject()
    {
        return CreateNewObject(); // Llama al mismo método de abajo
    }

    /// <summary>
    /// Crea un nuevo objeto de pool desde el prefab, lo desactiva y lo guarda.
    /// </summary>
    private T CreateNewObject()
    {
        if (prefab == null)
        {
            Debug.LogError("[ObjectPool] No hay prefab asignado para crear el pool.");
            return null;
        }

        // Instanciar el prefab
        GameObject go = Object.Instantiate(prefab.gameObject);
        T component = go.GetComponent<T>();

        if (component == null)
        {
            // Añadir el componente si no existe (para types flexible)
            component = go.AddComponent<T>();
            Debug.LogWarning($"[ObjectPool] El prefab no tenía componente {typeof(T).Name}. Se añadió automáticamente.");
        }

        // Añadir al contenedor visual
        component.transform.SetParent(poolContainer.transform);

        // Asegurarse de que esté desactivado inicialmente
        go.SetActive(false);

        // Agregar a la lista de objetos disponibles (stack)
        availableObjects.Push(component);

        return component;
    }

    /// <summary>
    /// Sobrecarga estática conveniente para crear pools de tipos comunes.
    /// </summary>
    /// <param "prefab">El prefab a poolear.</param>
    /// <param "initialSize">Cantidad inicial.</param>
    /// <param "maxSize">Límite máximo.</param>
    /// <param "containerName">Nombre del contenedor.</param>
    /// <returns>Una instancia del pool configurada.</returns>
    public static ObjectPool<T> Create(T prefab, int initialSize = 20, int maxSize = 50, string containerName = "ObjectPool")
    {
        ObjectPool<T> pool = new ObjectPool<T>();
        pool.Initialize(prefab, initialSize, maxSize, containerName);
        return pool;
    }
}