using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using System.Threading.Tasks;

public class DialogueController : MonoBehaviour
{
    public static DialogueController Instance { get; private set; }

    [Header("Portrait")]
    public Image portraitImage;

    [Header("UI")]
    public GameObject dialoguePanel;
    public TMP_Text dialogueText;
    public Transform choicesContainer;
    public GameObject choiceButtonPrefab;
    private CanvasGroup canvasGroup;

    [Header("Optional")]
    public UnityEngine.Playables.PlayableDirector cutsceneDirector;
    private UnityEngine.Playables.PlayableDirector pausedDirector;
    

    private NPCDialogue currentDialogue;
    private int dialogueIndex;
    private bool isTyping, isDialogueActive;
private bool skipTyping;
    private Coroutine typingCoroutine;
    private bool uiReady = false;
    private bool canAdvance = false;
    private bool isCutscenePlaying = false;
    private int selectedChoiceIndex = 0;
private DialogueChoice currentChoice;
    
    
    private enum WaterState { notDrink, drink }
    private WaterState waterState = WaterState.notDrink;
    private enum AddState { notAdd, add }
    private AddState addState = AddState.notAdd;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    public void SelectPreviousChoiceInput(InputAction.CallbackContext context)
{
    if (!context.performed)
        return;

    if (!isDialogueActive)
        return;

    if (choicesContainer.childCount > 0)
    {
        SelectPreviousChoice();
    }
}

public void SelectNextChoiceInput(InputAction.CallbackContext context)
{
    if (!context.performed)
        return;

    if (!isDialogueActive)
        return;

    if (choicesContainer.childCount > 0)
    {
        SelectNextChoice();
    }
}

public void ConfirmChoiceInput(InputAction.CallbackContext context)
{
    if (!context.performed)
        return;

    if (!isDialogueActive)
        return;

    if (choicesContainer.childCount > 0)
    {
        ConfirmSelectedChoice();
    }
}
    public bool IsDialogueActive()
{
    return isDialogueActive;
}
    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    public bool IsCutscenePlaying()
{
    return isCutscenePlaying;
}

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
{  
    waterState = WaterState.notDrink;
    addState = AddState.notAdd;

    isDialogueActive = false;
    isTyping = false;
    isCutscenePlaying = false; // ADD THIS

    if (typingCoroutine != null)
        StopCoroutine(typingCoroutine);

    StartCoroutine(SetupUIAfterSceneLoad());
}

IEnumerator SetupUIAfterSceneLoad()
{
    uiReady = false;

while (GameObject.FindWithTag("DialoguePanel") == null)
{
    yield return null;
}

dialoguePanel = GameObject.FindWithTag("DialoguePanel");

dialogueText = dialoguePanel.GetComponentInChildren<TMP_Text>();
choicesContainer = dialoguePanel.transform.Find("ChoicesContainer");
canvasGroup = dialoguePanel.GetComponent<CanvasGroup>();
portraitImage = dialoguePanel.transform.Find("PortraitImage").GetComponent<Image>();

SetDialogueText("");
ClearChoices();
ShowDialogueUI(false);

uiReady = true; // ✅ IMPORTANT

Debug.Log("Dialogue UI reconnected!");
}

    // =========================
    // 🚀 ENTRY POINT
    // =========================
    public void StartDialogue(NPCDialogue dialogue)
{
    if (isCutscenePlaying && !dialogue.allowDuringCutscene)
{
    Debug.Log("Dialogue blocked because cutscene is playing.");
    return;
}
    Debug.Log("START DIALOGUE FRAME: " + Time.frameCount);
    if (!uiReady)
    {
        Debug.LogWarning("UI not ready yet!");
        return;
    }
    EnsureUI();

    Debug.Log("Panel: " + dialoguePanel);
Debug.Log("Text: " + dialogueText);
Debug.Log("Choices: " + choicesContainer);

    EnsureUI();
    
    if (dialoguePanel == null || dialogueText == null || choicesContainer == null)
    {
        Debug.LogError("Dialogue UI not found after scene load!");
        return;
    }

    currentDialogue = dialogue;

    dialogueIndex = 0;

if (waterState == WaterState.drink &&
    dialogue.drinkWater > 0)
{
    dialogueIndex = dialogue.drinkWater;
}

if (addState == AddState.add &&
    dialogue.addAdditional > 0)
{
    dialogueIndex = dialogue.addAdditional;
}

    ShowDialogueUI(true);

    isDialogueActive = true;

     StartCoroutine(EnableAdvanceAfterDelay());

    if (!dialogue.allowDuringCutscene)
{
    PauseController.SetPause(true);
}
    

    DisplayCurrentLine();
}
IEnumerator EnableAdvanceAfterDelay()
{
    canAdvance = false;
    yield return new WaitForSecondsRealtime(0.1f);
    canAdvance = true;
}

