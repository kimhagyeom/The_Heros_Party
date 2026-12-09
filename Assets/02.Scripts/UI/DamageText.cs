using UnityEngine;
using TMPro;
using System.Text;

public enum DamageType{ Normal, Burned }

public class DamageText : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 1.5f; // ���� �ö󰡴� �ӵ�
    [SerializeField] private float lifeTime = 0.8f;  // ���������� �ɸ��� �ð�
    [SerializeField] private TMP_SpriteAsset normalAsset;
    [SerializeField] private TMP_SpriteAsset burnedAsset;

    private TextMeshPro text;
    private float delay;
    private Color startColor;
    private float timer;
    private Camera cam;
    private static readonly StringBuilder sb = new StringBuilder();

    void Awake()
    {
        text = GetComponent<TextMeshPro>();
        startColor = text.color;
        cam = Camera.main;
    }

    // ���� ���� Enemy�� ȣ���ؼ� ���ڸ� �־���
    public void Setup(float damage, DamageType damageType = DamageType.Normal, float delay = 0f)
    {
        this.delay = delay;
        text.enabled = (delay <= 0f);

        sb.Clear();
        if (damageType == DamageType.Burned)
        {
            sb.Append("<sprite index=10 tint=1>");
            text.spriteAsset = burnedAsset;
        }
        else 
        {
            text.spriteAsset = normalAsset;
        }

        string num = ((int)damage).ToString(); // "123"

        foreach (char c in num)
        {
            int digit = c - '0';   // '1' → 1
            sb.Append("<sprite index=").Append(digit).Append(" tint=1>");
        }

        text.text = sb.ToString();
    }

    void Update()
    {
        if (delay > 0f)
        {
            delay -= Time.deltaTime;
            if (delay <= 0f) text.enabled = true;
            return; // 기다리는 동안은 이동, 페이드 안 함
        }
        timer += Time.deltaTime;

        // ���� �̵�
        transform.position += Vector3.up * moveSpeed * Time.deltaTime;

        // ���� �����ϰ�
        float alpha = 1f - (timer / lifeTime);
        text.color = new Color(startColor.r, startColor.g, startColor.b, alpha);

        if (timer >= lifeTime)
        {
            Destroy(gameObject);
        }
    }

    void LateUpdate()
    {
        // �׻� ī�޶� �ٶ󺸰� ��
        if (cam != null)
        {
            transform.rotation = cam.transform.rotation;
        }
    }
}