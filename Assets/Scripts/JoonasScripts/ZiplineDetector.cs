using Unity.Cinemachine;
using UnityEngine;

public class ZiplineDetector : MonoBehaviour
{
    [SerializeField] GameObject Zipline;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Zipline"))
        {
            Zipline.GetComponent<Zipline>().StartZipline(gameObject);
        }
    }
}
