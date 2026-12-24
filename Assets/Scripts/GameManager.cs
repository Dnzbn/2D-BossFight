using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [Header("Fighters")]
    public PlayerController player;
    public BossController boss;

    [Header("Player UI")]
    public Image playerHealthBar;
    public TextMeshProUGUI playerHealthText;

    [Header("Boss UI")]
    public Image bossHealthBar;
    public TextMeshProUGUI bossHealthText;
    public TextMeshProUGUI phaseText;

    [Header("Game Over UI")]
    public GameObject gameOverPanel;
    public TextMeshProUGUI gameOverTitle;
    public TextMeshProUGUI gameOverSubtitle;
    public Button restartButton;

    [Header("Audio")]
    public AudioSource music;

    [Header("Timing")]
    public float gameOverDelay = 1.5f;

    public bool isGameOver = false;

    void Start()
    {
        gameOverPanel.SetActive(false);
        phaseText.gameObject.SetActive(false);
        restartButton.onClick.AddListener(Restart);
        UpdateHealthUI();
    }

    void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        // R restarts after game over
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            if (isGameOver)
            {
                Restart();
            }
        }
    }

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ----- UI -----

    public void UpdateHealthUI()
    {
        playerHealthText.text = "Warrior: " + player.health + " / " + player.maxHealth;
        bossHealthText.text = "Evil Wizard: " + boss.health + " / " + boss.maxHealth;

        playerHealthBar.fillAmount = (float)player.health / player.maxHealth;
        bossHealthBar.fillAmount = (float)boss.health / boss.maxHealth;

        playerHealthBar.color = GetBarColor(playerHealthBar.fillAmount);

        // boss bar is purple, and red when he is angry
        if (boss.phase == 2)
        {
            bossHealthBar.color = new Color(0.85f, 0.1f, 0.15f);
        }
        else
        {
            bossHealthBar.color = new Color(0.6f, 0.25f, 0.85f);
        }
    }

    public Color GetBarColor(float amount)
    {
        if (amount > 0.5f)
        {
            return Color.green;
        }
        else if (amount > 0.25f)
        {
            return Color.yellow;
        }
        else
        {
            return Color.red;
        }
    }

    public void ShowPhaseText()
    {
        StartCoroutine(PhaseTextRoutine());
    }

    IEnumerator PhaseTextRoutine()
    {
        phaseText.gameObject.SetActive(true);
        phaseText.text = "PHASE 2\n<size=60%>The wizard is enraged!</size>";

        // music gets a bit faster too
        if (music != null)
        {
            music.pitch = 1.1f;
        }

        yield return new WaitForSeconds(2.5f);
        phaseText.gameObject.SetActive(false);
    }

    public void GameOver(bool playerWon)
    {
        if (isGameOver)
        {
            return;
        }

        isGameOver = true;
        gameOverTitle.text = "GAME OVER";

        if (playerWon)
        {
            gameOverSubtitle.text = "You Win!";
            gameOverSubtitle.color = Color.yellow;
        }
        else
        {
            gameOverSubtitle.text = "You Lose...";
            gameOverSubtitle.color = Color.red;
        }

        StartCoroutine(ShowGameOver());
    }

    IEnumerator ShowGameOver()
    {
        // wait so the death animation can play
        yield return new WaitForSeconds(gameOverDelay);

        gameOverPanel.SetActive(true);
        CanvasGroup panel = gameOverPanel.GetComponent<CanvasGroup>();

        // fade in
        panel.alpha = 0f;
        while (panel.alpha < 1f)
        {
            panel.alpha = panel.alpha + Time.deltaTime * 2f;

            // turn the music down at the same time
            if (music != null && music.volume > 0.15f)
            {
                music.volume = music.volume - Time.deltaTime;
            }
            yield return null;
        }
        panel.alpha = 1f;
    }
}
