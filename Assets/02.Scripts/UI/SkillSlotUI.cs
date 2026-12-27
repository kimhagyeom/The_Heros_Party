using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SkillSlotUI : MonoBehaviour
{
    [Header("스킬 아이콘")]
    [SerializeField] private Image cooldownOverlay;      // Image Type: Filled
    [SerializeField] private Image shadowImage;          // 뒤에 깔린 어두운 아이콘 (Shadow)
    [SerializeField] private Sprite emptySprite;         // 빈 슬롯 그림

    [Header("스택 표시 (2스택 이상)")]
    [SerializeField] private GameObject swordGroup;      // 칼들을 묶는 부모 (켜고 끄기용)
    [SerializeField] private Transform swordContainer;   // 칼이 생성될 위치 (Layout Group)
    [SerializeField] private Image swordPrefab;          // 칼 프리팹 (Image Type: Filled)

    private readonly List<Image> swordIcons = new List<Image>();
    private SkillSlot slot;

    public void Bind(SkillSlot slot)
    {
        this.slot = slot;
        RefreshIcon();
        RebuildSwords();
    }

    void Update()
    {
        if (slot == null || slot.IsEmpty)
        {
            cooldownOverlay.fillAmount = 0f;
            swordGroup.SetActive(false);
            return;
        }

        // 강화로 MaxStacks가 바뀌면 칼 개수를 다시 맞춤
        int needed = slot.MaxStacks > 1 ? slot.MaxStacks : 0;
        if (swordIcons.Count != needed)
            RebuildSwords();

        if (slot.MaxStacks <= 1)
            UpdateSingle();
        else
            UpdateMulti();
    }

    // 1스택: 스킬 아이콘 자체가 0 → 1로 차오름
    void UpdateSingle()
    {
        cooldownOverlay.color = Color.white;
        cooldownOverlay.fillAmount = slot.IsFull ? 1f : GetProgress();
    }

    // 2스택 이상: 칼이 한 칸씩 차오름
    void UpdateMulti()
    {
        // 아이콘은 항상 꽉 채우고, 스택이 0이면 어둡게
        cooldownOverlay.fillAmount = 1f;
        cooldownOverlay.color = slot.stacks > 0 ? Color.white : Color.gray;

        for (int i = 0; i < swordIcons.Count; i++)
        {
            if (i < slot.stacks)
                swordIcons[i].fillAmount = 1f;            // 사용 가능
            else if (i == slot.stacks)
                swordIcons[i].fillAmount = GetProgress(); // 지금 충전 중
            else
                swordIcons[i].fillAmount = 0f;            // 대기 중
        }
    }

    void RebuildSwords()
    {
        // 기존 칼 제거
        foreach (Transform gem in swordContainer)
        {
            Destroy(gem.gameObject);
        }
        swordIcons.Clear();

        int max = (slot == null || slot.IsEmpty) ? 0 : slot.MaxStacks;
        bool useSwords = max > 1;
        swordGroup.SetActive(useSwords);
        if (!useSwords) return;

        for (int i = 0; i < max; i++)
        {
            Image gem = Instantiate(swordPrefab,swordContainer);
            gem.transform.rotation = Quaternion.identity; //각도 조정
            swordIcons.Add(gem.transform.GetChild(0).GetComponent<Image>());
        }
    }
    void RefreshIcon()
    {
        Sprite icon = (slot == null || slot.IsEmpty) ? emptySprite : slot.data.icon;

        cooldownOverlay.sprite = icon;
        if (shadowImage != null) shadowImage.sprite = icon;
        Debug.Log($"[HUD] {gameObject.name} ← {(slot == null || slot.IsEmpty ? "비어 있음" : slot.data.skill_Name)}");
    }

    // 0(방금 사용) → 1(충전 완료)
    float GetProgress()
    {
        if (slot.data.cooldown <= 0f) return 1f;
        return Mathf.Clamp01(1f - slot.rechargeRemaining / slot.data.cooldown);
    }
}