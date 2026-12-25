using System.Diagnostics;
using UnityEngine;

// 모든 패턴이 공통으로 갖는 값
public class BossPatternData : ScriptableObject
{
    public int patternId;
    public float castTime;
    public float cooldown;
    public float warningTime;
    public int damage;
    public float atk_Range;
    public bool countThis; // 공격 횟수 세기
    public AudioClip patternSound;
}





