using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The on-screen prompt and dialogue panel. It only draws and fades; it reads no input.
/// Layout, colours and sprites are ordinary UI objects in the scene and can be edited there.
/// </summary>
public class DialogueUI : MonoBehaviour
{
    [Header("Prompt")]
    public CanvasGroup promptGroup;
    public Text promptText;
    [Header("Dialogue")]
    public CanvasGroup panelGroup;
    public CanvasGroup lineGroup;
    public Text lineText;
    public CanvasGroup hintGroup;
    public Text hintText;
    [Header("Timing")]
    public float panelFade = 0.35f;
    public float lineFade = 0.55f;
    [Header("Lettering")]
    [Tooltip("Used if set. Otherwise the first installed font in the list below.")]
    public Font font;
    public string[] systemFonts = { "Garamond", "Georgia", "Baskerville", "Palatino Linotype", "Times New Roman" };

    /// <summary>True while any part of the panel is on screen.</summary>
    public bool IsOpen { get; private set; }
    public bool IsClosing { get; private set; }
    /// <summary>True once the line has faded in and E will be accepted.</summary>
    public bool IsReady => IsOpen && !IsClosing && lineGroup.alpha > 0.95f;
    public string CurrentLine => lineText.text;
    public bool PromptVisible => promptGroup.alpha > 0.5f;

    string[] lines; int index; bool wantPrompt;

    void Awake()
    {
        Font f = font != null ? font : Font.CreateDynamicFontFromOSFont(systemFonts, 40);
        if (f != null) foreach (Text t in GetComponentsInChildren<Text>(true)) t.font = f;
        promptGroup.alpha = panelGroup.alpha = lineGroup.alpha = hintGroup.alpha = 0;
    }

    /// <summary>Shows the prompt, or hides it when text is null.</summary>
    public void ShowPrompt(string text)
    {
        wantPrompt = !string.IsNullOrEmpty(text);
        if (wantPrompt) promptText.text = text;
    }

    public void Open(string[] newLines)
    {
        lines = newLines; index = 0; IsOpen = true; IsClosing = false;
        lineGroup.alpha = hintGroup.alpha = 0;
        SetLine();
    }

    /// <summary>Next line, or close after the last. Ignored until the current line can be read.</summary>
    public void Advance()
    {
        if (!IsReady) return;
        if (index + 1 < lines.Length) { index++; lineGroup.alpha = hintGroup.alpha = 0; SetLine(); }
        else { IsClosing = true; }
    }

    void SetLine()
    {
        lineText.text = lines[index];
        hintText.text = index + 1 < lines.Length ? "Continue" : "Close";
    }

    void Update()
    {
        float dt = Time.deltaTime;
        promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, wantPrompt && !IsOpen ? 1 : 0, dt / 0.15f);
        bool show = IsOpen && !IsClosing;
        panelGroup.alpha = Mathf.MoveTowards(panelGroup.alpha, show ? 1 : 0, dt / panelFade);
        if (show && panelGroup.alpha >= 0.75f)
        {
            lineGroup.alpha = Mathf.MoveTowards(lineGroup.alpha, 1, dt / lineFade);
            if (lineGroup.alpha > 0.95f) hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, 1, dt / 0.3f);
        }
        if (IsClosing && panelGroup.alpha <= 0) IsOpen = IsClosing = false;
    }
}
