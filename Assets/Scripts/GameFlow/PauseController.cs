using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(GameInput))]
[DefaultExecutionOrder(-90)]
public sealed class PauseController : MonoBehaviour
{
    public static PauseController Instance { get; private set; }

    private readonly HashSet<MonoBehaviour> owners = new();
    private GameInput gameInput;
    private float resumeTimeScale;

    private void Awake()
    {
        gameInput = GetComponent<GameInput>();
    }

    private void OnEnable()
    {
        if (gameInput == GameInput.Instance)
        {
            Instance = this;
        }
    }

    public void RequestPause(MonoBehaviour owner)
    {
        if (!isActiveAndEnabled || owner == null || !owners.Add(owner) || owners.Count != 1)
        {
            return;
        }

        resumeTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        gameInput.SetGameplayPaused(true);
    }

    public void ReleasePause(MonoBehaviour owner)
    {
        if (owners.Remove(owner) && owners.Count == 0)
        {
            Resume();
        }
    }

    private void OnDisable()
    {
        if (owners.Count > 0)
        {
            owners.Clear();
            Resume();
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Resume()
    {
        Time.timeScale = resumeTimeScale;
        if (gameInput != null)
        {
            gameInput.SetGameplayPaused(false);
        }
    }
}
