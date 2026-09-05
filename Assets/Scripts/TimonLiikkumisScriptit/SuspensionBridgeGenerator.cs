using UnityEngine;

public class SuspensionBridgeGenerator : MonoBehaviour
{
    [Header("Plank")]
    [SerializeField] GameObject plankPrefab;

    [Header("Bridge")]
    [SerializeField] int plankCount = 25;
    [SerializeField] float bridgeLength = 15f;
    [SerializeField] float sagAmount = 2f;

    [Header("Plank spacing")]
    [SerializeField] float gap = 0.15f;

    [SerializeField] float plankSpacing = 0.8f;

    void Start()
    {
        GenerateBridge();
    }

    void GenerateBridge()
    {
        float totalLength = plankSpacing * (plankCount - 1);

        for (int i = 0; i < plankCount; i++)
        {
            float t = i / (float)(plankCount - 1);

            float z =
                -totalLength / 2f +
                i * plankSpacing;

            float y =
                -4f * sagAmount * t * (1f - t);

            Vector3 position =
                transform.position +
                new Vector3(0f, y, z);


            // Kaaren tangentti
            float dyDt =
                -4f * sagAmount * (1f - 2f * t);

            float dyDz =
                dyDt / totalLength;

            Vector3 tangent =
                new Vector3(0f, dyDz, 1f).normalized;

            Quaternion rotation =
                Quaternion.LookRotation(
                    tangent,
                    Vector3.up
                );

            Instantiate(
                plankPrefab,
                position,
                rotation,
                transform
            );
        }
    }
}
