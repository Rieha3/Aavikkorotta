using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

public enum ECivilianType
{
    Civilian = 50,
    Vendor = 100,
}
public enum EAreaType
{
    Loiter = 50,
    Vendor = 100,
}

public class Civilian : MonoBehaviour
{

    [field: Header("----- References ---------------------------------------------------")]
    [field: SerializeField] public Transform Player { get; private set; }
    private NavMeshAgent agent;
    private Hearing hearing;
    public Animator animator;
    private BehaviourTree tree;
    private Vector3 startPosition = Vector3.zero;


    [field: Header("----- Behaviour ---------------------------------------------------")]
    [field: SerializeField] public ECivilianType CivilianType { get; private set; }
    [SerializeField] protected NPC_State state = NPC_State.Calm;

    [field: SerializeField] public bool IsInShoppingMode { get; private set; } = true;
    [field: SerializeField] public bool IsInVendingCoolDown { get; private set; } = false;
    [field: SerializeField] public bool IsInMeetCoolDown { get; private set; } = false;

    [field: SerializeField] public Transform GreetTarget { get; private set; }
    [field: SerializeField] public float FindFriendRadius { get; private set; } = 4f;
    [field: SerializeField] public bool IsLookingForFriends { get; private set; } = false;
    [field: SerializeField] public bool HasGreetTarget { get; private set; } = false;
    [field: SerializeField] public bool ReadyToGreet { get; private set; } = false;


    [field: Header("----- Variables ---------------------------------------------------")]

    [field: SerializeField] public float EndLoiterChance { get; private set; } = 15f;
    [field: SerializeField] public float MeetGreetChance { get; private set; } = 50f;

    [field: SerializeField] public float LoiterTime { get; private set; } = 1.5f;
    [field: SerializeField] public float CalmdownTime { get; private set; } = 3f;

    [field: SerializeField] public float RandomReactionTimeMin { get; private set; } = 0f;
    [field: SerializeField] public float RandomReactionTimeMax { get; private set; } = 1.2f;

    [field: SerializeField] public float WalkSpeed { get; private set; } = 1.5f;
    [field: SerializeField] public float RunSpeed { get; private set; } = 4.5f;


    [field: SerializeField] public float VendingCoolDownAmount { get; private set; } = 15f;
    [field: SerializeField] public float MeetCoolDownAmount { get; private set; } = 15f;



    [field: Header("----- Available Areas ---------------------------------------------")]
    [field: SerializeField] public Transform Home { get; private set; }
    [field: SerializeField] public Transform IdleSpot { get; private set; }

    [field: SerializeField] public LoiterArea CurrentLoiterArea { get; private set; }
    [field: SerializeField] public List<Transform> AvailableLoiterAreas { get; private set; } = new List<Transform>();

    [field: SerializeField] public VendingSpot CurrentVendingSpot { get; private set; }
    [field: SerializeField] public List<Transform> AvailableVendorAreas { get; private set; } = new List<Transform>();



    [field: Header("----- Boadcasting Events -----------------------------------------")]
    [SerializeField] private CivilianEventChannelSO registerCivilianEvent;
    [SerializeField] private CivilianEventChannelSO unregisterCivilianEvent;



    [field: Header("----- DEBUG ------------------------------------------------------")]
    [SerializeField] private bool reset = false;

    private float vendingTimer = 0;

    private float randomReactionTime = 0;
    private float alarmTimer = 0;
    private float calmdownTimer = 0;
    private float meetTimer = 0;

    private void OnEnable()
    {
        registerCivilianEvent.RaiseEvent(this);
    }
    private void OnDisable()
    {
        unregisterCivilianEvent.RaiseEvent(this);
        ResetAll();
    }

