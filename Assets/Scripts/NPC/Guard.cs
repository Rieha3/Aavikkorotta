using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

public class Guard : NPC, IDamageable
{
    private BehaviourTree tree;
    private FieldOfView fov;
    private Hearing hearing;
    private GuardKnockdown knockdown;
    private Ragdoll ragdoll;
    private Rigidbody rb;
    [HideInInspector] public GuardAnimations Animations { get; private set; }

    [SerializeField] private Vector3 spawnPoint = Vector3.zero;

    [SerializeField] private GameObject player;
    [SerializeField] private PatrolPath patrolPath;
    [SerializeField] private Transform idleSpot;

    [field: Header("General")]
    [SerializeField] private bool isActive = true;
    [SerializeField] public bool playerDead = false;

    [field: Header("Combat")]
    [field: SerializeField] public bool IsDead { get; private set; } = false;

    [field: SerializeField] public float MaxHealth { get; private set; } = 3f;
    [field: SerializeField] public float Health { get; private set; } = 3f;
    [field: SerializeField] public float AttackDamage { get; private set; } = 33f;
    [field: SerializeField] public float AttackRange { get; private set; } = 1.5f;
    [field: SerializeField] public float AttackCooldown { get; private set; } = 0.5f;


    [SerializeField] private float chaseSpeed;
    [SerializeField] private float alertRadius = 15f;
    [SerializeField] private float calmDownRadius = 5f;
    [SerializeField] private float calmDownTime = 5f;

    [field: Header("Suscpicion")]
    [field: SerializeField] public float InvestigateTime { get; private set; } = 7f;
    [field: SerializeField] public float SwitchInvestigateSpotTime { get; private set; } = 1.3f;
    [field: SerializeField] public float SuspicionDistance { get; private set; } = 4f;
    [field: SerializeField] public float SuspicionSpeed { get; private set; } = 4f;

    [field: Header("Calm")]
    [field: SerializeField] public float PatrolSpeed { get; private set; } = 4f;
    [field: SerializeField] public float PatrolWaypointLoiterTime { get; private set; } = 1.5f;
    [field: SerializeField] public float IdleTime { get; private set; } = 7f;
    [field: SerializeField] public bool IsSleeping { get; private set; } = false;

    [Header("Broadcasting Events")]
    [SerializeField] private GuardEventChannelSO registerGuardEvent;
    [SerializeField] private GuardEventChannelSO unregisterGuardEvent;

    [field: Header("DEBUG")]
    [SerializeField] private float timer = 0;
    [SerializeField] private bool playerDetected = false;
    [SerializeField] private bool isChasingPlayer = false;
    [field: SerializeField] public List<Transform> PatrolWaypoints { get; private set; } = new();
    [SerializeField] private bool hideGizmos = false;

