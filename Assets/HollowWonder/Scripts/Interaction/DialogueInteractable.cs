using UnityEngine;

/// <summary>An object Alice remarks on. Each line is shown in turn; E moves to the next and closes the last.</summary>
public class DialogueInteractable : Interactable
{
    [TextArea(2, 5)] public string[] lines = { "" };

    public override void Interact(PlayerInteractor player) => player.Say(lines);
}
