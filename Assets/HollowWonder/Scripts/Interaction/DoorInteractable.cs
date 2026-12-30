using UnityEngine;

/// <summary>Lets the interaction prompt operate an existing <see cref="InteractiveDoor"/>.</summary>
[RequireComponent(typeof(InteractiveDoor))]
public class DoorInteractable : Interactable
{
    InteractiveDoor door;

    void Awake() => door = GetComponent<InteractiveDoor>();

    public override Vector3 FocusPoint => (door != null ? door : GetComponent<InteractiveDoor>()).FocusPoint;

    public override bool IsAvailable(PlayerInteractor player) =>
        !door.IsMoving && !(door.IsOpen && door.BlocksClosing(player.transform.position));

    public override void Interact(PlayerInteractor player) => door.Toggle();
}
