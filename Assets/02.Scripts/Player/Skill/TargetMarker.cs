using UnityEngine;

public class TargetMarker : MonoBehaviour
{
    [SerializeField] private PlayerSkillController skillController;
    [SerializeField] private Transform marker;
    [SerializeField] private float heightOffset = 0.5f;
    private Camera cam;
    void Start()
    {
        cam = Camera.main;
        marker.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        Enemy target = skillController.HasTargetSkill() ? skillController.FindCursorTarget() : null;

        // 그림이 꺼져 있으면(보스 순간이동 중) 못 찾아서 null
        SpriteRenderer spriteRenderer = target != null ? target.GetComponentInChildren<SpriteRenderer>() : null;

        marker.gameObject.SetActive(spriteRenderer != null);

        if (spriteRenderer == null) return;

        Bounds bounds = target.GetComponent<Collider>().bounds;
        Transform sprite = spriteRenderer.transform;

        //그림이 왼/오른쪽 있을때 중간에 있게
        float x = bounds.center.x - sprite.position.x + target.MarkerOffset.x;

        if (sprite.lossyScale.x < 0f) x = -x;

        float y = bounds.max.y + heightOffset + target.MarkerOffset.y;
        float z = bounds.center.z + target.MarkerOffset.z;
        marker.position = new Vector3(sprite.position.x + x, y, z);
        marker.rotation = cam.transform.rotation;
    }
}
