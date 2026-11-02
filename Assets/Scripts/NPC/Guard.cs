using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;

public class Guard : NPC
{
    private BehaviourTree tree;
    private FieldOfView fov;
    private Hearing hearing;


    [SerializeField] private GameObject player;
    [SerializeField] private PatrolPath patrolPath;

    [SerializeField] private float calmDownRadius = 5f;
    [SerializeField] private float suspicionDistance = 9f;
    [SerializeField] private float patrolSpeed;
    [SerializeField] private float chaseSpeed;
    [SerializeField] private float calmDownTime = 2f;
    [SerializeField] private bool isActive = false;

    [Header("Combat")]
    [SerializeField] private float attackRange = 1.5f;

    [Header("DEBUG")]
    [SerializeField] private float timer = 0;
    [SerializeField] private bool playerDetected = false;
    [SerializeField] private bool isChasingPlayer = false;
    [SerializeField] private List<Transform> patrolWaypoints = new();
    [SerializeField] private bool hideGizmos = false;

    bool CanSeePlayer()
    {
        return fov.CanSeePlayer;
    }
    bool CanHearPlayer()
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
    private void Awake()
    {
        fov = GetComponent<FieldOfView>();
        hearing = GetComponent<Hearing>();
        agent = GetComponent<NavMeshAgent>();
        patrolWaypoints = patrolPath.GetComponentsInChildren<Transform>().ToList();
        patrolWaypoints.RemoveAt(0);
    }
    private void Start()
    {
       
        tree = new BehaviourTree("Guard");

        PrioritySelector actions = new PrioritySelector("Guard Logic");

        Selector calmSelector = new Selector("Calm Selector", 0);
        calmSelector.AddChild(new Leaf("Patrol", new PatrolStrategy(transform, agent, patrolWaypoints, patrolSpeed)));
        calmSelector.AddChild(new Leaf("Idle", new IdleStrategy(transform, agent)));

        actions.AddChild(calmSelector);

        Selector cautiousSelector = new Selector("Cautious Selector");

        Sequence sawPlayerSeq = new("Saw Player Sequence", 0);
        sawPlayerSeq.AddChild(new Leaf("Saw Player", new Condition(CanSeePlayer)));
        sawPlayerSeq.AddChild(new Leaf("Confirm Sight", new ConfirmSightStrategy(this)));

        cautiousSelector.AddChild(sawPlayerSeq);

        Sequence heardPlayerSeq = new("Heard Player Sequence", 0);
        heardPlayerSeq.AddChild(new Leaf("Heard Player", new Condition(CanHearPlayer)));
        heardPlayerSeq.AddChild(new Leaf("Huh?", new HuhStrategy()));
        heardPlayerSeq.AddChild(new Leaf("Move To Sound", new MoveToLocation(transform, agent, hearing.lastNoiseLocation, patrolSpeed)));
        heardPlayerSeq.AddChild(new Leaf("Investigate", new InvestgateStrategy()));

        cautiousSelector.AddChild(heardPlayerSeq);

        actions.AddChild(cautiousSelector);

        // ChaseSequence: Try detect player -> chase player -> SUCCESS;

        Selector alertSelector = new Selector("Alert Selector", 0);

        Sequence attackSequence = new Sequence("Attack Player Sequence", 100);
        attackSequence.AddChild(new Leaf("Check Range", new Condition(InAttackRange)));
        attackSequence.AddChild(new Leaf("Attack Player", new AttackStrategy()));

        alertSelector.AddChild(attackSequence);

        Sequence chasePlayerSeq = new Sequence("Chase Player", 100);
        chasePlayerSeq.AddChild(new Leaf("IsAggroed", new Condition(IsAggroed)));
        chasePlayerSeq.AddChild(new Leaf("Go To Player", new ChaseStrategy(transform, agent, player.transform, chaseSpeed, IsAggroed)));

        alertSelector.AddChild(chasePlayerSeq);

        actions.AddChild(alertSelector);



        //Sequence chasePlayerSeq = new Sequence("Chase Player", 100);
        //chasePlayerSeq.AddChild(new Leaf("IsPlayerDetected", new Condition(PlayerNotNearby)));
        //chasePlayerSeq.AddChild(new Leaf("IsAggroed", new Condition(IsAggroed)));
        //chasePlayerSeq.AddChild(new Leaf("Go To Player", new ChaseStrategy(transform, agent, player.transform, chaseSpeed, IsAggroed)));

        //actions.AddChild(chasePlayerSeq);

        // if nothing above is running -> Patrol with priority 0


        tree.AddChild(actions);
        //Leaf chasePlayer = new Leaf("ChasePlayer", new ActionStrategy(() => agent.SetDestination(player.transform.position)));


        //tree.AddChild(new Leaf("Patrol", new PatrolStrategy(transform, agent, patrolWaypoints, patrolSpeed)));

        //Leaf isPlayerNearby = new Leaf("IsPlayerNearby", new Condition(() => InAttackRange()));

        //Sequence goToPlayer = new Sequence("GoToPlayer");
        //goToPlayer.AddChild(isPlayerNearby);
        //goToPlayer.AddChild(chasePlayer);

        //tree.AddChild(goToPlayer);



        animator.SetFloat("Speed", 0.5F);


        //if (!isActive)
        //    gameObject.SetActive(false);
    }

    private void Update()
    {
       
        tree.Process();

        if(InAttackRange())
        {
            timer = 0;
            playerDetected = true;
            isChasingPlayer = true;

            // Set test animator to RUN blend
            animator.SetFloat("Speed", 1);
        }
        else
        {
            timer += Time.deltaTime;
            playerDetected = false;

            if(timer >= calmDownTime)
            {
                isChasingPlayer = false;
                state = NPC_State.Calm;
                // Set test animator to Walk blend
                animator.SetFloat("Speed", 0.5F);
            }
        }   
    }

    public void ChangeAlertState(NPC_State state)
    {
        this.state = state;
    }

    private List<Transform> SetPatrolRoute()
    {
        List<Transform> path = patrolPath.GetComponentsInChildren<Transform>().ToList();
        path.RemoveAt(0);
        return path;
    }

    private bool InAttackRange()
    {
        float distanceToPlayer = Vector3.Distance(player.transform.position, transform.position);

        if(distanceToPlayer <= attackRange)
            return true;
        return false;
    }
    public void ActivateGuard(bool status)
    {
        gameObject.SetActive(status);
    }
    private void OnDrawGizmos()
    {
        //if(!hideGizmos)
        //{
        //    Gizmos.color = Color.yellow;
        //    Gizmos.DrawWireSphere(transform.position, suspicionDistance);
        //}
    }

}
