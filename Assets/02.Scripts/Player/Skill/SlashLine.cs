using UnityEngine;

public class SlashLine : MonoBehaviour
{
    [SerializeField] private LineRenderer line;
    [SerializeField] private float duration = 0.25f;
    [SerializeField] private float width = 0.6f;
    private float elapsed;
    public void Show(Vector3 start, Vector3 end)
    {
        line.positionCount = 2;
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        line.widthMultiplier = width;
        Destroy(gameObject, duration);
    }
    void Update()
    {
        elapsed += Time.deltaTime;
        line.widthMultiplier = Mathf.Lerp(width, 0f, elapsed / duration);
    }
}