    // =========================
    // ▶ NEXT LINE
    // =========================
    public void NextLine()
{
     if (isCutscenePlaying &&
    !currentDialogue.allowDuringCutscene)
{
    return;
}
    if (!canAdvance)
    return;
    
    Debug.Log("NEXT LINE FRAME: " + Time.frameCount + " INDEX: " + dialogueIndex);
    if (!isDialogueActive) return;

    if (choicesContainer.childCount > 0)
    {
        return; // 🧠 prevent looping on choices
    }

    if (isTyping)
    {
        skipTyping = true;
        return;
    }

    ClearChoices();

    if (currentDialogue.endDialogueLines != null &&
        currentDialogue.endDialogueLines.Length > dialogueIndex &&
        currentDialogue.endDialogueLines[dialogueIndex])
    {
        EndDialogue();
        return;
    }

    foreach (DialogueChoice choice in currentDialogue.choices)
    {
        if (choice.dialogueIndex == dialogueIndex)
        {
            DisplayChoices(choice);
            return;
        }
    }

    dialogueIndex++;

    if (dialogueIndex < currentDialogue.dialogueLines.Length)
        DisplayCurrentLine();
    else
        EndDialogue();
}

    // =========================
    // ⌨ TYPEWRITER
    // =========================
    IEnumerator TypeLine()
{
    isTyping = true;
    skipTyping = false;

    string line = currentDialogue.dialogueLines[dialogueIndex];
    dialogueText.text = "";

    for (int i = 0; i < line.Length; i++)
    {
        if (skipTyping)
        {
            dialogueText.text = line; // instantly complete
            break;
        }

        dialogueText.text += line[i];

        AudioClip currentVoice = null;
float currentPitch = 1f;

// Get voice for current line
if (currentDialogue.voiceSounds != null &&
    currentDialogue.voiceSounds.Length > 0)
{
    int voiceIndex = Mathf.Clamp(
        dialogueIndex,
        0,
        currentDialogue.voiceSounds.Length - 1
    );

    currentVoice = currentDialogue.voiceSounds[voiceIndex];
}

// Get pitch for current line
if (currentDialogue.voicePitches != null &&
    currentDialogue.voicePitches.Length > 0)
{
    int pitchIndex = Mathf.Clamp(
        dialogueIndex,
        0,
        currentDialogue.voicePitches.Length - 1
    );

    currentPitch = currentDialogue.voicePitches[pitchIndex];
}

SoundEffectManager.PlayVoice(currentVoice, currentPitch);

        float currentTypingSpeed = currentDialogue.typingSpeed;

// Use per-line typing speed if available
if (currentDialogue.typingSpeeds != null &&
    currentDialogue.typingSpeeds.Length > 0)
{
    int speedIndex = Mathf.Clamp(
        dialogueIndex,
        0,
        currentDialogue.typingSpeeds.Length - 1
    );

    currentTypingSpeed =
        currentDialogue.typingSpeeds[speedIndex];
}

yield return new WaitForSecondsRealtime(currentTypingSpeed);
    }

    isTyping = false;
    skipTyping = false;

    // 👇 IMPORTANT: only run this AFTER typing is done

    foreach (DialogueChoice choice in currentDialogue.choices)
    {
        if (choice.dialogueIndex == dialogueIndex)
        {
            DisplayChoices(choice);
            yield break;
        }
    }

    if (currentDialogue.autoProgessLines != null &&
        currentDialogue.autoProgessLines.Length > dialogueIndex &&
        currentDialogue.autoProgessLines[dialogueIndex])
    {
        yield return new WaitForSecondsRealtime(currentDialogue.autoProgressDelay);

        if (!isDialogueActive) yield break;

        NextLine();
    }
}

