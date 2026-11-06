using UnityEngine;

public class VendingSpot : MonoBehaviour
{
    [field: SerializeField] public Transform CustomerSpot {  get; private set; }

    [Header("Variables")]
    [SerializeField] public float vendingTime = 1.5f;

    [Header("Status")]
    [SerializeField] public bool hasVendor = false;
    [SerializeField] public bool hasCustomer = false;
    [SerializeField] public bool hasReservation = false;
    [SerializeField] public bool vendingInProcess = false;


    [Header("DEBUG")]
    [SerializeField] private bool hideGizmos = false;


    private float resetTime = 25f;
    private float resetTimer = 0;

    private float timer = 0;


    private void Update()
    {
        if(ReadyForTransaction() && !vendingInProcess)
        {
            StartTransaction();
        }

        if(vendingInProcess && timer < vendingTime)
        {
            timer += Time.deltaTime;
            if(timer >= vendingTime)
            {
                timer = vendingTime;
                vendingInProcess = false;
                hasReservation = false;
            }
        }

        if(hasReservation)
        {
            resetTimer += Time.deltaTime;
            if(resetTimer > resetTime)
            {
                hasReservation = false;
                resetTimer = 0;
            }
        }
        else if(hasCustomer && hasReservation)
        {
            resetTimer += Time.deltaTime;
            if (resetTimer > resetTime)
            {
                hasReservation = false;
                hasCustomer = false;
                hasVendor = false;
                resetTimer = 0;
            }
        }
        else
        {
            resetTimer = 0;
        }
    }

    private void OnDrawGizmos()
    {
        if(!hideGizmos)
        {
            if(vendingInProcess)
            {

                Gizmos.color = Color.gold;
                Gizmos.DrawSphere(transform.position, 0.3f);
                Gizmos.DrawSphere(CustomerSpot.transform.position, 0.3f);
            }
            else
            {
                if (!hasVendor)
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawSphere(transform.position, 0.3f);
                }
                else
                {
                    Gizmos.color = Color.green;
                    Gizmos.DrawSphere(transform.position, 0.3f);

                }
                if(!hasCustomer)
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawSphere(CustomerSpot.transform.position, 0.3f);
                }
                else
                {
                    Gizmos.color = Color.green;
                    Gizmos.DrawSphere(CustomerSpot.transform.position, 0.3f);
                }
            }
        }
    }

    public bool ReadyForTransaction()
    {
        if (hasVendor && hasCustomer)
            return true;
        return false;
    }
    public bool TransactionInProgress()
    {
        return vendingInProcess;
    }
    public void StartTransaction()
    {
        timer = 0f;
        vendingInProcess = true;
    }
}
