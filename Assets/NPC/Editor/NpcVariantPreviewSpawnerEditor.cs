using UnityEditor;
using UnityEngine;

namespace Otval.NPC.Editor
{
    [CustomEditor(typeof(NpcVariantPreviewSpawner))]
    public sealed class NpcVariantPreviewSpawnerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Spawn All Variants"))
                {
                    foreach (Object selectedTarget in targets)
                    {
                        var spawner = (NpcVariantPreviewSpawner)selectedTarget;
                        Undo.RegisterFullObjectHierarchyUndo(spawner.gameObject, "Spawn NPC Variants");
                        int spawnedCount = spawner.SpawnAll();
                        EditorUtility.SetDirty(spawner.gameObject);
                        Debug.Log($"Spawned {spawnedCount} NPC variant preview objects.", spawner);
                    }
                }

                if (GUILayout.Button("Clear Preview"))
                {
                    foreach (Object selectedTarget in targets)
                    {
                        var spawner = (NpcVariantPreviewSpawner)selectedTarget;
                        Undo.RegisterFullObjectHierarchyUndo(spawner.gameObject, "Clear NPC Variant Preview");
                        spawner.ClearPreview();
                        EditorUtility.SetDirty(spawner.gameObject);
                    }
                }
            }
        }
    }
}
