using UnityEngine;

public class ClearObject : InteractableObject
{
    protected override void Interact(){
        UpgradeSelector.Instance.ShowUpgradeOptions(OnComplete);
    }
    private void OnComplete()
    {
        Destroy(gameObject);
    }
}
