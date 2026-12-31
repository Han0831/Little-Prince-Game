using UnityEngine;

public class WeighTileMap : MonoBehaviour
{
    [SerializeField] private float requiredWeight = 2f;
    [SerializeField] private GameObject objectToDestroy;

    private bool activated = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (activated)
            return;

        PlayerController player =
            other.GetComponent<PlayerController>();

        if (player == null)
            return;

        Debug.Log(
            other.gameObject.name +
            " entered trigger. Weight = " +
            player.GetWeight() +
            " / Required = " +
            requiredWeight
        );

        if (player.GetWeight() >= requiredWeight)
        {
            activated = true;

            Debug.Log("DESTROYING OBJECT!");

            if (objectToDestroy != null)
            {
                Destroy(objectToDestroy);
            }
        }
    }
}