    void DisplayCurrentLine()
{
    if (currentDialogue.drinkWaterLines != null &&
    dialogueIndex < currentDialogue.drinkWaterLines.Length &&
    currentDialogue.drinkWaterLines[dialogueIndex])
{
    waterState = WaterState.drink;
    DestroyWater();
}

if (currentDialogue.addAdditionalLines != null &&
    dialogueIndex < currentDialogue.addAdditionalLines.Length &&
    currentDialogue.addAdditionalLines[dialogueIndex])
{
    addState = AddState.add;
    DestroyAdd();
}
    Debug.Log("DISPLAYING LINE: " + dialogueIndex);
    if (typingCoroutine != null)
        StopCoroutine(typingCoroutine);

    ClearChoices();
    UpdatePortrait();
    typingCoroutine = StartCoroutine(TypeLine());
}

    // =========================
    // 🧩 CHOICES
    // =========================
void DisplayChoices(DialogueChoice choice)
{
    currentChoice = choice;
    selectedChoiceIndex = 0;

    foreach (var option in choice.options)
    {
        CreateChoiceButton(option.text, () => ChooseOption(option));
    }

    UpdateChoiceVisuals();
}

    public void SetPausedDirector(UnityEngine.Playables.PlayableDirector director)
{
    pausedDirector = director;
}

    void ChooseOption(ChoiceOption option)
    {
       if (option.drinks)
{
    waterState = WaterState.drink;
    DestroyWater();
}

if (option.additional)
{
    addState = AddState.add;
    DestroyAdd();
}

        if (option.playCutscene)
{
    GameObject obj =
        GameObject.Find(option.timelineObjectName);

    if (obj != null)
    {
        PlayableDirector director =
            obj.GetComponent<PlayableDirector>();

        if (director != null)
        {
            StartCoroutine(
                PlayTimelineCutscene(director)
            );
        }
        else
        {
            Debug.LogError(
                "No PlayableDirector found!"
            );
        }
    }
    else
    {
        Debug.LogError(
            "Timeline object not found!"
        );
    }

    return;
}

        if (option.loadScene && !string.IsNullOrEmpty(option.sceneName))
        {
            LoadScene(option.sceneName);
            return;
        }

        if (option.nextDialogueIndex < 0)
        {
            EndDialogue();
            return;
        }

        if (option.nextDialogueIndex == dialogueIndex)
{
    Debug.LogError("Choice loops to same dialogue index!");
    return;
}

        dialogueIndex = option.nextDialogueIndex;
        ClearChoices();
        DisplayCurrentLine();

        Debug.Log("Current Index: " + dialogueIndex);
        Debug.Log("Next Index: " + option.nextDialogueIndex);
    }
    void SelectPreviousChoice()
{
    if (currentChoice == null)
        return;

    selectedChoiceIndex--;

    if (selectedChoiceIndex < 0)
        selectedChoiceIndex = currentChoice.options.Length - 1;

    UpdateChoiceVisuals();
}

void SelectNextChoice()
{
    if (currentChoice == null)
        return;

    selectedChoiceIndex++;

    if (selectedChoiceIndex >= currentChoice.options.Length)
        selectedChoiceIndex = 0;

    UpdateChoiceVisuals();
}

void ConfirmSelectedChoice()
{
    if (currentChoice == null)
        return;

    ChooseOption(currentChoice.options[selectedChoiceIndex]);
}
void UpdateChoiceVisuals()
{
    for (int i = 0; i < choicesContainer.childCount; i++)
    {
        TMP_Text text =
            choicesContainer.GetChild(i)
            .GetComponentInChildren<TMP_Text>();

        if (i == selectedChoiceIndex)
        {
            text.text = "-> " + currentChoice.options[i].text;
        }
        else
        {
            text.text = currentChoice.options[i].text;
        }
    }
}

