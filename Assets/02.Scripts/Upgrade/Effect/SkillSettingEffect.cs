using UnityEngine;

[CreateAssetMenu(menuName = "Upgrade/SkillSettingEffect")]
public class SkillSettingEffect : UpgradeEffect
{
    [Header("숫자")]

    [Header("이동 설정")]
    public bool changeMove;           // 이동 방식을 바꿀지
    public bool isPierce;
    public SkillExtra skillExtra;
    public MoveType moveType;
    public float moveDistance;

    public override void Apply(UpgradeContext ctx)
    {
        if(ctx.skillData == null) return;
        if (changeMove)
        {
            ctx.skillData.move_Type = moveType;
            ctx.skillData.move_Distance = moveDistance;
        }
        if (isPierce)
            ctx.skillData.projectile_Pierce = true;
        if (skillExtra.hit_Count > 1)
            ctx.skillData.skillExtra.hit_Count = skillExtra.hit_Count;
        if(skillExtra.clearProjectiles)
            ctx.skillData.skillExtra.clearProjectiles = true;
        if(skillExtra.otherCooldownReduce > 0)
            ctx.skillData.skillExtra.otherCooldownReduce = skillExtra.otherCooldownReduce;
        if(skillExtra.isPull)
            ctx.skillData.skillExtra.isPull = true;
        if(skillExtra.returnWindow > 0)
            ctx.skillData.skillExtra.returnWindow = skillExtra.returnWindow;
        if(skillExtra.repeatHitRate > 0)
            ctx.skillData.skillExtra.repeatHitRate = skillExtra.repeatHitRate;
        if(skillExtra.shadowAtkdelay > 0)
            ctx.skillData.skillExtra.shadowAtkdelay = skillExtra.shadowAtkdelay;
    }
}