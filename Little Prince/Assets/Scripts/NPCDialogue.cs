using UnityEngine;

[CreateAssetMenu(fileName = "NewNPCDialogue", menuName = "NPC Dialogue")]
public class NPCDialogue : ScriptableObject
{
    public string npcName;
    public Sprite[] portraits;
    public string[] dialogueLines;

    public bool[] autoProgessLines;
    public bool[] endDialogueLines;

    public float autoProgressDelay = 2.0f;

    public float typingSpeed = 0.03f;
    public float[] typingSpeeds;

    public AudioClip[] voiceSounds;
    public float[] voicePitches;
    public float voicePitch = 1.0f;

    public DialogueChoice[] choices = new DialogueChoice[0];

    public int drinkWater;
    public int addAdditional;

    public bool allowDuringCutscene = false;

    public bool[] drinkWaterLines;
    public bool[] addAdditionalLines;
}


[System.Serializable]
public class DialogueChoice
{
    public int dialogueIndex;
    public ChoiceOption[] options;
}


[System.Serializable]
public class ChoiceOption
{
    public string text;
    public int nextDialogueIndex;

    public bool drinks;
    public bool additional;

    public bool loadScene;
    public string sceneName;

    public bool playCutscene;
    public string timelineObjectName;
}