    // =========================
    // 🧼 END
    // =========================
    public void EndDialogue()
{
    StopAllCoroutines();

    isDialogueActive = false;

    SetDialogueText("");

    ShowDialogueUI(false);

    if (portraitImage != null)
        portraitImage.gameObject.SetActive(false);

    PauseController.SetPause(false);

    // RESUME TIMELINE
    if (pausedDirector != null)
{
    pausedDirector.playableGraph.GetRootPlayable(0).SetSpeed(1);
    pausedDirector = null;
}
}

    // =========================
    // 🛠 UTIL
    // =========================
    public void SetDialogueText(string text)
    {
        dialogueText.text = text;
    }

    public void ShowDialogueUI(bool show)
    {
        if (canvasGroup == null) return;

        canvasGroup.alpha = show ? 1 : 0;
        canvasGroup.interactable = show;
        canvasGroup.blocksRaycasts = show;
    }

   public void ClearChoices()
{
    currentChoice = null;

    foreach (Transform child in choicesContainer)
        Destroy(child.gameObject);
}

    public GameObject CreateChoiceButton(string text, UnityEngine.Events.UnityAction action)
    {
        GameObject btn = Instantiate(choiceButtonPrefab, choicesContainer);
        btn.GetComponentInChildren<TMP_Text>().text = text;
        btn.GetComponent<Button>().onClick.AddListener(action);
        return btn;
    }

    public void EnsureUI()
{

    if (dialoguePanel == null)
    {
        dialoguePanel = GameObject.FindWithTag("DialoguePanel");

        if (dialoguePanel != null)
        {
            dialogueText =
                dialoguePanel.transform
                .Find("DialogueText")
                .GetComponent<TMP_Text>();

            choicesContainer =
                dialoguePanel.transform
                .Find("ChoicesContainer");

            canvasGroup =
                dialoguePanel.GetComponent<CanvasGroup>();

                portraitImage =
    dialoguePanel.transform
    .Find("PortraitImage")
    .GetComponent<Image>();
        }
    }
    
}
void UpdatePortrait()
{
    if (portraitImage == null || currentDialogue == null)
        return;

    if (currentDialogue.portraits == null ||
        currentDialogue.portraits.Length == 0)
    {
        portraitImage.gameObject.SetActive(false);
        return;
    }

    int index = Mathf.Clamp(
        dialogueIndex,
        0,
        currentDialogue.portraits.Length - 1
    );

    Sprite portrait = currentDialogue.portraits[index];

    if (portrait != null)
    {
        portraitImage.sprite = portrait;
        portraitImage.gameObject.SetActive(true);
    }
    else
    {
        portraitImage.gameObject.SetActive(false);
    }
}



    void DestroyWater()
    {
        GameObject[] waters = GameObject.FindGameObjectsWithTag("Water");
        foreach (GameObject water in waters)
            Destroy(water);
    }
    void DestroyAdd()
    {
        GameObject[] adds = GameObject.FindGameObjectsWithTag("Add");
        foreach (GameObject add in adds)
            Destroy(add);
    }

    async void LoadScene(string sceneName)
{
    PauseController.SetPause(false);
    SceneManager.LoadScene(sceneName);
    await Task.Yield();

}

    IEnumerator PlayTimelineCutscene(PlayableDirector director)
{
    isCutscenePlaying = true;

    EndDialogue();
    PauseController.SetPause(true);

    director.time = 0;
    director.Play();

    yield return new WaitUntil(() =>
        director.state != PlayState.Playing
    );

    director.Stop();

    PauseController.SetPause(false);
    isCutscenePlaying = false;

    Debug.Log("=== TIMELINE FINISHED ===");
    Debug.Log("isCutscenePlaying = " + isCutscenePlaying);
}
}