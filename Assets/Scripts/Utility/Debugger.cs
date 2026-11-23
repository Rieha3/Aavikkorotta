using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public class Debugger : MonoBehaviour
{
    public static Debugger Instance { get; private set; }

    private GameObject player;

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
    [SerializeField] private GameObject alarm_panel;
    [SerializeField] private TextMeshProUGUI npc_name_text;
    [SerializeField] private TextMeshProUGUI npc_task_text;
    [SerializeField] private TextMeshProUGUI npc_state_text;
    [SerializeField] private TextMeshProUGUI alarm_state_text;

    [SerializeField] private bool _isDebugging = false;

    public Guard SelectedGuard { get; private set; } = null;
    public Civilian SelectedCivilian { get; private set; } = null;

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

        player = GameObject.FindAnyObjectByType<PlayerController>().gameObject;
    }

    private void Update()
    {
        if (Keyboard.current.numpad0Key.wasPressedThisFrame)
        {
            IsDebugging = !IsDebugging;
            if (SelectedGuard != null)
            {
                SelectedGuard.GetComponent<SelectedIndicator>().indicator.SetActive(false);
                SelectedGuard = null;
            }
            if (SelectedCivilian != null)
            {
                SelectedCivilian.GetComponent<SelectedIndicator>().indicator.SetActive(false);
                SelectedCivilian = null;
            }
            npc_debug_panel.SetActive(false);
        }

        if (!IsDebugging)
            return;
        if (player == null)
            return;
        if (NPCManager.Instance == null)
        {
            alarm_panel.gameObject.SetActive(false);
            return;
        }

        alarm_state_text.text = Enum.GetName(typeof(NPC_State), NPCManager.Instance.GetAlarmStatus());

        if(Keyboard.current.numpad2Key.wasPressedThisFrame)
        {
            if (SelectedGuard != null)
            {
                SelectedGuard.GetComponent<SelectedIndicator>().indicator.SetActive(false);
                SelectedGuard = null;
            }
            if (SelectedCivilian != null)
            {
                SelectedCivilian.GetComponent<SelectedIndicator>().indicator.SetActive(false);
                SelectedCivilian = null;
            }
            npc_debug_panel.SetActive(false);
        }

        if (Keyboard.current.numpad8Key.wasPressedThisFrame && NPCManager.Instance.TryFindClosestCivilian(player.transform.position, out Civilian civ))
        {
            if (SelectedGuard != null)
            {
                SelectedGuard.GetComponent<SelectedIndicator>().indicator.SetActive(false);
                SelectedGuard = null;
            }
            if(SelectedCivilian != null)
            {
                SelectedCivilian.GetComponent<SelectedIndicator>().indicator.SetActive(false);
                SelectedCivilian = null;
            }

            SelectedCivilian = civ;
            SelectedCivilian.GetComponent<SelectedIndicator>().indicator.SetActive(true);
            npc_debug_panel.SetActive(true);
        }

        if (Keyboard.current.numpad5Key.wasPressedThisFrame && NPCManager.Instance.TryFindClosestGuard(player.transform.position, out Guard guard))
        {
            if (SelectedGuard != null)
            {
                SelectedGuard.GetComponent<SelectedIndicator>().indicator.SetActive(false);
                SelectedGuard = null;
            }
            if (SelectedCivilian != null)
            {
                SelectedCivilian.GetComponent<SelectedIndicator>().indicator.SetActive(false);
                SelectedCivilian = null;
            }

            SelectedGuard = guard;
            SelectedGuard.GetComponent<SelectedIndicator>().indicator.SetActive(true);
            npc_debug_panel.SetActive(true);
        }

        if(SelectedGuard != null)
        {
            UpdateNPC_Debug(SelectedGuard);
        }
        else if(SelectedCivilian != null)
        {
            UpdateNPC_Debug(SelectedCivilian);
        }
        else if(SelectedGuard == null && SelectedCivilian == null)
        {
            npc_debug_panel.SetActive(false);
        }
    }

    private void FixedUpdate()
    {
        if (!IsDebugging)
            return;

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
        if (NPCManager.Instance == null)
            return;

        if(SelectedGuard != null && SelectedGuard.gameObject.name == entity.name)
        {
            npc_task_text.text = $"Task: {task}";
        }
        else if(SelectedCivilian != null && SelectedCivilian.gameObject.name == entity.name)
        {
            npc_task_text.text = $"Task: {task}";
        }
    }
}
