using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField]
    private Camera playerCamera;

    [SerializeField]
    private float interactionRange = 3f;

    private void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (!Keyboard.current.eKey.wasPressedThisFrame)
        {
            return;
        }

        Ray interactionRay = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward);

        bool hitSomething = Physics.Raycast(
            interactionRay,
            out RaycastHit hit,
            interactionRange,
            Physics.AllLayers,
            QueryTriggerInteraction.Collide);

        if (!hitSomething)
        {
            return;
        }

        DoorInteractionTrigger doorTrigger =
            hit.collider.GetComponentInParent<
                DoorInteractionTrigger>();

        if (doorTrigger != null)
        {
            doorTrigger.Interact();
        }
    }
}