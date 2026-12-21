using UnityEngine;

public class HealFountain : InteractableObject
{
    [SerializeField] private GameObject healEffect;
    [SerializeField] private float healAmount;
    
    protected override void Interact()
    {
        if(playerHealth == null) return;
        playerHealth.Heal(healAmount);
        Instantiate(healEffect,playerHealth.gameObject.transform);
    }
}
