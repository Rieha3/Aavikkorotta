using System;
using TMPro;
using UnityEngine;

public class Debugger : MonoBehaviour
{
    private Canvas debugCanvas;
    [SerializeField] private TextMeshProUGUI playerStateText;
    [SerializeField] private TextMeshProUGUI speedText;
    [SerializeField] private Animator animator;

    public bool isDebugging = false;

    [Header("Listening to Eveents")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;


    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += UpdatePlayerStateText;
    }
    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= UpdatePlayerStateText;
    }

    private void Start()
    {
        debugCanvas = GetComponentInChildren<Canvas>();
        if(!isDebugging && debugCanvas != null)
        {
            debugCanvas.gameObject.SetActive(false);
        }
    }

    private void FixedUpdate()
    {
        if (!isDebugging)
            return;

        if(animator != null)
        {
            float speed = animator.GetFloat("Speed");
            speedText.text = "Speed: " + Math.Round(speed, 2);
        }
    }

    private void UpdatePlayerStateText(EPlayerState playerState)
    {
        if(playerStateText != null)
        {
            playerStateText.text = "State: " + Enum.GetName(typeof(EPlayerState), playerState);
        }
    }
}
