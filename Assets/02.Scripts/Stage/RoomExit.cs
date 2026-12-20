using UnityEngine;

public class RoomExit : MonoBehaviour
{
    [SerializeField] private Room nextRoom;
    [SerializeField] private Transform arrivalPoint; //비우면 기본 도착 위치
    [SerializeField] private GameObject fog1;
    private void OnTriggerEnter(Collider other)
    {
        if(!other.CompareTag("Player")) return;

        StageManager.Instance.RequestMoveTo(nextRoom, arrivalPoint);
    }
    public void DisableFog()
    {
        fog1.SetActive(false);
    }
    public void EnableFog()
    {
        if (fog1 != null) fog1.SetActive(true);
    }
}
