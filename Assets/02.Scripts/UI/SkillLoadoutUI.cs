using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 베이스캠프 스킬 장착 화면 (시안 B)
// 슬롯 선택 → 스킬 선택 순서로 장착. 이미 다른 슬롯에 있던 스킬이면 그 슬롯은 비움
public class SkillLoadoutUI : MonoBehaviour
{
    const int SkillSlotCount = 3;   // 0: 우클릭, 1: Ctrl, 2: Shift (Space 대시는 고정)

    [Header("플레이어")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerSkillController skillController;
    [SerializeField] private PlayerDataLoader dataLoader;

    [Header("왼쪽 다이아몬드 (0: 우클릭, 1: Ctrl, 2: Shift)")]
    [SerializeField] private Image[] slotIcons;
    [SerializeField] private GameObject[] slotHighlights;
    [SerializeField] private Sprite emptySlotSprite; 

    [Header("오른쪽 목록 (위에서부터 순서대로)")]
    [SerializeField] private SkillData[] skills;     // 회전베기, 일섬, 단검 쇄도
    [SerializeField] private TMP_Text[] skillTags;   // 각 줄의 Tag 글자

    [Header("안내 문구")]
    [SerializeField] private TMP_Text guideText;

    private int selectedSlot = -1;   // -1 = 아직 슬롯을 안 고름

    // ───────── 패널 켜짐/꺼짐 ─────────
    void OnEnable()
    {
        if (playerController.InputActions != null)
            playerController.InputActions.Player.Disable();   // 클릭이 공격으로 안 나가게

        selectedSlot = -1;
        Refresh();
    }

    void OnDisable()
    {
        if (playerController.InputActions != null)
            playerController.InputActions.Player.Enable();

        dataLoader.Save();   // 패널 닫을 때 영구 저장
    }

    // ───────── 버튼용 ─────────

    // 슬롯 버튼 (On Click: 0 / 1 / 2)
    public void SelectSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= SkillSlotCount) return;

        selectedSlot = slotIndex;
        Refresh();
    }

    // 목록 줄 버튼 (On Click: SkillData 에셋)
    public void EquipSkill(SkillData skill)
    {
        if (selectedSlot < 0 || skill == null) return;   // 슬롯을 안 골랐으면 무시

        int from = FindSkillSlot(skill);
        if (from == selectedSlot) return;                 // 이미 그 자리에 있음

        if (from >= 0)
            skillController.SetSkill(from, null);         // 원래 있던 자리 비우기

        skillController.SetSkill(selectedSlot, skill);
        Refresh();
    }

    // Clear Slot 버튼
    public void ClearSkill()
    {
        if (selectedSlot < 0) return;

        skillController.SetSkill(selectedSlot, null);
        Refresh();
    }

    // ───────── 내부 ─────────

    // 이 스킬이 들어 있는 슬롯 번호 (없으면 -1)
    // 런 시작 시 SkillData를 복사본으로 쓰기 때문에 == 대신 skill_ID로 비교
    int FindSkillSlot(SkillData skill)
    {
        for (int i = 0; i < SkillSlotCount; i++)
        {
            SkillSlot slot = skillController.GetSlot(i);
            if (slot != null && !slot.IsEmpty && slot.data.skill_ID == skill.skill_ID)
                return i;
        }
        return -1;
    }

    void Refresh()
    {
        // 왼쪽 다이아몬드
        for (int i = 0; i < SkillSlotCount; i++)
        {
            SkillSlot slot = skillController.GetSlot(i);
            bool hasSkill = slot != null && !slot.IsEmpty;

            if (i < slotIcons.Length && slotIcons[i] != null)
            {
                slotIcons[i].enabled = true;   // 항상 켜둠 (클릭 받아야 하니까)
                slotIcons[i].sprite = hasSkill ? slot.data.icon : emptySlotSprite;
            }

            if (i < slotHighlights.Length && slotHighlights[i] != null)
                slotHighlights[i].SetActive(i == selectedSlot);
        }

        // 오른쪽 목록
        for (int i = 0; i < skills.Length && i < skillTags.Length; i++)
        {
            int at = FindSkillSlot(skills[i]);
            skillTags[i].text = at >= 0 ? $"Slot {at + 1}" : "Empty";
        }

        // 안내 문구
        if (guideText != null)
            guideText.text = selectedSlot < 0 ? "Click a slot" : "Choose a skill";
    }
}