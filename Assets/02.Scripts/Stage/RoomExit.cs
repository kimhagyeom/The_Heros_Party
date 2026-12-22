using UnityEngine;

public class RoomExit : MonoBehaviour
{
    [SerializeField] private Room nextRoom;
    [SerializeField] private Transform arrivalPoint; //비우면 기본 도착 위치
    [SerializeField] private GameObject fog1; //길을 막는 콜라이더
    [SerializeField] private RockBarrier barrier; //길을 막는 바위

    private void Start()
    {
        barrier.transform.localPosition = fog1.transform.localPosition; //콜라이더 위치에 맞춤
        if (!fog1.activeSelf) barrier.gameObject.SetActive(false);
    }
    private void OnTriggerEnter(Collider other)
    {
        if(!other.CompareTag("Player")) return;

        StageManager.Instance.RequestMoveTo(nextRoom, arrivalPoint);
    }
    public void DisableFog()
    {
        if (!fog1.activeSelf) return;
        fog1.SetActive(false);
        barrier.Open();
    }
    public void EnableFog()
    {
        if (fog1 != null) fog1.SetActive(true);
        barrier.gameObject.SetActive(true);
        barrier.Close();
    }
}