    private void Awake()
    {
        hearing = GetComponent<Hearing>();
        Player = GameObject.FindAnyObjectByType<PlayerController>().transform;
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        startPosition = new Vector3(transform.position.x, transform.position.y, transform.position.z);

        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        tree = new BehaviourTree("Civilian");

        PrioritySelector actions = new PrioritySelector("Civilian Logic");

        Selector wanderSelector = new Selector("Calm Selector", 0);

        Sequence greetSeq = new("Greet Sequence", 0);
        greetSeq.AddChild(new Leaf("Looking For Friends?", new Condition(LookingForFriends)));
        greetSeq.AddChild(new Leaf("Find Friend",  new FindFriendStrategy(this)));
        greetSeq.AddChild(new Leaf("Wait For Friend", new WaitForFriendStrategy(this)));
        greetSeq.AddChild(new Leaf("Meet & Greet", new MeetGreetStrategy(this, agent)));

        Sequence loiterSeq = new("Loiter Sequence", 0);
        loiterSeq.AddChild(new Leaf("Has Area?", new Condition(HasLoiterAreas)));
        loiterSeq.AddChild(new Leaf("Find Loiter Spot", new FindLoiterArea(this)));
        loiterSeq.AddChild(new Leaf("Loiter", new LoiterStrategy(this, agent))); // idle

        Sequence homeSeq = new("Home Sequence", 0);
        homeSeq.AddChild(new Leaf("Has Home", new Condition(HasHome)));
        homeSeq.AddChild(new Leaf("Go Home", new GoHomeStrategy(this, agent))); // add walk animation
        homeSeq.AddChild(new Leaf("Hang At Home", new HangAtHomeStrategy(this, agent))); // have idle animation play here

        wanderSelector.AddChild(greetSeq);
        wanderSelector.AddChild(loiterSeq);
        wanderSelector.AddChild(homeSeq);
        wanderSelector.AddChild(new Leaf("Idle", new IdleStrategyCivilian(this, IdleSpot, agent)));

        actions.AddChild(wanderSelector);

        Sequence shopSequence = new Sequence("Shopping Sequence", 50);
        shopSequence.AddChild(new Leaf("IsInShopMode", new Condition(IsInShopMode)));
        //shopSequence.AddChild(new Leaf("Has Area?", new Condition(HasVendingArea)));

        Selector commercySelector = new Selector("Commercy Selector", 50);

        Sequence customerSeq = new("Customer Sequence", 0);
        customerSeq.AddChild(new Leaf("IsCustomer", new Condition(IsCustomer)));
        customerSeq.AddChild(new Leaf("IsNotInCooldown", new Condition(IsNotInCooldown)));
        customerSeq.AddChild(new Leaf("Find Vending Spot", new FindVendorArea(this)));
        customerSeq.AddChild(new Leaf("Go To Vending Spot", new MoveToArea(this, agent))); // add walk animation
        customerSeq.AddChild(new Leaf("Interact With Vendor", new CustomerStrategy(this)));
        commercySelector.AddChild(customerSeq);

        Sequence vendorSeq = new("Vendor Sequence", 0);
        vendorSeq.AddChild(new Leaf("IsVendor", new Condition(IsVendor)));
        vendorSeq.AddChild(new Leaf("Go To Vending Spot", new MoveToArea(this, agent))); // add walk animation
        vendorSeq.AddChild(new Leaf("Wait For Customers", new WaitStrategy(this, CurrentVendingSpot)));
        vendorSeq.AddChild(new Leaf("Interact With Customer", new VendorStrategy(this)));
        commercySelector.AddChild(vendorSeq);

        shopSequence.AddChild(commercySelector);

        actions.AddChild(shopSequence);

        Sequence alertSequence = new Sequence("Alert Sequence", 100);
        alertSequence.AddChild(new Leaf("IsAlert", new Condition(IsAlert)));

        RandomSelector randomResponseSelector = new RandomSelector("Select Random Response");
        randomResponseSelector.AddChild(new Leaf("Cower", new CowerStrategy(this, agent)));
        randomResponseSelector.AddChild(new Leaf("Flee", new FleeStrategy(this, agent)));

        alertSequence.AddChild(randomResponseSelector);

        actions.AddChild(alertSequence);

        tree.AddChild(actions);

        //animator.SetFloat("Speed", 0.5F);
    }
    private void Update()
    {
        tree.Process();

        if(reset)
        {
            ResetAll();
            reset = !reset;
        }



        // ?? LOITER HANDLES THIS??
        //if (IsInMeetCoolDown && meetTimer < MeetCoolDownAmount)
        //{
        //    meetTimer += Time.deltaTime;
        //    if (meetTimer >= MeetCoolDownAmount)
        //    {
        //        meetTimer = MeetCoolDownAmount;
        //        IsInMeetCoolDown = false;
        //        IsLookingForFriends = true;
        //        ResetFriend();
        //        ResetReadyToGreet();
        //    }
        //}

        if (IsInVendingCoolDown && vendingTimer < VendingCoolDownAmount)
        {
            vendingTimer += Time.deltaTime;
            if(vendingTimer >= VendingCoolDownAmount)
            {
                vendingTimer = VendingCoolDownAmount;
                IsInVendingCoolDown = false;
                ResetFriend();
                ResetReadyToGreet();
            }
        }

        if(randomReactionTime != 0)
        {
            alarmTimer += Time.deltaTime;
            if (alarmTimer >= randomReactionTime)
            {
                SetAlarmState(NPC_State.Alert);
                alarmTimer = 0;
                randomReactionTime = 0;
            }
        }
        else if (hearing.CanHearPlayer && state != NPC_State.Alert)
        {
            if(NPCManager.Instance.globalAlarmState == NPC_State.Alert)
            {
                SetRandomReactionTime();
                SetAlarmState(NPC_State.Alert);
            }
        }
        else if(!hearing.CanHearPlayer && state == NPC_State.Alert)
        {
            calmdownTimer += Time.deltaTime;
            if(calmdownTimer >= CalmdownTime)
            {
                SetAlarmState(NPC_State.Calm);
                calmdownTimer = 0;
            }
        }
    }

