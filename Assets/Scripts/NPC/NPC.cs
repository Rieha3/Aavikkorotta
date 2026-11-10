using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;


public enum NPC_State
{
    // Can use these to make ProritySelector node choose an appropiate path in the behaviour tree
    Calm = 0,
    Cautious = 50,
    Alert = 100,
    Dead = 150,
}


public class NPC : MonoBehaviour
{
    protected NavMeshAgent agent;
    [SerializeField] protected NPC_State state = NPC_State.Calm;
    [SerializeField] protected Animator animator;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        Debug.Log("NAVMESHAGENT: " + agent);
    }

    public void EnableAnimator(bool state)
    {
        animator.enabled = state;
    }

    public string GetNameString()
    {
        return gameObject.name;
    }
    public string GetStateString()
    {
        return Enum.GetName(typeof(NPC_State), state);
    }
}
