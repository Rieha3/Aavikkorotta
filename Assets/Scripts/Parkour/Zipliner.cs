using UnityEngine;

public class Zipliner : MonoBehaviour
{
    private Zipline currentZipline;
    private PlayerState playerState;
    private CharacterController characterController;


    [SerializeField] private float ziplineSpeed;
    [SerializeField] private float ziplineHangOffset;

    [SerializeField] private Vector3 ziplineStartPosition;
    [SerializeField] private Vector3 ziplineDirection;


    [Header("Broadcasting Events")]
    [SerializeField] private PlayerStateEventChannelSO ChangePlayerState;

    private void Start()
    {
        playerState = GetComponent<PlayerState>();
        characterController = GetComponent<CharacterController>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("ZiplineStart") && playerState.CurrentPlayerState == EPlayerState.Jumping || other.CompareTag("ZiplineStart") && playerState.CurrentPlayerState == EPlayerState.Falling)
        {
            currentZipline = other.GetComponentInParent<Zipline>();

            ziplineDirection = currentZipline.GetDirection();
            ziplineStartPosition = currentZipline.GetStartPosition();

            float heightDifference = ziplineStartPosition.y - transform.position.y + ziplineHangOffset;
            float xDifference = ziplineStartPosition.x - transform.position.x;
            float zDifference = ziplineStartPosition.z - transform.position.z;

            ChangePlayerState.RaiseEvent(EPlayerState.Ziplining);

            characterController.Move(new Vector3(xDifference, heightDifference, zDifference));

        }
        if (other.CompareTag("ZiplineEnd") && playerState.CurrentPlayerState == EPlayerState.Ziplining)
        {
            ziplineDirection = Vector3.zero;
            ziplineStartPosition = Vector3.zero;
            currentZipline = null;
            ChangePlayerState.RaiseEvent(EPlayerState.Falling);
        }
    }

    private void FixedUpdate()
    {
        if (currentZipline == null)
            return;

        if(playerState.CurrentPlayerState == EPlayerState.Ziplining)
        {
            Vector3 finalMove = ziplineDirection * ziplineSpeed;
            characterController.Move(finalMove * Time.deltaTime);
        }
    }
}
