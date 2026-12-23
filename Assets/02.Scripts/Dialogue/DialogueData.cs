using System;
using UnityEngine;

[CreateAssetMenu(fileName = "DialogueData", menuName = "Scriptable Objects/DialogueData")]
public class DialogueData : ScriptableObject
{
    public DialogueLine dialogueLine;
    
}

[Serializable]
public class DialogueLine
{
    public string characterNaem;
    [TextArea] public string dialogueLines;
    public Sprite characterSprite;

}