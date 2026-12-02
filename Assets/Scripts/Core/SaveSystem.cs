using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System;

/// <summary>
/// SaveSystem manejar la serialización y guardado/ carga de partidas en formato JSON.
/// El GameManager persiste aquí salud, reboots, puntuación, llaves, pickups,
/// arma, estado del jefe y posición del jugador.
/// </summary>
[Serializable]
public class SaveData
{
    // Datos básicos del jugador al guardar
    public float healthPercentage; // 0.0 a 1.0
    public int reboots; // Cantidad de reinicios fallidos restantes
    public int score; // Puntuación acumulada
    public Vector2 lastCheckpointPosition; // Última terminal tocada
    public int currentZoneIndex; // Build Settings index for the saved scene
    public string sceneName;
    public List<int> keyFragments = new List<int>();
    public bool hasSecretKey;
    public bool hasBossKey;
    public List<string> collectedPickups = new List<string>();
    public string weaponName = "";
    public bool bossDefeated;
    public bool weaponIsBurst;
    public int weaponBurstCount = 3;
    public float weaponBurstInterval = 0.08f;
    public List<string> completedWaveArenas = new List<string>();

    // Constructor por defecto
    public SaveData() { }

    // Constructor con datos
    public SaveData(float healthPct, int reboots, int score, Vector2 position, int zoneIndex,
        List<int> keys = null, string sceneName = "", bool hasSecretKey = false, bool hasBossKey = false,
        List<string> pickups = null, string weaponName = "", bool bossDefeated = false,
        bool weaponIsBurst = false, int weaponBurstCount = 3, float weaponBurstInterval = 0.08f,
        List<string> completedWaveArenas = null)
    {
        this.healthPercentage = healthPct;
        this.reboots = reboots;
        this.score = score;
        this.lastCheckpointPosition = position;
        this.currentZoneIndex = zoneIndex;
        this.keyFragments = keys != null ? new List<int>(keys) : new List<int>();
        this.sceneName = sceneName;
        this.hasSecretKey = hasSecretKey;
        this.hasBossKey = hasBossKey;
        this.collectedPickups = pickups != null ? new List<string>(pickups) : new List<string>();
        this.weaponName = weaponName ?? "";
        this.bossDefeated = bossDefeated;
        this.weaponIsBurst = weaponIsBurst;
        this.weaponBurstCount = Mathf.Max(1, weaponBurstCount);
        this.weaponBurstInterval = Mathf.Max(0.01f, weaponBurstInterval);
        this.completedWaveArenas = completedWaveArenas != null ? new List<string>(completedWaveArenas) : new List<string>();
    }
}

/// <summary>
/// SaveSystem se encarga de leer/escribir el archivo de guardado en la ruta de persistencias del sistema.
/// Soporta múltiples ranuras de guardado (aunque por defecto usa la ranura 0).
/// </summary>
public class SaveSystem
{
    // Ruta del archivo de guardado (en la carpeta de persistencias de la aplicación)
    private const string defaultSavePath = "/savefile.json";
    private string savePath;

    public SaveSystem()
    {
        // Construir la ruta completa: Application.persistentDataPath + nombre de archivo
        savePath = Application.persistentDataPath + defaultSavePath;
        Debug.Log("[SaveSystem] Ruta de guardado inicializada: " + savePath);
    }

    /// <summary>
    /// Guarda los datos actuales en el archivo JSON.
    /// </summary>
    /// <param name "data">Estructura SaveData con la información a persistir.</param>
    public void Save(SaveData data)
    {
        try
        {
            // Serializar a JSON con formato legible (2 espacios de indentación)
            string json = JsonUtility.ToJson(data, true);

            // Escribir el archivo
            File.WriteAllText(savePath, json);

            Debug.Log("[SavePartida] Partida guardada exitosamente en: " + savePath);
        }
        catch (Exception e)
        {
            Debug.LogError("[SaveSystem] Error al guardar la partida: " + e.Message);
        }
    }

    /// <summary>
    /// Carga los datos desde el archivo JSON.
    /// </summary>
    /// <returns>Estructura SaveData con los datos cargados, o null si no hay archivo.</returns>
    public SaveData Load()
    {
        // Verificar si el archivo existe
        if (File.Exists(savePath))
        {
            try
            {
                // Leer el contenido del archivo
                string json = File.ReadAllText(savePath);

                // Deserializar de JSON a SaveData
                // JsonUtility requiere que la clase y sus miembros sean [Serializable]
                SaveData data = JsonUtility.FromJson<SaveData>(json);
                if (data == null) return null;
                if (data.keyFragments == null) data.keyFragments = new List<int>();
                if (data.collectedPickups == null) data.collectedPickups = new List<string>();
                if (data.weaponName == null) data.weaponName = "";
                if (data.completedWaveArenas == null) data.completedWaveArenas = new List<string>();

                Debug.Log("[SavePartida] Partida cargada exitosamente desde: " + savePath);
                Debug.Log($"[SaveData] Salud: {data.healthPercentage}, Rebotes: {data.reboots}, Puntuación: {data.score}, Zona: {data.currentZoneIndex}, Fragmentos: {data.keyFragments.Count}, SecretKey: {data.hasSecretKey}, BossKey: {data.hasBossKey}, Pickups: {data.collectedPickups.Count}, BossDefeated: {data.bossDefeated}");

                return data;
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Error al leer el archivo de guardado: " + e.Message);
                return null;
            }
        }
        else
        {
            // No hay archivo de guardado: retornar datos por defecto (nueva partida)
            Debug.Log("[SavePartida] No existe archivo de guardado. Iniciando nueva partida.");

            // Retornar datos iniciales: HP 100%, 3 rebotes, 0 puntos, zona 0
            SaveData defaultData = new SaveData(1f, 3, 0, Vector2.zero, 0);
            return defaultData;
        }
    }

    /// <summary>
    /// Elimina el archivo de guardado actual (útil para reiniciar el juego).
    /// </summary>
    public void DeleteSave()
    {
        try
        {
            if (File.Exists(savePath))
            {
                File.Delete(savePath);
                Debug.Log("[SaveSystem] Archivo de guardado eliminado.");
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[SaveSystem] Error al eliminar el archivo: " + e.Message);
        }
    }

    /// <summary>
    /// Verifica si existe un archivo de guardado.
    /// </summary>
    /// <returns>True si el archivo existe, False en caso contrario.</returns>
    public bool HasSaveFile()
    {
        return File.Exists(savePath);
    }
}
