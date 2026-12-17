#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BulkFontReplacer : EditorWindow
{
    private TMP_FontAsset _targetFont;
    private TMP_FontAsset _onlyReplaceFont;
    private bool _resetMaterial = true;

    [MenuItem("Tools/TMP Font Replacer")]
    public static void Open()
    {
        GetWindow<BulkFontReplacer>("TMP Font Replacer");
    }

    private void OnGUI()
    {
        _targetFont = (TMP_FontAsset)EditorGUILayout.ObjectField(
            "Target Font", _targetFont, typeof(TMP_FontAsset), false);

        _onlyReplaceFont = (TMP_FontAsset)EditorGUILayout.ObjectField(
            "Only Replace (Optional)", _onlyReplaceFont, typeof(TMP_FontAsset), false);

        _resetMaterial = EditorGUILayout.Toggle("Reset Font Material", _resetMaterial);

        EditorGUILayout.Space(8);

        using (new EditorGUI.DisabledScope(_targetFont == null))
        {
            if (GUILayout.Button("Replace in Open Scene(s)"))
                ReplaceInOpenScenes();

            if (GUILayout.Button("Replace in All Prefabs (Assets/)"))
                ReplaceInPrefabs();
        }
    }

    private void ReplaceInOpenScenes()
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Bulk Replace TMP Fonts");
        int undoGroup = Undo.GetCurrentGroup();

        int replacedCount = 0;

        for (int s = 0; s < SceneManager.sceneCount; s++)
        {
            Scene scene = SceneManager.GetSceneAt(s);
            if (!scene.isLoaded)
                continue;

            bool sceneModified = false;
            GameObject[] roots = scene.GetRootGameObjects();

            foreach (GameObject root in roots)
            {
                TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
                foreach (TMP_Text tmp in texts)
                {
                    if (!ShouldReplace(tmp))
                        continue;

                    Undo.RecordObject(tmp, "Replace TMP Font");
                    ApplyFont(tmp);
                    EditorUtility.SetDirty(tmp);

                    replacedCount++;
                    sceneModified = true;
                }
            }

            if (sceneModified)
                EditorSceneManager.MarkSceneDirty(scene);
        }

        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log($"[TMP Font Replacer] Sahnedeki {replacedCount} metin guncellendi.");
    }

    private void ReplaceInPrefabs()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        int modifiedPrefabs = 0;
        int replacedTexts = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                continue;

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(path);
            bool modified = false;

            try
            {
                TMP_Text[] texts = prefabRoot.GetComponentsInChildren<TMP_Text>(true);
                foreach (TMP_Text tmp in texts)
                {
                    if (!ShouldReplace(tmp))
                        continue;

                    ApplyFont(tmp);
                    replacedTexts++;
                    modified = true;
                }

                if (modified)
                {
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
                    modifiedPrefabs++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[TMP Font Replacer] {modifiedPrefabs} prefab icinde toplam {replacedTexts} metin guncellendi.");
    }

    private bool ShouldReplace(TMP_Text tmp)
    {
        if (tmp == null)
            return false;

        if (_onlyReplaceFont != null && tmp.font != _onlyReplaceFont)
            return false;

        return true;
    }

    private void ApplyFont(TMP_Text tmp)
    {
        tmp.font = _targetFont;

        if (_resetMaterial && _targetFont.material != null)
            tmp.fontSharedMaterial = _targetFont.material;
    }
}
#endif