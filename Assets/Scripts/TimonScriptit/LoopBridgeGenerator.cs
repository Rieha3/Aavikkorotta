using UnityEngine;

public class LoopBridgeGenerator : MonoBehaviour
{
    public GameObject bridgePiece;

    public int pieceCount = 60;

    public float radiusX = 8f;
    public float radiusY = 5f;

    public float startAngle = 0f;
    public float endAngle = 300f;

    public float lengthZ = 20f;

    void Start()
    {
        GenerateBridge();
    }

    void GenerateBridge()
    {
        for (int i = 0; i < pieceCount; i++)
        {
            float t = i / (float)(pieceCount - 1);

            float angle = Mathf.Lerp(startAngle, endAngle, t);
            float rad = angle * Mathf.Deg2Rad;

            Vector3 position = new Vector3(
                Mathf.Cos(rad) * radiusX,
                Mathf.Sin(rad) * radiusY,
                Mathf.Lerp(0f, lengthZ, t)
            );

            float nextT = Mathf.Min(
                (i + 1) / (float)(pieceCount - 1),
                1f
            );

            float nextAngle = Mathf.Lerp(startAngle, endAngle, nextT);
            float nextRad = nextAngle * Mathf.Deg2Rad;

            Vector3 nextPosition = new Vector3(
                Mathf.Cos(nextRad) * radiusX,
                Mathf.Sin(nextRad) * radiusY,
                Mathf.Lerp(0f, lengthZ, nextT)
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