using UnityEngine;
using UnityEngine.SceneManagement; // Necesario para cambiar de escenas
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    // Esto crea un "Singleton", permitiendo que otros scripts hablen con el GameManager fácilmente
    public static GameManager Instance;

    [Header("Sistema de Checkpoints")]
    public Vector2 lastCheckpointPos;

    [Header("Estadísticas Persistentes del Jugador")]
    private int savedHealth = -1;
    private float savedEnergy = -1f;

    [Header("Posicionamiento entre Escenas")]
    public string targetSpawnPointID = ""; // Almacena el ID del SpawnPoint al que debemos mover al jugador

    [Header("Estado Persistente de la Lámpara")]
    private float savedFlashlightBattery = 100f;
    private bool savedFlashlightIsOn = false;

    [Header("Objetos Recogidos (Persistencia)")]
    // Hashset es más eficiente para buscar IDs que una List normal

    [Header("Enemigos Eliminados (Persistencia)")]
    public HashSet<string> defeatedEnemyIDs = new HashSet<string>();

    public HashSet<string> collectedItemsIDs = new HashSet<string>();
    private HashSet<string> registeredEntityIDs = new HashSet<string>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            // Mantiene todo el grupo MANAGERS vivo entre escenas
            DontDestroyOnLoad(transform.root.gameObject);
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // Al iniciar, el primer "checkpoint" es donde el jugador empieza el nivel
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            lastCheckpointPos = player.transform.position;
        }
    }

    // El Checkpoint llamará a esta función
    public void UpdateCheckpoint(Vector2 newPosition)
    {
        lastCheckpointPos = newPosition;
        Debug.Log("Checkpoint Guardado en: " + lastCheckpointPos);
    }

    // El Player llamará a esta función al morir
    public void RespawnPlayer(GameObject player)
    {
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            // Detiene cualquier fuerza de caída o movimiento horizontal
            rb.linearVelocity = Vector2.zero;
        }

        player.transform.position = lastCheckpointPos;

        Player playerScript = player.GetComponent<Player>();
        if (playerScript != null)
        {
            playerScript.ResetStats();
        }
    }


    /// <summary>
    /// Guarda el estado actual del jugador antes de cambiar de escena o al sufrir cambios.
    /// </summary>
    public void SavePlayerStats(int health, float energy)
    {
        savedHealth = health;
        savedEnergy = energy;
    }

    /// <summary>
    /// Carga las estadísticas guardadas en el jugador de la nueva escena.
    /// </summary>
    public void LoadPlayerStats(Player player)
    {
        if (savedHealth < 0) // Primera vez que inicia el juego
        {
            savedHealth = player.maxHealth;
            savedEnergy = player.maxEnergy;
        }

        player.currentHealth = savedHealth;
        player.currentEnergy = savedEnergy;
    }

    /// <summary>
    /// Carga la escena y guarda el ID del SpawnPoint destino
    /// </summary>
    public void LoadNextScene(string sceneName, string spawnID = "")
    {
        targetSpawnPointID = spawnID;

        Player player = FindFirstObjectByType<Player>();
        if (player != null)
        {
            SavePlayerStats(player.currentHealth, player.currentEnergy);
        }

        // Guardar estado de la linterna
        if (FlashlightController.Instance != null)
        {
            SaveFlashlightStats(FlashlightController.Instance.currentBattery, FlashlightController.Instance.isOn);
        }

        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }

    /// <summary>
    /// Guarda el nivel de batería y el estado de encendido de la linterna.
    /// </summary>
    public void SaveFlashlightStats(float battery, bool isOn)
    {
        savedFlashlightBattery = battery;
        savedFlashlightIsOn = isOn;
    }

    /// <summary>
    /// Carga el estado guardado de la linterna al iniciar en una nueva escena.
    /// </summary>
    public void LoadFlashlightStats(out float battery, out bool isOn)
    {
        battery = savedFlashlightBattery;
        isOn = savedFlashlightIsOn;
    }

    /// <summary>
    /// Registra el ID de un objeto para que no vuelva a aparecer
    /// </summary>
    public void RegisterCollectedItem(string itemID)
    {
        if (string.IsNullOrWhiteSpace(itemID))
        {
            Debug.LogWarning("[GameManager] No se puede registrar un objeto recogido sin ID.");
            return;
        }

        if (!collectedItemsIDs.Contains(itemID))
        {
            collectedItemsIDs.Add(itemID);
        }
    }

    /// <summary>
    /// Devuelve true si el objeto ya fue recogido previamente
    /// </summary>
    public bool IsItemCollected(string itemID)
    {
        return !string.IsNullOrWhiteSpace(itemID) && collectedItemsIDs.Contains(itemID);
    }

    public void RegisterEntity(string entityID)
    {
        if (string.IsNullOrWhiteSpace(entityID))
        {
            Debug.LogWarning("[GameManager] No se puede registrar una entidad sin ID.");
            return;
        }

        registeredEntityIDs.Add(entityID);
    }

    public bool IsEntityRegistered(string entityID)
    {
        return !string.IsNullOrWhiteSpace(entityID) && registeredEntityIDs.Contains(entityID);
    }

    /// <summary>
    /// Registra el ID único de un enemigo derrotado para que no reaparezca al cambiar de escena.
    /// </summary>
    public void RegisterDefeatedEnemy(string enemyID)
    {
        if (!string.IsNullOrEmpty(enemyID) && !defeatedEnemyIDs.Contains(enemyID))
        {
            defeatedEnemyIDs.Add(enemyID);
        }
    }

    /// <summary>
    /// Comprueba si el enemigo ya fue eliminado previamente en esta partida.
    /// </summary>
    public bool IsEnemyDefeated(string enemyID)
    {
        return !string.IsNullOrEmpty(enemyID) && defeatedEnemyIDs.Contains(enemyID);
    }

    private struct SavedEnemyRecord
    {
        public Vector3 position;
        public float timestamp;
    }

    private Dictionary<string, SavedEnemyRecord> enemyRecords = new Dictionary<string, SavedEnemyRecord>();

    /// <summary>
    /// Guarda la última posición y el tiempo exacto en que el jugador salió de la escena.
    /// </summary>
    public void SaveEnemyState(string id, Vector3 position)
    {
        if (string.IsNullOrEmpty(id)) return;

        enemyRecords[id] = new SavedEnemyRecord
        {
            position = position,
            timestamp = Time.time
        };
    }

    /// <summary>
    /// Recupera la posición guardada y calcula cuántos segundos pasaron desde que el jugador se fue.
    /// </summary>
    public bool TryGetEnemyState(string id, out Vector3 savedPosition, out float elapsedSeconds)
    {
        if (!string.IsNullOrEmpty(id) && enemyRecords.TryGetValue(id, out SavedEnemyRecord record))
        {
            savedPosition = record.position;
            elapsedSeconds = Mathf.Max(0f, Time.time - record.timestamp);
            return true;
        }

        savedPosition = Vector3.zero;
        elapsedSeconds = 0f;
        return false;
    }

    /// <summary>
    /// Elimina el estado guardado si el enemigo muere definitivamente.
    /// </summary>
    public void RemoveEnemyState(string id)
    {
        if (!string.IsNullOrEmpty(id) && enemyRecords.ContainsKey(id))
        {
            enemyRecords.Remove(id);
        }
    }

}

