using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 메뉴: Tools > Game Flow
public static class GameFlowSetup
{
    // 스테이지 순서 (위에서부터 1스테이지). 새 스테이지 씬을 만들면 여기에 추가
    static readonly string[] StageOrder =
    {
        "Assets/Scenes/Main_Tutorial.unity",
        "Assets/Scenes/map_parkminkyu.unity",
    };

    [MenuItem("Tools/Game Flow/Add Game Flow To Current Scene")]
    static void AddToScene()
    {
        var existing = Object.FindObjectOfType<StageManager>(true);
        if (existing != null)
        {
            Selection.activeObject = existing.gameObject;
            EditorUtility.DisplayDialog("Game Flow", "이 씬에는 이미 StageManager가 있습니다.", "OK");
            return;
        }

        var go = new GameObject("GameFlow");
        var ui = go.AddComponent<GameUI>();
        var stage = go.AddComponent<StageManager>();
        stage.ui = ui;
        Undo.RegisterCreatedObjectUndo(go, "Add Game Flow");
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeObject = go;

        int puzzles = Object.FindObjectsOfType<PuzzleManager>(true).Length;
        Debug.Log($"[GameFlow] GameFlow 추가 완료 (PuzzleManager {puzzles}개 감지). 씬을 저장하세요 (Ctrl+S).");
    }

    [MenuItem("Tools/Game Flow/Set Build Scenes (Stage Order)")]
    static void SetBuildScenes()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        var missing = new List<string>();
        foreach (var path in StageOrder)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
                scenes.Add(new EditorBuildSettingsScene(path, true));
            else missing.Add(path);
        }
        EditorBuildSettings.scenes = scenes.ToArray();

        string list = string.Join("\n", scenes.Select((s, i) => $"{i}: {s.path}"));
        Debug.Log($"[GameFlow] Build Settings 씬 설정:\n{list}");
        if (missing.Count > 0) Debug.LogWarning("[GameFlow] 찾을 수 없는 씬: " + string.Join(", ", missing));
        EditorUtility.DisplayDialog("Game Flow", "Build Settings 씬 순서:\n" + list, "OK");
    }
}
