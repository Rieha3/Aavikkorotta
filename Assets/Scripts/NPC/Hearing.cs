using UnityEngine;

public class Hearing : MonoBehaviour
{

    [SerializeField] private bool disabled = false;

    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform hearPointTransform;
    [SerializeField] private float hearingRadius;
    [SerializeField] private LayerMask playerMask;
    public Vector3 lastNoiseLocation = Vector3.zero;
    [SerializeField] private float cooldownTime = 10f;
    private float timer = 0;

    [field: SerializeField] public bool CanHearPlayer { get; private set; } = false;


    void Start()
    {
        playerTransform = GameObject.FindAnyObjectByType<PlayerController>().transform;
    }

    private void Update()
    {
        if (disabled)
            return;

        if (timer >= cooldownTime)
        {
            CanHearPlayer = false;
            return;
        }
        timer += Time.deltaTime;
    }

    public void PlayerHeard(AudioSource src)
    {

        if (disabled)
            return;

        float distance = Vector3.Distance(src.transform.position, transform.position);
        Vector3 direction = (src.transform.position - transform.position).normalized;

        lastNoiseLocation = new Vector3(playerTransform.position.x, playerTransform.position.y, playerTransform.position.z);

        HearPlayer();
    }

    private void HearPlayer()
    {
        CanHearPlayer = true;
        timer = 0;
    }

    public void ResetHearing()
    {
        CanHearPlayer = false;
        timer = 0;
    }
}
