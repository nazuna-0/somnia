using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// A way out to another scene. Loads <see cref="sceneName"/> once that scene exists and is listed in
/// Build Settings; until then Alice says the placeholder line instead.
/// </summary>
public class SceneExitInteractable : Interactable
{
    public string sceneName = "LondonStreet";
    [TextArea(2, 5)] public string[] notReadyLines = { "Not yet. London will still be there when I am ready for it." };

    public override void Interact(PlayerInteractor player)
    {
        if (Application.CanStreamedLevelBeLoaded(sceneName)) SceneManager.LoadScene(sceneName);
        else player.Say(notReadyLines);
    }
}
