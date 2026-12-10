using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum GameResult
{
    Victory,
    Defeat
}

public class GameResultUI : MonoBehaviour
{
    private const string VictoryMessage = "VICTORY";
    private const string DefeatMessage = "GAME OVER";
    private const string RetryLabel = "RETRY";
    private const string PlayAgainLabel = "PLAY AGAIN";

    public static GameResultUI Instance { get; private set; }

    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button playAgainButton;
    [SerializeField] private TMP_Text playAgainLabel;

    private bool resultShown;
    private bool restartRequested;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (playAgainLabel == null && playAgainButton != null)
        {
            playAgainLabel = playAgainButton.GetComponentInChildren<TMP_Text>(true);
        }

        if (playAgainButton != null)
        {
            playAgainButton.onClick.AddListener(RestartGame);
        }

        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (playAgainButton != null)
        {
            playAgainButton.onClick.RemoveListener(RestartGame);
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void Show(GameResult result)
    {
        if (resultShown)
        {
            return;
        }

        resultShown = true;

        if (resultText != null)
        {
            resultText.text = result == GameResult.Victory
                ? VictoryMessage
                : DefeatMessage;
        }

        if (playAgainLabel != null)
        {
            playAgainLabel.SetText(result == GameResult.Victory ? PlayAgainLabel : RetryLabel);
        }

        GameInput.Instance?.DisableGameplayInput();
        SoundManager.Play(result == GameResult.Victory
            ? SoundId.Victory
            : SoundId.Lose);
        gameObject.SetActive(true);
    }

    public void RestartGame()
    {
        if (restartRequested)
        {
            return;
        }

        restartRequested = true;
        if (playAgainButton != null)
        {
            playAgainButton.interactable = false;
        }

        Time.timeScale = 1f;
        Scene activeScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(activeScene.buildIndex);
    }
}
