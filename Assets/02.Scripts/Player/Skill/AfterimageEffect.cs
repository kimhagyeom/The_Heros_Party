using UnityEngine;
using UnityEngine.InputSystem;

public class AfterimageEffect : MonoBehaviour
{
    [SerializeField] private Color ghostColor = new Color(0f, 0f, 0f, 0.5f);    private SpriteRenderer[] bodyRenderers;

    private void Start()
    {
        bodyRenderers = GetComponentsInChildren<SpriteRenderer>();
        Debug.Log(bodyRenderers.Length);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
            CreateGhost();
    }

    public GameObject CreateGhost(SkillData skillData = null)
    {
        GameObject root = new GameObject("Afterimage");
        root.transform.position = transform.position;

        Debug.Log($"[잔상] 찾은 렌더러 {bodyRenderers.Length}개");
        foreach (SpriteRenderer src in bodyRenderers)
        {
             Debug.Log($"  {src.name}: sprite={(src.sprite != null ? src.sprite.name : "없음")}, enabled={src.enabled}", src);
            if(src.sprite == null|| !src.enabled) continue;

            GameObject piece = new GameObject(src.name + "_Ghost");
            SpriteRenderer sr = piece.AddComponent<SpriteRenderer>();

            // 지금 보이는 그림 그대로 복사
            sr.sprite = src.sprite;
            sr.flipX = src.flipX;                    // 좌우 방향도 같게
            sr.sortingLayerID = src.sortingLayerID;  // 그려지는 순서
            sr.sortingOrder = src.sortingOrder - 1;  // 원래 캐릭터보다 뒤에
            sr.color = ghostColor;                   // 검은 반투명
            sr.sharedMaterial = src.sharedMaterial;
            sr.sortingOrder = src.sortingOrder;   

            // 위치·회전·크기 똑같이 (스프라이트는 크기도 맞춰야 함)
            piece.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation);
            piece.transform.localScale = src.transform.lossyScale;
            piece.transform.SetParent(root.transform, true);
        }

        Destroy(root, skillData != null ? skillData.skillExtra.shadowAtkdelay : 0.3f);
        return root;
    }
}
