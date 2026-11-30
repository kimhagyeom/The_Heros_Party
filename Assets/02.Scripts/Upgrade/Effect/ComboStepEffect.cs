using UnityEngine;
[CreateAssetMenu(fileName = "UpgradeEffect", menuName = "Upgrade/ComboStepEffect")]
public class ComboStepEffect : UpgradeEffect
{
    public int [] stepPercents;
    public bool removeLastStep;
    public override void Apply(UpgradeContext ctx)
    {
        for(int i=0; i<stepPercents.Length; i++)
        {
            ctx.weaponData.combo_Step[i].damageRate *= 1f + stepPercents[i] / 100f;
        }
        if(removeLastStep && ctx.weaponData.combo_Step.Length > 1)
            System.Array.Resize(ref ctx.weaponData.combo_Step, ctx.weaponData.combo_Step.Length - 1);
    }
}
