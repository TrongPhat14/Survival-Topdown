using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerProgression))]
public class LevelUpUpgradeController : MonoBehaviour
{
    private const int ChoiceCount = 3;

    [SerializeField] private LevelUpUpgradeView view;

    private readonly List<PlayerUpgradeData> availableUpgrades = new List<PlayerUpgradeData>();
    private readonly List<PlayerUpgradeData> choices = new List<PlayerUpgradeData>(ChoiceCount);
    private PlayerProgression progression;
    private PauseController pauseController;
    private int pendingChoices;
    private bool selectionOpen;

    private void Awake()
    {
        progression = GetComponent<PlayerProgression>();
        availableUpgrades.AddRange(
            Resources.LoadAll<PlayerUpgradeData>("Upgrades"));

        if (availableUpgrades.Count == 0)
        {
            Debug.LogError(
                "No PlayerUpgradeData assets found in Resources/Upgrades.",
                this);
            enabled = false;
            return;
        }

        if (view == null)
        {
            view = FindFirstObjectByType<LevelUpUpgradeView>(
                FindObjectsInactive.Include);
        }

        if (view == null || !view.IsConfigured)
        {
            Debug.LogError(
                "LevelUpUpgradeView is missing or not configured in the scene hierarchy.",
                this);
            enabled = false;
            return;
        }

        view.ChoiceSelected += HandleChoiceSelected;
        view.Hide();
    }

    private void OnEnable()
    {
        if (progression != null)
        {
            progression.LevelsGained += HandleLevelsGained;
        }
    }

    private void OnDisable()
    {
        if (progression != null)
        {
            progression.LevelsGained -= HandleLevelsGained;
        }

        CloseSelection();
    }

    private void OnDestroy()
    {
        if (view != null)
        {
            view.ChoiceSelected -= HandleChoiceSelected;
        }
    }

    private void HandleLevelsGained(int count)
    {
        pendingChoices += Mathf.Max(0, count);

        if (!selectionOpen)
        {
            ShowNextSelection();
        }
    }

    private void ShowNextSelection()
    {
        while (pendingChoices > 0)
        {
            BuildChoices();

            if (choices.Count == 0)
            {
                pendingChoices--;
                continue;
            }

            if (pauseController == null)
            {
                pauseController = PauseController.Instance;
                if (pauseController == null)
                {
                    Debug.LogError("Level-up choices require a PauseController in the scene.", this);
                    pendingChoices = 0;
                    return;
                }
                pauseController.RequestPause(this);
            }

            selectionOpen = true;
            view.Show(choices, progression);
            return;
        }

        CloseSelection();
    }

    private void BuildChoices()
    {
        choices.Clear();
        List<PlayerUpgradeData> eligible = new(availableUpgrades.Count);

        foreach (PlayerUpgradeData upgrade in availableUpgrades)
        {
            if (progression.CanApplyUpgrade(upgrade))
            {
                eligible.Add(upgrade);
            }
        }

        int count = Mathf.Min(ChoiceCount, eligible.Count);
        for (int i = 0; i < count; i++)
        {
            int selectedIndex = Random.Range(0, eligible.Count);
            choices.Add(eligible[selectedIndex]);
            eligible.RemoveAt(selectedIndex);
        }
    }

    private void HandleChoiceSelected(PlayerUpgradeData upgrade)
    {
        if (!selectionOpen || !progression.ApplyUpgrade(upgrade))
        {
            return;
        }

        pendingChoices = Mathf.Max(0, pendingChoices - 1);
        selectionOpen = false;
        view.Hide();
        ShowNextSelection();
    }

    private void CloseSelection()
    {
        if (selectionOpen && view != null)
        {
            view.Hide();
        }
        selectionOpen = false;
        if (pauseController != null)
        {
            pauseController.ReleasePause(this);
        }
        pauseController = null;
    }
}
