using UnityEngine;
using UnityEngine.UI;
public class BuffUI : MonoBehaviour
{
    public BuffData buffData;
    private int currentStack;
    public int CurrentStack => currentStack;
    [SerializeField] private Image iconImage;
    public TMPro.TextMeshProUGUI countText;
    public float currentDuration ;
    void Awake()
    {
        if(buffData != null)
            Initialize(buffData);
    }
    void Update()
    {
        currentDuration -= Time.deltaTime;

        iconImage.fillAmount = GetProgress();
    }

    public void Initialize(BuffData data)
    {
        buffData = data;
        currentStack = 0;
        currentDuration = 0f;
    }

    public void ChangeStack(int newStack)
    {
        currentStack = Mathf.Clamp(newStack, 0, buffData.maxStack);
        Debug.Log(currentStack);
        countText.text = currentStack.ToString();
    }

    private float GetProgress()
    {
        return Mathf.Clamp01(currentDuration/buffData.duration);
    }
    
}
