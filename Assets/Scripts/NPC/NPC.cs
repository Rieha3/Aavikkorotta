using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

public class NPC : MonoBehaviour
{
    protected NavMeshAgent agent;
    [SerializeField] protected Animator animator;


    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }
}
