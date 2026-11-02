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

    [Header("DEBUG")]
    [SerializeField] private float timer = 0;
    [SerializeField] private bool playerDetected = false;
    [SerializeField] private bool isChasingPlayer = false;

    [SerializeField] private List<Transform> patrolWaypoints = new();

    [SerializeField] private bool hideGizmos = false;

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


        // ChaseSequence: Try detect player -> chase player -> SUCCESS;


        Sequence chasePlayerSeq = new Sequence("Chase Player", 100);



        bool PlayerNotNearby()
        {
            if(!fov.CanSeePlayer && !hearing.CanHearPlayer)
            {
                chasePlayerSeq.Reset();
                return false;
            }
            return true;
        }
        bool IsAggroed()
        {
            if (!isChasingPlayer)
            {
                chasePlayerSeq.Reset();
                return false;
            }
            return true;
        }
        chasePlayerSeq.AddChild(new Leaf("IsPlayerDetected", new Condition(PlayerNotNearby)));
        chasePlayerSeq.AddChild(new Leaf("IsAggroed", new Condition(IsAggroed)));
        chasePlayerSeq.AddChild(new Leaf("Go To Player", new ChaseStrategy(transform, agent, player.transform, chaseSpeed, IsAggroed)));

        actions.AddChild(chasePlayerSeq);

        // if nothing above is running -> Patrol with priority 0
        Leaf patrol = new Leaf("Patrol", new PatrolStrategy(transform, agent, patrolWaypoints, patrolSpeed));
        actions.AddChild(patrol);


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

    private List<Transform> SetPatrolRoute()
    {
        List<Transform> path = patrolPath.GetComponentsInChildren<Transform>().ToList();
        path.RemoveAt(0);
        return path;
    }

    private bool InAttackRange()
    {
        float distanceToPlayer = Vector3.Distance(player.transform.position, transform.position);

        if(hearing.CanHearPlayer)
        {
            state = NPC_State.Alert;
            return true;
        }

        if (player.GetComponent<PlayerState>().CurrentPlayerState == EPlayerState.Crouching || !fov.CanSeePlayer)
        {
            return false;
        }

        state = NPC_State.Alert;
        return true;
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
