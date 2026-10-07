using System;
using TMPro;
using UnityEngine;

public class Debugger : MonoBehaviour
{
    private Canvas debugCanvas;
    [SerializeField] private TextMeshProUGUI playerStateText;
    [SerializeField] private TextMeshProUGUI speedText;
    [SerializeField] private TextMeshProUGUI velocityXText;
    [SerializeField] private TextMeshProUGUI velocityYText;
    [SerializeField] private Animator animator;

    public bool isDebugging = false;

    [Header("Listening to Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [SerializeField] private Vector3EventChannelSO onPlayerVelocityChanged;


    private void OnEnable()
    {
        onPlayerStateChangedEvent.OnEventRaised += UpdatePlayerStateText;
        onPlayerVelocityChanged.OnEventRaised += UpdateVelocityText;
    }
    private void OnDisable()
    {
        onPlayerStateChangedEvent.OnEventRaised -= UpdatePlayerStateText;
        onPlayerVelocityChanged.OnEventRaised -= UpdateVelocityText;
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
        }
    }

    private void UpdatePlayerStateText(EPlayerState playerState)
    {
        if(playerStateText != null)
        {
            playerStateText.text = "State: " + Enum.GetName(typeof(EPlayerState), playerState);
        }
    }
    private void UpdateVelocityText(Vector3 velocity)
    {

        Vector3 horVelocity = new Vector3(velocity.x, 0, velocity.z);

        speedText.text     = "Speed: "      + Math.Round(velocity.magnitude, 2);
        velocityXText.text = "Velocity X: " + Math.Round(horVelocity.magnitude, 2);
        velocityYText.text = "Velocity Y: " + Math.Round(velocity.y, 2);

    }
}
