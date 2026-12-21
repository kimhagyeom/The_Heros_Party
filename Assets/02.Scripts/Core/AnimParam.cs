using UnityEngine;

public enum AnimParam
{
    IsMoving,//bool
    IsBack,//bool
    Attack,//Trigger
    Dash,//Trigger
    Death,
    Damaged,

    //보스
    IsStunned,//bool
    Idle,//Trigger
    MagicMissile,//Trigger
    IceSpike,//Trigger
    Lightning,//Trigger
    Push,//Trigger
    Meteor,//Trigger
    MeteorDrop,//Trigger
    IceSpike2,//Trigger
    IceSpike2Hit,//Trigger
    Shield//Trigger
}
public static class AnimHash
{
    public static readonly int IsMoving = Animator.StringToHash(nameof(AnimParam.IsMoving));
    public static readonly int IsBack = Animator.StringToHash(nameof(AnimParam.IsBack));
    public static readonly int Attack = Animator.StringToHash(nameof(AnimParam.Attack));
    public static readonly int Dash = Animator.StringToHash(nameof(AnimParam.Dash));
    public static readonly int Death = Animator.StringToHash(nameof(AnimParam.Death));
    public static readonly int Damaged = Animator.StringToHash(nameof(AnimParam.Damaged));

    public static readonly int IsStunned = Animator.StringToHash(nameof(AnimParam.IsStunned));
    public static readonly int Idle = Animator.StringToHash(nameof(AnimParam.Idle));
    public static readonly int MagicMissile = Animator.StringToHash(nameof(AnimParam.MagicMissile));
    public static readonly int IceSpike = Animator.StringToHash(nameof(AnimParam.IceSpike));
    public static readonly int Lightning = Animator.StringToHash(nameof(AnimParam.Lightning));
    public static readonly int Push = Animator.StringToHash(nameof(AnimParam.Push));
    public static readonly int Meteor = Animator.StringToHash(nameof(AnimParam.Meteor));
    public static readonly int MeteorDrop = Animator.StringToHash(nameof(AnimParam.MeteorDrop));
    public static readonly int IceSpike2 = Animator.StringToHash(nameof(AnimParam.IceSpike2));
    public static readonly int IceSpike2Hit = Animator.StringToHash(nameof(AnimParam.IceSpike2Hit));
    public static readonly int Shield = Animator.StringToHash(nameof(AnimParam.Shield));
}
