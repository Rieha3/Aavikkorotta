using UnityEngine;

public class LoopBridgeGenerator : MonoBehaviour
{
    public GameObject bridgePiece;

    public int pieceCount = 60;

    public float radiusX = 8f;
    public float radiusY = 5f;

    void Start()
    {
        GenerateBridge();
    }

    void GenerateBridge()
    {
        for (int i = 0; i < pieceCount; i++)
        {
            float angle = (360f / pieceCount) * i;
            float rad = angle * Mathf.Deg2Rad;

            Vector3 position = new Vector3(
                Mathf.Cos(rad) * radiusX,
                Mathf.Sin(rad) * radiusY,
                0f
            );

            float nextAngle = angle + (360f / pieceCount);
            float nextRad = nextAngle * Mathf.Deg2Rad;

            Vector3 nextPosition = new Vector3(
                Mathf.Cos(nextRad) * radiusX,
                Mathf.Sin(nextRad) * radiusY,
                0f
            );

            Vector3 direction = nextPosition - position;

            GameObject piece = Instantiate(
                bridgePiece,
                transform.position + position,
                Quaternion.identity,
                transform
            );

            piece.transform.right = direction.normalized;
        }
    }
}
