using UnityEngine;

public class LineRenderer : MonoBehaviour
{
    private LineRenderer lineRenderer;
    private int positionCount;
    private int SetPosition;

    [SerializeField] private Transform[] zipTransforms;

    void Start()
    {
        lineRenderer = GetComponent<LineRenderer>();
    }

    public void Update()
    {
        lineRenderer.positionCount = zipTransforms.Length;
        for (int i = 0; i < zipTransforms.Length; i++)
        {
            //lineRenderer.SetPosition(i, zipTransforms[i].position);
        }
    }
}
