using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Debugger : MonoBehaviour
{
    public static Debugger Instance { get; private set; }

    private Canvas debugCanvas;
    [SerializeField] private GameObject player_debug_panel;
    [SerializeField] private TextMeshProUGUI playerStateText;
    [SerializeField] private TextMeshProUGUI playerHealthText;
    [SerializeField] private TextMeshProUGUI speedText;
    [SerializeField] private TextMeshProUGUI velocityXText;
    [SerializeField] private TextMeshProUGUI velocityYText;
    [SerializeField] private Animator animator;



    [Header("NPC Debug")]
    [SerializeField] private GameObject npc_debug_panel;
    [SerializeField] private TextMeshProUGUI npc_name_text;
    [SerializeField] private TextMeshProUGUI npc_task_text;
    [SerializeField] private TextMeshProUGUI npc_state_text;

    [SerializeField] private bool _isDebugging = false;


    private BaseEventData selectedNpc_eventData = null;
    public Guard SelectedGuard { get; private set; } = null;

    public bool IsDebugging
    {
        get
        {
            return _isDebugging;
        }
        set
        {
            if (_isDebugging != value)
            {
                _isDebugging = value;
                debugCanvas.gameObject.SetActive(IsDebugging);
                Debug.Log("DEBUG_MODE: " + IsDebugging);
            }
        }
    }


    [Header("Listening to Events")]
    [SerializeField] private PlayerStateEventChannelSO onPlayerStateChangedEvent;
    [SerializeField] private Vector3EventChannelSO onPlayerVelocityChanged;

    [Header("Broadcast Events")]
    [SerializeField] private BoolEventChannelSO debugModeChangedEvent;




    private void OnValidate()
    {
        if (player_debug_panel == null || npc_debug_panel == null || debugCanvas == null)
            return;

        IsDebugging = _isDebugging;


        if(IsDebugging)
            debugCanvas.gameObject.SetActive(true);
        else
            debugCanvas.gameObject.SetActive(false);

    }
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

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        debugCanvas = GetComponentInChildren<Canvas>();
        if(!_isDebugging && debugCanvas != null)
        {
            debugCanvas.gameObject.SetActive(false);
        }
    }

    private void FixedUpdate()
    {
        if (Keyboard.current.uKey.wasPressedThisFrame)
        {
            IsDebugging = !IsDebugging;
        }

        if (!IsDebugging)
            return;

        if (Selection.activeGameObject == null)
            return;

        if(Selection.activeGameObject.TryGetComponent<Guard>(out Guard guard))
        {
            UpdateNPC_Debug(guard);
            npc_debug_panel.SetActive(true);
        }
        else if (Selection.activeGameObject.TryGetComponent<Civilian>(out Civilian civ))
        {
            UpdateNPC_Debug(civ);
            npc_debug_panel.SetActive(true);
        }
        else
        {
            npc_debug_panel.SetActive(false);
        }
        if(animator != null)
        {
            float speed = animator.GetFloat("Speed");
        }
    }

    public void UpdateNPC_Debug(Guard guard)
    {
        npc_name_text.text = $"Name: {guard.GetNameString()}";
        npc_state_text.text = $"State: {guard.GetStateString()}";
    }
    public void UpdateNPC_Debug(Civilian civ)
    {
        npc_name_text.text = $"Name: {civ.GetNameString()}";
        npc_state_text.text = $"State: {civ.GetStateString()}";
    }

    public void UpdatePlayerHealth(float amount)
    {
        playerHealthText.text = "Health: " + amount;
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

    public void SetNPCTaskText(string task, GameObject entity)
    {
        if (entity == null)
            return;
        if (Selection.activeGameObject == null)
            return;
        //if (!Selection.activeGameObject.TryGetComponent<Civilian>(out Civilian civ) || !Selection.activeGameObject.TryGetComponent<Guard>(out Guard guard))
        //    return;

        if(Selection.activeGameObject.name == entity.name)
        {
            Debug.Log("NPC TASK: " + task);
            npc_task_text.text = $"Task: {task}";
        }
    }
}
