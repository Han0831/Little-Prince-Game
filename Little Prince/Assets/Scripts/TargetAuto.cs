using UnityEngine;

public class TargetAuto : MonoBehaviour
{
    private MultiPlayerGroupManager manager;

    void Start()
    {
        manager = FindFirstObjectByType<MultiPlayerGroupManager>();

        if (manager != null)
        {
            manager.RegisterTarget(transform);
        }
    }

    private void OnDestroy()
    {
        if (manager != null)
        {
            manager.UnRegisterTarget(transform);
        }
    }
}