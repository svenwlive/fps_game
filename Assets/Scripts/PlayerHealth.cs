using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    public int health = 3;
    public TMP_Text HealthText;
    bool gameOver;
    CursorLockMode previousCursorLock;
    bool previousCursorVisible;
    
    // Start is called before the first frame update
    void Start()
    {
        // Keep the serialized scene reference, but do not draw the old fixed-position HUD.
        if (HealthText != null) HealthText.enabled = false;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void OnTriggerEnter(Collider col)
    {
        if (gameOver) return;
        if (col.CompareTag("Enemy"))
        {
            var enemy = col.GetComponentInParent<WaveEnemy>();
            if (enemy != null && !enemy.TryContact()) return;
            health--;
            if (enemy != null)
            {
                enemy.ReportContact(health > 0);
                Destroy(enemy.gameObject);
            }
            else Destroy(col.gameObject);

            if (health <= 0)
            {
                ShowGameOver();
            }
        }

        if (col.GetComponentInParent<SpikeHazard>() != null)
        {
            health--;
            if (health <= 0)
            {
                ShowGameOver();
            }
        }

        if (col.CompareTag("Healthpack"))
        {
            health++;
            Destroy(col.gameObject); //destroy healthpack on contact after receiving health
        }
    }

    float victoryDuration;
    float finalWaveDuration;
    public void ShowVictory(float totalDuration, float waveDuration)
    {
        if (gameOver) return;
        victoryDuration = totalDuration;
        finalWaveDuration = waveDuration;
        EndGame(true);
    }

    void ShowGameOver()
    {
        if (WaveDirector.Instance != null) WaveDirector.Instance.PlayerDied();
        EndGame(false);
    }

    bool victory;
    void EndGame(bool won)
    {
        if (gameOver) return;
        victory = won;
        gameOver = true;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnGUI()
    {
        if (!gameOver)
        {
            var healthStyle = new GUIStyle(GUI.skin.label);
            healthStyle.alignment = TextAnchor.MiddleLeft;
            healthStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.035f), 18, 32);
            healthStyle.normal.textColor = Color.white;
            string text = "Health: " + health;
            float panelWidth = Mathf.Min(Screen.width - 20f, healthStyle.CalcSize(new GUIContent(text)).x + 24f);
            float panelHeight = healthStyle.fontSize + 16f;
            var panel = new Rect(10f, 10f, panelWidth, panelHeight);
            Color previousColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.72f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = previousColor;
            GUI.Label(new Rect(panel.x + 12f, panel.y, panel.width - 24f, panel.height), text, healthStyle);
            return;
        }

        float width = Mathf.Min(440f, Screen.width - 20f);
        float height = Mathf.Min(300f, Screen.height - 20f);
        float x = (Screen.width - width) / 2f;
        float y = (Screen.height - height) / 2f;
        GUI.Box(new Rect(x, y, width, height), "");
        var title = new GUIStyle(GUI.skin.label);
        title.alignment = TextAnchor.MiddleCenter;
        title.fontSize = Mathf.RoundToInt(Mathf.Clamp(height * 0.2f, 20f, 44f));
        title.normal.textColor = Color.white;
        GUI.Label(new Rect(x, y + height * 0.06f, width, height * 0.24f), victory ? "VICTORY" : "GAME OVER", title);
        if (victory)
        {
            var timeStyle = new GUIStyle(title);
            timeStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(height * 0.10f, 16f, 24f));
            GUI.Label(new Rect(x, y + height * 0.34f, width, height * 0.12f), "Wave 5: " + WaveProgress.FormatDuration(finalWaveDuration), timeStyle);
            GUI.Label(new Rect(x, y + height * 0.50f, width, height * 0.12f), "Total time: " + WaveProgress.FormatDuration(victoryDuration), timeStyle);
        }
        var button = new GUIStyle(GUI.skin.button);
        button.fontSize = Mathf.RoundToInt(Mathf.Clamp(height * 0.12f, 16f, 26f));
        if (GUI.Button(new Rect(x + width * 0.2f, y + height * 0.70f, width * 0.6f, height * 0.20f), "Restart", button))
        {
            gameOver = false;
            Time.timeScale = 1f;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
            var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            // The project may be played in the editor before scenes are added to Build Settings.
            if (scene.buildIndex < 0)
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
            else
#endif
                SceneManager.LoadScene(scene.buildIndex);
        }
    }

    void OnDestroy()
    {
        // Avoid leaving the editor or another scene paused if this object is removed.
        if (!gameOver) return;
        Time.timeScale = 1f;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

}
