using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Created for SampleScene at runtime; no scene or prefab wiring is required.
public sealed class WaveDirector : MonoBehaviour
{
    public static WaveDirector Instance { get; private set; }
    readonly List<GameObject> templates = new List<GameObject>();
    // Capture live collider bounds before templates are disabled (inactive bounds are empty).
    readonly List<Bounds> spawnBounds = new List<Bounds>();
    int unspawned;
    int nextSpawn;
    float retrySpawnAt;
    readonly List<bool?> pending = new List<bool?>(); // null = destroyed, bool = contact
    WaveProgress progress;
    PlayerHealth player;
    Transform templateRoot;
    bool shuttingDown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        SceneManager.sceneLoaded += SceneLoaded;
        Bootstrap(SceneManager.GetActiveScene());
    }

    static void SceneLoaded(Scene scene, LoadSceneMode mode) { Bootstrap(scene); }

    static void Bootstrap(Scene scene)
    {
        if (scene.name != "SampleScene" || Instance != null) return;
        var root = new GameObject("Wave Director (runtime)");
        SceneManager.MoveGameObjectToScene(root, scene);
        root.AddComponent<WaveDirector>().Initialize();
    }

    void Initialize()
    {
        Instance = this;
        player = FindObjectOfType<PlayerHealth>();
        var initial = FindObjectsOfType<EnemyFollow>();
        if (player == null || initial.Length == 0)
        {
            Debug.LogWarning("Wave Director requires a player and at least one EnemyFollow in SampleScene.");
            return;
        }

        progress = new WaveProgress(initial.Length);
        var storage = new GameObject("Inactive enemy templates");
        storage.transform.SetParent(transform, false);
        storage.SetActive(false);
        templateRoot = storage.transform;
        foreach (var enemy in initial)
        {
            // Inactive parent prevents a live clone from participating in physics or Update.
            var template = Instantiate(enemy.gameObject, templateRoot, true);
            template.SetActive(false);
            templates.Add(template);
            var colliders = enemy.GetComponentsInChildren<Collider>();
            Bounds bounds = new Bounds(enemy.transform.position, Vector3.zero);
            bool hasCollider = false;
            foreach (var collider in colliders)
            {
                if (!collider.enabled || !collider.gameObject.activeInHierarchy) continue;
                if (!hasCollider) { bounds = collider.bounds; hasCollider = true; }
                else bounds.Encapsulate(collider.bounds);
            }
            // An unknown volume is never safe to spawn.
            if (!hasCollider) Debug.LogWarning("Wave enemy has no enabled collider; its spawns will be deferred.");
            bounds.center -= enemy.transform.position;
            spawnBounds.Add(bounds);
            enemy.player = player.transform;
            var marker = enemy.GetComponent<WaveEnemy>();
            if (marker == null) marker = enemy.gameObject.AddComponent<WaveEnemy>();
            marker.Initialize(this);
        }
    }

    public void EnemyDestroyed() { if (!shuttingDown) pending.Add(null); }
    public void EnemyContact(bool survived) { if (!shuttingDown) pending.Add(survived); }
    public void PlayerDied() { if (progress != null) progress.PlayerDied(); }

    void LateUpdate()
    {
        if (progress == null || PlayerHealth.IsPaused) return;
        bool wasWaiting = progress.State == WaveState.Waiting;
        progress.AdvanceTime(Time.deltaTime);
        if (wasWaiting && progress.State == WaveState.Active)
        {
            unspawned = progress.WaveSize;
            nextSpawn = 0;
            SpawnWave();
        }
        foreach (var contact in pending)
        {
            if (contact.HasValue) progress.EnemyContact(contact.Value);
            else progress.EnemyKilled();
        }
        pending.Clear();
        if (progress.State == WaveState.Victory)
        {
            player.ShowVictory(progress.TotalDuration, progress.LastWaveDuration);
            return;
        }
        if (progress.State == WaveState.Active && unspawned > 0 && Time.time >= retrySpawnAt)
            SpawnWave();
    }

    void SpawnWave()
    {
        Physics.SyncTransforms();
        while (unspawned > 0)
        {
            int templateIndex = nextSpawn % templates.Count;
            var template = templates[templateIndex];
            Bounds bounds = spawnBounds[templateIndex];
            Vector3 position = Vector3.zero;
            bool found = false;
            if (bounds.size.sqrMagnitude > 0f)
            {
                // Try the original locations first, then a small grid around them.
                // The conservative world-space box includes every live template collider.
                for (int ring = 0; ring <= 2 && !found; ring++)
                for (int area = 0; area < templates.Count && !found; area++)
                for (int x = -ring; x <= ring && !found; x++)
                for (int z = -ring; z <= ring && !found; z++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) != ring) continue;
                    Vector3 origin = templates[(templateIndex + area) % templates.Count].transform.position;
                    Vector3 candidate = origin + new Vector3(x * 2.5f, 0f, z * 2.5f);
                    Vector3 extents = bounds.extents + new Vector3(0.1f, 0f, 0.1f);
                    if (Physics.CheckBox(candidate + bounds.center, extents, Quaternion.identity,
                        Physics.AllLayers, QueryTriggerInteraction.Collide)) continue;
                    position = candidate;
                    found = true;
                }
            }
            if (!found)
            {
                if (retrySpawnAt == 0f)
                    Debug.LogWarning("Wave spawn areas are blocked; remaining enemies will retry until safe space is available.");
                retrySpawnAt = Time.time + 1f;
                return;
            }

            var enemy = Instantiate(template, templateRoot, true);
            enemy.transform.SetParent(null, true);
            enemy.transform.position = position;
            enemy.GetComponent<EnemyFollow>().player = player.transform;
            var marker = enemy.GetComponent<WaveEnemy>();
            if (marker == null) marker = enemy.AddComponent<WaveEnemy>();
            marker.Initialize(this);
            enemy.SetActive(true);
            // Make this clone visible to the next query even with autoSyncTransforms off.
            Physics.SyncTransforms();
            unspawned--;
            nextSpawn++;
        }
        retrySpawnAt = 0f;
    }

    void OnGUI()
    {
        if (PlayerHealth.IsPaused || progress == null || progress.State == WaveState.Victory || progress.State == WaveState.Defeat) return;
        var style = new GUIStyle(GUI.skin.label);
        style.alignment = TextAnchor.MiddleCenter;
        style.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.035f), 18, 32);
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(0, 10, Screen.width, 40), "Wave " + progress.WaveNumber + " / 5    Enemies: " + progress.RemainingEnemies, style);
        if (progress.State == WaveState.Waiting)
        {
            style.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.06f), 24, 52);
            string countdown = "Next wave in " + Mathf.CeilToInt(progress.WaitRemaining);
            string waveTime = "Wave " + progress.WaveNumber + " time: " + WaveProgress.FormatDuration(progress.LastWaveDuration);
            float panelWidth = Mathf.Min(Screen.width, Mathf.Max(style.CalcSize(new GUIContent(countdown)).x, style.CalcSize(new GUIContent(waveTime)).x) + 48f);
            var panel = new Rect((Screen.width - panelWidth) * 0.5f, Screen.height * 0.42f, panelWidth, 120f);
            Color previousColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.72f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = previousColor;
            GUI.Label(new Rect(panel.x, panel.y, panel.width, 65f), countdown, style);
            style.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.035f), 18, 32);
            GUI.Label(new Rect(panel.x, panel.y + 65f, panel.width, 45f), waveTime, style);
        }
    }

    void OnDestroy()
    {
        shuttingDown = true;
        if (Instance == this) Instance = null;
    }
}
