using UnityEngine;

public class DoorInteractionTrigger : MonoBehaviour
{
    [SerializeField]
    private DoorBuildPiece door;

    private void Awake()
    {
        if (door == null)
        {
            door = GetComponentInParent<DoorBuildPiece>();
        }
    }

    public void Interact()
    {
        if (door == null)
        {
            Debug.LogWarning(
                "DoorInteractionTrigger could not find its door.");

            return;
        }

        door.ToggleDoor();
    }
}