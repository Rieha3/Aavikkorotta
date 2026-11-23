using Unity.Cinemachine;
using Unity.VisualScripting;
using UnityEngine;

public class ZiplineDetector : MonoBehaviour
{
    [SerializeField] GameObject Zipline;
    [SerializeField] private PlayerStateEventChannelSO ChangePlayerState;

    private void OnEnable()
    {
        
    }
    private void OnDisable()
    {
        
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Zipline"))
        {
            Zipline.GetComponent<Zipline>().StartZipline(gameObject);
            ChangePlayerState.RaiseEvent(EPlayerState.Ziplining);
        }
    }
}