    public Vector3 LastNoiseLocation()
    {
        return hearing.lastNoiseLocation;
    }
    public bool CanSeePlayer()
    {
        return fov.CanSeePlayer;
    }
    public bool CanHearPlayer()
    {
        return hearing.CanHearPlayer;
    }
    bool PlayerNotNearby()
    {
        if (!fov.CanSeePlayer && !hearing.CanHearPlayer)
        {
            //chasePlayerSeq.Reset();
            return false;
        }
        return true;
    }
    bool IsAggroed()
    {
        if (!isChasingPlayer)
        {
            //chasePlayerSeq.Reset();
            return false;
        }
        return true;
    }
    public bool PlayerDetected()
    {
        return playerDetected;
    }
    public NPC_State GetState()
    {
        return state;
    }
    private void OnEnable()
    {
        registerGuardEvent.RaiseEvent(this);
    }
    private void OnDisable()
    {
        unregisterGuardEvent.RaiseEvent(this);
        ResetGuard();
    }
    private void Awake()
    {
        fov = GetComponent<FieldOfView>();
        hearing = GetComponent<Hearing>();
        agent = GetComponent<NavMeshAgent>();
        knockdown = GetComponent<GuardKnockdown>();
        Animations = GetComponent<GuardAnimations>();
        rb = GetComponent<Rigidbody>();
        ragdoll = GetComponentInChildren<Ragdoll>();

        if (patrolPath != null)
        {
            PatrolWaypoints = patrolPath.GetComponentsInChildren<Transform>().ToList();
            PatrolWaypoints.RemoveAt(0);
        }
        spawnPoint = transform.position;
        //spawnPoint = new Vector3(transform.position.x, transform.position.y, transform.position.z);
    }
    private void Start()
    {
        MaxHealth = Health;

        player = FindAnyObjectByType<PlayerController>().gameObject;

        tree = new BehaviourTree("Guard");
        
        PrioritySelector actions = new PrioritySelector("Guard Logic");

        Selector calmSelector = new Selector("Calm Selector", 0);
        calmSelector.AddChild(new Leaf("Patrol", new PatrolStrategy(this, agent)));
        calmSelector.AddChild(new Leaf("Idle", new IdleStrategyGuard(this, idleSpot, agent)));

        actions.AddChild(calmSelector);

        Sequence playerAliveSeq = new Sequence("Player Alive Sequence", 50);
        playerAliveSeq.AddChild(new Leaf("IsAlive", new Condition(IsPlayerAlive)));

        Selector cautiousSelector = new Selector("Cautious Selector", 0);

        Sequence sawPlayerSeq = new("Saw Player Sequence", 0);
        sawPlayerSeq.AddChild(new Leaf("Saw Player", new Condition(CanSeePlayer)));
        sawPlayerSeq.AddChild(new Leaf("Confirm Sight", new ConfirmSightStrategy(this, player.transform, agent)));

        cautiousSelector.AddChild(sawPlayerSeq);

        Sequence heardPlayerSeq = new("Heard Player Sequence", 0);
        heardPlayerSeq.AddChild(new Leaf("Heard Player", new Condition(CanHearPlayer)));
        heardPlayerSeq.AddChild(new Leaf("Huh?", new HuhStrategy(agent, this)));
        //heardPlayerSeq.AddChild(new Leaf("Move To Sound", new MoveToLocation(transform, agent, LastNoiseLocation, patrolSpeed, this)));
        heardPlayerSeq.AddChild(new Leaf("Investigate", new InvestgateStrategy(this, agent)));

        cautiousSelector.AddChild(heardPlayerSeq);

        playerAliveSeq.AddChild(cautiousSelector);

        actions.AddChild(playerAliveSeq);

        Selector alertSelector = new Selector("Alert Selector", 100);

        Sequence attackSequence = new Sequence("Attack Player Sequence", 100);
        attackSequence.AddChild(new Leaf("Check Range", new Condition(InAttackRange)));
        attackSequence.AddChild(new Leaf("Attack Player", new AttackStrategy(this, player, agent)));

        alertSelector.AddChild(attackSequence);

        Sequence chasePlayerSeq = new Sequence("Chase Player", 100);
        chasePlayerSeq.AddChild(new Leaf("IsAggroed", new Condition(IsAggroed)));
        chasePlayerSeq.AddChild(new Leaf("Chase Player", new ChaseStrategy(transform, agent, player.transform, chaseSpeed, IsAggroed, AttackRange)));

        alertSelector.AddChild(chasePlayerSeq);
        actions.AddChild(alertSelector);

        Sequence deathSequence = new Sequence("Death Sequence", 150);
        deathSequence.AddChild(new Leaf("IsDead", new Condition(IsDowned)));
        deathSequence.AddChild(new Leaf("Ragdolling", new RagdollStrategy(this, knockdown)));

        actions.AddChild(deathSequence);

        tree.AddChild(actions);
    }

