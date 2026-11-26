using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class NPCManager : MonoBehaviour
{
    public static NPCManager Instance { get; private set; }
    [SerializeField] private List<Guard> guardList = new List<Guard>();
    [SerializeField] private List<Civilian> civilianList = new List<Civilian>();
    [SerializeField] private bool resetGuards = false;
    [SerializeField] private bool resetCivilians = false;


    [Header("Listening To Events")]
    [SerializeField] private GuardEventChannelSO registerGuardEvent;
    [SerializeField] private GuardEventChannelSO unregisterGuardEvent;

    [SerializeField] private CivilianEventChannelSO registerCivilianEvent;
    [SerializeField] private CivilianEventChannelSO unregisterCivilianEvent;

    public NPC_State globalAlarmState = NPC_State.Calm;


    private void OnEnable()
    {
        registerGuardEvent.OnEventRaised += RegisterGuard;
        unregisterGuardEvent.OnEventRaised += UnregisterGuard;

        registerCivilianEvent.OnEventRaised += RegisterCivilian;
        unregisterCivilianEvent.OnEventRaised += UnregisterCivilian;
    }
    private void OnDisable()
    {
        registerGuardEvent.OnEventRaised -= RegisterGuard;
        unregisterGuardEvent.OnEventRaised -= UnregisterGuard;

        registerCivilianEvent.OnEventRaised -= RegisterCivilian;
        unregisterCivilianEvent.OnEventRaised -= UnregisterCivilian;
    }

    private void Awake()
    {
        if(Instance == null)
            Instance = this;
        else if(Instance != this)
            Destroy(this);

        DontDestroyOnLoad(this);
    }

    private void Start()
    {
        Guard[] guards = FindObjectsByType<Guard>(FindObjectsInactive.Include);
        for (int i = 0; i < guards.Length; i++)
        {
            if (!guardList.Contains(guards[i]))
            {
                guardList.Add(guards[i]);
            }
        }
        Civilian[] civs = FindObjectsByType<Civilian>(FindObjectsInactive.Include);
        for (int i = 0; i < civs.Length; i++)
        {
            if (!civilianList.Contains(civs[i]))
            {
                civilianList.Add(civs[i]);
            }
        }

        StartCoroutine(GlobalAlarmStateRoutine());
    }

    private void Update()
    {
        if(resetGuards)
        {
            ResetAllGuards();
            resetGuards = !resetGuards;
        }
        if(resetCivilians)
        {
            ResetAllCivilians();
            resetCivilians = !resetCivilians;
        }
    }

    IEnumerator GlobalAlarmStateRoutine()
    {
        while(true)
        {
            SetGlobalAlarmState();
            yield return new WaitForSeconds(0.2f);
        }

    }

    private void RegisterGuard(Guard guard)
    {
        if(!guardList.Contains(guard))
            guardList.Add(guard);
    }
    private void UnregisterGuard(Guard guard)
    {
        if (guardList.Contains(guard))
            guardList.Remove(guard);
    }
    private void RegisterCivilian(Civilian civ)
    {
        if (!civilianList.Contains(civ))
            civilianList.Add(civ);
    }
    private void UnregisterCivilian(Civilian civ)
    {
        if (civilianList.Contains(civ))
            civilianList.Remove(civ);
    }

    public void SetGlobalAlarmState()
    {
        List<NPC_State> stateList = new List<NPC_State>();

        for (int i = 0; i < guardList.Count; i++)
        {
            stateList.Add(guardList[i].GetState());
        }

        if(stateList.Contains(NPC_State.Alert))
        {
            globalAlarmState = NPC_State.Alert;
        }
        else if (stateList.Contains(NPC_State.Cautious))
        {
            globalAlarmState = NPC_State.Cautious;
        }
        else
        {
            globalAlarmState = NPC_State.Calm;
        }
    }

    public void ResetAllGuards()
    {
        for (int i = 0; i < guardList.Count; i++)
        {
            guardList[i].ResetGuard();
        }
    }
    public void ResetAllCivilians()
    {
        for (int i = 0; i < civilianList.Count; i++)
        {
            civilianList[i].ResetAll();
        }
    }
    public void ResetAllNPCs()
    {
        resetCivilians = true;
        resetGuards = true;
    }

    public bool TryFindClosestGuard(Vector3 playerPos, out Guard guard)
    {
        guard = null;
        bool foundGuard = false;
        float closestDistance = Mathf.Infinity;

        for (int i = 0; i < guardList.Count; i++)
        {
            float distanceToPlayer = Vector3.Distance(guardList[i].transform.position, playerPos);
            if (distanceToPlayer < closestDistance)
            {
                guard = guardList[i];
                closestDistance = distanceToPlayer;
                foundGuard = true;
            }
        }
        return foundGuard;
    }
    public bool TryFindClosestCivilian(Vector3 playerPos, out Civilian civ)
    {
        civ = null;
        bool foundCiv = false;
        float closestDistance = Mathf.Infinity;

        for (int i = 0; i < civilianList.Count; i++)
        {
            float distanceToPlayer = Vector3.Distance(civilianList[i].transform.position, playerPos);
            if (distanceToPlayer < closestDistance)
            {
                civ = civilianList[i];
                closestDistance = distanceToPlayer;
                foundCiv = true;
            }
        }
        return foundCiv;
    }
}
