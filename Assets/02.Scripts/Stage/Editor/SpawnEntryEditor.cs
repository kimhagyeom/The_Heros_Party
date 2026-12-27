using UnityEditor;
using UnityEngine;

// Room이나 SpawnZone을 선택하면 씬 뷰에서 스폰 범위를 드래그로 옮기고 크기를 조절할 수 있음
[CustomEditor(typeof(Room))]
public class RoomEditor : SpawnEntryEditor { }

[CustomEditor(typeof(SpawnZone))]
public class SpawnZoneEditor : SpawnEntryEditor { }

public abstract class SpawnEntryEditor : Editor
{
    protected void OnSceneGUI()
    {
        Transform origin = ((Component)target).transform;

        serializedObject.Update();
        SerializedProperty entries = serializedObject.FindProperty("spawnEntries");

        for (int i = 0; i < entries.arraySize; i++)
        {
            SerializedProperty entry = entries.GetArrayElementAtIndex(i);
            SerializedProperty position = entry.FindPropertyRelative("position");
            SerializedProperty radius = entry.FindPropertyRelative("radius");
            int wave = entry.FindPropertyRelative("wave").intValue;
            int count = Mathf.Max(1, entry.FindPropertyRelative("count").intValue);
            Object prefab = entry.FindPropertyRelative("enemyPrefab").objectReferenceValue;

            Vector3 center = origin.TransformPoint(position.vector3Value);
            string enemyName = prefab != null ? prefab.name : "프리팹 없음";
            Handles.Label(center, $"[{i}] 웨이브 {wave} / {enemyName} x{count}");

            EditorGUI.BeginChangeCheck();
            Vector3 newCenter = Handles.PositionHandle(center, Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
                position.vector3Value = origin.InverseTransformPoint(newCenter);

            // 반경이 0이면 잡을 수가 없어서 핸들은 최소 1 크기로 표시
            EditorGUI.BeginChangeCheck();
            float newRadius = Handles.RadiusHandle(Quaternion.identity, center, Mathf.Max(1f, radius.floatValue));
            if (EditorGUI.EndChangeCheck())
                radius.floatValue = newRadius;
        }

        serializedObject.ApplyModifiedProperties();
    }
}