    private void Update()
    {
       
        tree.Process();

        if (IsSleeping)
            return;

        Animations.UpdateSpeed(agent.desiredVelocity.magnitude);

        //if(playerDead)
        //{
        //    playerDetected = false;
        //    isChasingPlayer = false;
        //    return;
        //}

        
        if(fov.CanSeePlayer)
        {
            playerDetected = true;
        }

        if(state == NPC_State.Alert)
        {
            if(!fov.CanSeePlayer && timer < calmDownTime)
            {
                timer += Time.deltaTime;
                if(timer >= calmDownTime)
                {
                    playerDetected = false;
                    isChasingPlayer = false;
                    ChangeAlertState(NPC_State.Calm, false);
                    timer = 0;
                }
            }
        }
        else if(state == NPC_State.Cautious)
        {
            if(playerDetected)
            {
                isChasingPlayer = true;
                ChangeAlertState(NPC_State.Alert, false);
            }
        }
        else if (state == NPC_State.Calm)
        {
            if (playerDetected)
            {
                isChasingPlayer = true;
                ChangeAlertState(NPC_State.Alert, false);
            }

            timer = 0;
            isChasingPlayer = false;
        } 
    }
    public void AggroPlayer()
    {
        isChasingPlayer = true;
    }
    public void DetectPlayer()
    {
        playerDetected = true;
    }
    public void ChangeAlertState(NPC_State state, bool resetTree)
    {
        this.state = state;

        if(state == NPC_State.Calm || state == NPC_State.Cautious)
        {
            Animations.EquipSword(false);
        }

        if (state == NPC_State.Alert)
        {
            playerDetected = true;
            isChasingPlayer = true;
            Animations.SetLoiter(false);
            Animations.EquipSword(true);
        }
        else if( state == NPC_State.Dead)
        {
            IsDead = true;
        }

        if(resetTree)
            tree.Reset();
    }
    public void AlertNearbyGuards()
    {
        Collider[] nearbyGuards = Physics.OverlapSphere(transform.position, alertRadius);
        foreach (var item in nearbyGuards)
        {
            if(item.TryGetComponent<Guard>(out Guard guard))
            {
                guard.AlertNearbyGuards();
            }
        }
    }
    private List<Transform> SetPatrolRoute()
    {
        List<Transform> path = patrolPath.GetComponentsInChildren<Transform>().ToList();
        path.RemoveAt(0);
        return path;
    }

    public bool InAttackRange()
    {
        float distanceToPlayer = Vector3.Distance(player.transform.position, transform.position);

        if(distanceToPlayer <= AttackRange && IsAggroed())
            return true;
        return false;
    }
    public void ActivateGuard(bool status)
    {
        gameObject.SetActive(status);
    }
    public bool IsPlayerAlive()
    {
        return !playerDead;
    }
    private void OnDrawGizmos()
    {
        if (!hideGizmos)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, alertRadius);
        }

    }

    public void TakeDamage(float damage)
    {
        Health--;
        if(state != NPC_State.Dead)
            Animations.DamageAnimation();

        if(state != NPC_State.Alert)
            ChangeAlertState(NPC_State.Alert, true);

        if (Health <= 0)
        {
            ChangeAlertState(NPC_State.Dead, true);
            //agent.enabled = false;
            knockdown.DebugKnockdown(); 
            IsDead = true;
        }
    }

    bool IsDowned()
    {
        return IsDead;
    }

    bool IDamageable.IsDead()
    {
        return IsDead;
    }

    public void ResetGuard()
    {

        if (!isActive)
            return;

        if(!IsSleeping)
            Health = MaxHealth;

        if(!agent.enabled)
            agent.enabled = true;

        if (!GetComponent<CapsuleCollider>().enabled)
            GetComponent<CapsuleCollider>().enabled = true;

        //ragdoll.Disable();

        fov.ResetFOV();
        hearing.ResetHearing();

        IsDead = false;
        playerDead = false;
        playerDetected = false;
        isChasingPlayer = false;
        state = NPC_State.Calm;
        isActive = true;
        transform.position = spawnPoint;
        tree.Reset();
    }

    public void BreakSomething(Vector3 playerPos)
    {
       
    }
}
