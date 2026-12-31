using UnityEngine;

public class Biteablerope : MonoBehaviour
{
    [SerializeField] private int bitesRequired = 5;
    [SerializeField] private Rigidbody2D objectToDrop;

    [Header("Rope")]
    [SerializeField] private LineRenderer lineRenderer;
    [SerializeField] private Transform ropeTop;
    [SerializeField] private Transform ropeBottom;

    private int currentBites = 0;
    private bool broken = false;

    private void Update()
    {
        if (ropeTop == null || ropeBottom == null || lineRenderer == null)
            return;

        lineRenderer.SetPosition(0, ropeTop.position);
        lineRenderer.SetPosition(1, ropeBottom.position);
    }

    public virtual bool CanBite()
    {
        return !broken;
    }

    public virtual void Bite()
    {
        if (broken)
            return;

        currentBites++;

        Debug.Log("Bite: " + currentBites + "/" + bitesRequired);

        if (currentBites >= bitesRequired)
        {
            BreakRope();
        }
    }

    private void BreakRope()
{
    broken = true;

    if (lineRenderer != null)
        lineRenderer.enabled = false;

    if (objectToDrop != null)
    {
        objectToDrop.simulated = true;
        objectToDrop.WakeUp();
    }

    Debug.Log("ROPE BROKEN!");
}
}