using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

public class DeathScreen : MonoBehaviour
{
    [Header ("Wire in Inspector")]
    [Tooltip("The panel child (text and buttons) starts hidden")]
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private GameObject continueButton;
    [SerializeField] PlayerRespawn playerRespawn;



    [Header("Timing")]
    [Tooltip("Real-time Seconds from tdeath to the panel showing")]
    [SerializeField] private float showDelay = 2f;

    [Header("Listening to Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;

    private Coroutine showRoutine;

    
    private void Awake()
    {
        deathPanel.SetActive(false);
    }

    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += OnPlayerStateChanged;
    }

    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= OnPlayerStateChanged;
    }

    private void OnPlayerStateChanged(EPlayerState state)
    {
        if (state == EPlayerState.Dead)
        {
            if (showRoutine == null && !deathPanel.activeSelf)
            {
                showRoutine = StartCoroutine(ShowDeathPanel());
            }
        }
        else if (state == EPlayerState.Idle)
        {
            Hide();
        }
    }



    private IEnumerator ShowDeathPanel()
    {
        float waited = 0f;
        while (waited < showDelay)
        {
            if (!PauseMenu.IsPaused)
            {
                waited += Time.unscaledDeltaTime;
            }
            yield return null;
        }
        showRoutine = null;
        deathPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(continueButton);
        }
    }

    public void OnContinuePressed()
    {
        playerRespawn.RespawnNow();
        Hide();
    }

    private void Hide()
    {
        if (showRoutine != null)
        {
            StopCoroutine(showRoutine);
            showRoutine = null;
        }
        if (!deathPanel.activeSelf)
        {
            return;
        }
        deathPanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

    }
}