    public void ResetAll()
    {
        tree.Reset();
        IsInMeetCoolDown = false;
        IsInVendingCoolDown = false;
        IsLookingForFriends = true;
        ResetFriend();
        ResetReadyToGreet();

        transform.position = startPosition;
    }
    public void SetIsLookingForFriends()
    {
        IsLookingForFriends = true;
    }


    public void SetAlarmState(NPC_State state)
    {
        this.state = state;
        if (state == NPC_State.Alert)
        {
            animator.ResetControllerState(true);
        }
    }

    public void SetCurrentArea(Transform area)
    {
        if(area.TryGetComponent<LoiterArea>(out LoiterArea loiter))
        {
            CurrentLoiterArea = loiter;
            AvailableVendorAreas = CurrentLoiterArea.AvailableVendorAreas;
            if(AvailableVendorAreas.Count == 0)
            {
                SetShoppingMode(false);
            }
        }
        else if (area.TryGetComponent<VendingSpot>(out VendingSpot vending))
        {
            CurrentVendingSpot = vending;
        }
    }
    public void SetVendingCooldown()
    {
        vendingTimer = 0;
        CurrentVendingSpot = null;
        IsInVendingCoolDown = true;
    }
    public void ResetVendingSpot()
    {
        CurrentVendingSpot = null;
    }
    public void SetMeetCooldown()
    {
        meetTimer = 0;
        IsInMeetCoolDown = true;
        IsLookingForFriends = false;
        ResetFriend();
        ResetReadyToGreet();
    }
    public void SetFriend(Transform transform)
    {
        GreetTarget = transform;
        HasGreetTarget = true;
    }
    public void SetReadyToGreet()
    {
        ReadyToGreet = true;
    }
    public void ResetReadyToGreet()
    {
        ReadyToGreet = false;
    }
    public void ResetFriend()
    {
        GreetTarget = null;
        HasGreetTarget = false;
        ReadyToGreet = false;
    }
    private bool IsAlert()
    {
        if (state == NPC_State.Alert)
            return true; 
        return false;
    }
    private bool IsInShopMode()
    {
        return IsInShoppingMode;
    }
    private bool IsCustomer()
    {
        if(CivilianType == ECivilianType.Civilian)
            return true;
        return false;
    }
    private bool IsNotInCooldown()
    {
        return !IsInVendingCoolDown;
    }
    private bool IsVendor()
    {
        if (CivilianType == ECivilianType.Vendor)
            return true;
        return false;
    }
    private bool HasHome()
    {
        if (Home == null)
            return false;
        return true;
    }
    private bool CanGreet()
    {
        return !HasGreetTarget;
    }
    private bool LookingForFriends()
    {
        return IsLookingForFriends;
    }
    private bool HasLoiterAreas()
    {
        for (int i = 0; i < AvailableLoiterAreas.Count; i++)
        {
            if (AvailableLoiterAreas[i] == null)
                return false;
        }
        return true;
    }
    private bool HasVendingArea()
    {
        if (CurrentVendingSpot == null)
            return false;
        return true;
    }
    public NPC_State GetState()
    {
        return state;
    }
    public void SetRandomReactionTime()
    {
        randomReactionTime = Random.Range(RandomReactionTimeMin, RandomReactionTimeMax);
    }

    public void SetShoppingMode(bool state)
    {
        IsInShoppingMode = state;
    }
  
    public string GetNameString()
    {
        return gameObject.name;
    }
    public string GetStateString()
    {
        return Enum.GetName(typeof(NPC_State), state);
    }

    public void RandomizeSocialInteraction()
    {
        int rnd = Random.Range(0, 2);
        if (rnd == 0)
        {
            animator.SetBool("isChatting", true);
            animator.SetBool("isPointing", false);
            animator.Play("Civilian_Chat");
        }
        if (rnd == 1)
        {
            animator.SetBool("isChatting", false);
            animator.SetBool("isPointing", true);
            animator.Play("Civilian_Point");
        }
    }
}
