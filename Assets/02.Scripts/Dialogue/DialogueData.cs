using System;
using UnityEngine;

[CreateAssetMenu(fileName = "DialogueData", menuName = "Scriptable Objects/DialogueData")]
public class DialogueData : ScriptableObject
{
    public DialogueLine[] dialogueLine;   
}
public enum CameraKey { Normal, Boss , Player}

[Serializable]
public class DialogueLine
{
    public string characterName;
    [TextArea] public string dialogueLines;
    public Sprite characterSprite;
    public CameraKey cameraKey;
    
}