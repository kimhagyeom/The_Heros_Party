using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
[CreateAssetMenu(fileName = "GameDatabase", menuName = "Data/BuffData")]
public class BuffData : ScriptableObject
{
    public int id;
    public string name;
    public int maxStack;
    public float duration;
    public bool isDebuff;
}
