using UnityEngine;

public class BuffController : MonoBehaviour
{
    [SerializeField] private BuffUI[] buffUI;

    void Update()
    {
        foreach(BuffUI ui in buffUI)
        {
            if(ui == null) continue;
            if(ui.buffData == null) continue;
            if(ui.currentDuration > 0) ui.gameObject.SetActive(true);
            else if(ui.CurrentStack == 0)
                ui.gameObject.SetActive(false);
            else
            {
                ui.gameObject.SetActive(false);
                ui.ChangeStack(0);
            }
            
        }
    }
    public void IncreaseStack(BuffData buffData)
    {
        // 버프 UI를 찾아서 스택 증가
        if(buffData == null) return;

        BuffUI ui = FindBuffUI(buffData);
        if(ui == null) return;

        ui.ChangeStack(ui.CurrentStack + 1);
        ui.currentDuration = buffData.duration; // 지속시간 초기화
    }

    private BuffUI FindBuffUI(BuffData buffData)
    {
        
        foreach(BuffUI ui in buffUI)
        {
            if (ui == null || ui.buffData == null) continue;
            if (buffData == null) return null; 
            if(ui.buffData.id == buffData.id) 
                return ui;
        }
        return null;
    }

    public int GetStack(BuffData buffData)
    {
        BuffUI ui = FindBuffUI(buffData);
        return ui != null ? ui.CurrentStack : 0;
    }

    // 스택을 전부 소모하고, 소모한 개수를 돌려줌
    public int ConsumeAll(BuffData buffData)
    {
        Debug.Log("[열의] 소모");
        BuffUI ui = FindBuffUI(buffData);
        if (ui == null) return 0;

        int consumed = ui.CurrentStack;
        ui.ChangeStack(0);
        ui.currentDuration = 0f;
        return consumed;
    }

    public void ClearAll()
    {
        foreach (BuffUI ui in buffUI)
        {
            if (ui == null) continue;
            ui.ChangeStack(0);
            ui.currentDuration = 0f;
        }
    }

    
}
