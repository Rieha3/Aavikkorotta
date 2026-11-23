using UnityEngine;

[ExecuteInEditMode]
[RequireComponent (typeof(LineRenderer))]
public class ZiplineRenderer : MonoBehaviour
{
    [SerializeField] private LineRenderer lineRenderer;
    [SerializeField] private Transform startTransform;
    [SerializeField] private Transform endTransform;

    void Start()
    {
        lineRenderer = GetComponent<LineRenderer>();
    }

    public void LateUpdate()
    {
        if (lineRenderer == null)
            return;
        if (startTransform == null)
            return;
        if (endTransform == null)
            return;

        if(lineRenderer.GetPosition(0) != startTransform.position)
            lineRenderer.SetPosition(0, startTransform.position);

        if (lineRenderer.GetPosition(1) != endTransform.position)
            lineRenderer.SetPosition(1, endTransform.position);
    }
}
