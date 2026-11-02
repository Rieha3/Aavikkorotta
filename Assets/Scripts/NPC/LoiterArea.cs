using Unity.VisualScripting;
using UnityEngine;

public class LoiterArea : MonoBehaviour
{


    [SerializeField] private float radius;



    private void OnDrawGizmos()
    {
        Gizmos.color = Color.white;
    }


}
