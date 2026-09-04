using UnityEngine;

public class LedgeGrab : MonoBehaviour
{
    [SerializeField] private CapsuleCollider capsuleCollider;
    [SerializeField] private PlayerState playerState;

    private void OnTriggerEnter(Collider other)
    {
        if (playerState != null && playerState.playerState == EPlayerState.OnLedge)
        {
            Debug.Log("Player Already OnLedge");
            return;
        }

        if (capsuleCollider != null && other.gameObject.TryGetComponent<Ledge>(out Ledge ledge))
        {
            if(playerState != null)
                playerState.playerState = EPlayerState.OnLedge;
            Debug.Log("Ledge Grabbed");
        }
    }
}
