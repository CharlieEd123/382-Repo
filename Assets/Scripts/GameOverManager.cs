using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// LOSS CONDITION. Put this on an empty GameObject called "GameManager".
///
/// Every frame it watches the player's health (the FloatVariableSO from Lab 8).
/// When health reaches 0 it:
///   1. shows the "GAME OVER" panel,
///   2. switches off the player's controls (and anything else you list),
///   3. waits a few seconds,
///   4. restarts the scene, with the health refilled.
/// </summary>
public class GameOverManager : MonoBehaviour
{
    [Header("Health")]
    [Tooltip("The player's health asset (the FloatVariableSO from Lab 8, e.g. PlayerHealth).")]
    [SerializeField] private FloatVariableSO currentHealth;

    [Tooltip("OPTIONAL. The 'health changed' event asset (e.g. OnHealthChanged). If set, it is raised after the health is refilled so the health bar updates.")]
    [SerializeField] private GameEventSO onHealthChanged;

    [Header("Game over")]
    [Tooltip("A UI panel with the text 'GAME OVER'. Leave it switched OFF in the Hierarchy; the script turns it on.")]
    [SerializeField] private GameObject gameOverPanel;

    [Tooltip("Seconds the GAME OVER screen shows before the scene restarts.")]
    [SerializeField] private float restartDelay = 3f;

    [Tooltip("Scripts to switch off when the game is over (e.g. the player's movement and melee scripts, the AI).")]
    [SerializeField] private MonoBehaviour[] disableOnGameOver;

    public bool IsGameOver { get; private set; }

    // The health the player starts with, remembered when the scene starts so it can be refilled after a game over.
    private float startHealth = 100f;

    private void Start()
    {
        Time.timeScale = 1f;   // in case a previous run ended while paused

        if (currentHealth != null && currentHealth.value > 0f)
            startHealth = currentHealth.value;

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }

    private void Update()
    {
        if (IsGameOver || currentHealth == null) return;

        if (currentHealth.value <= 0f)
            GameOver();
    }

    // Can also be called from anywhere, for example a UnityEvent or another script.
    public void GameOver()
    {
        if (IsGameOver) return;
        IsGameOver = true;

        Debug.Log("GAME OVER");

        if (gameOverPanel != null) gameOverPanel.SetActive(true);

        foreach (MonoBehaviour script in disableOnGameOver)
            if (script != null) script.enabled = false;

        StartCoroutine(RestartRoutine());
    }

    private IEnumerator RestartRoutine()
    {
        yield return new WaitForSecondsRealtime(restartDelay);

        // A ScriptableObject keeps its value when the scene reloads, so refill the health first.
        if (currentHealth != null)
        {
            currentHealth.value = startHealth;
            if (onHealthChanged != null) onHealthChanged.Raise();
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}