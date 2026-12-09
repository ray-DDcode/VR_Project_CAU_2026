using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 스테이지 진행 관리: 씬의 PuzzleManager 클리어를 모아서 스테이지 클리어 → 다음 씬(Build Settings 순서)으로 이동
public class StageManager : MonoBehaviour
{
    public enum ClearRule { AllPuzzles, FinalPuzzleOnly }

    [Tooltip("비워두면 씬의 모든 PuzzleManager를 자동으로 찾음")]
    public List<PuzzleManager> puzzles = new();
    [Tooltip("AllPuzzles: 모든 퍼즐 클리어 시 / FinalPuzzleOnly: finalPuzzle 클리어 시 스테이지 클리어")]
    public ClearRule clearRule = ClearRule.AllPuzzles;
    public PuzzleManager finalPuzzle;

    [Tooltip("UI에 표시할 스테이지 이름 (비우면 씬 이름)")]
    public string stageTitle;
    [Tooltip("Build Settings 첫 번째 씬에서 시작 메뉴 표시")]
    public bool showStartMenuOnFirstScene = true;

    public GameUI ui;
    public UnityEvent onStageCleared;

    [Header("에디터/시뮬레이터 테스트용 단축키")]
    public bool keyboardShortcuts = true;   // Enter: 시작/다음, R: 재시작, C: 강제 클리어

    readonly HashSet<PuzzleManager> cleared = new();
    readonly Dictionary<PuzzleManager, UnityAction> handlers = new();
    bool stageCleared;

    public static StageManager Instance { get; private set; }
    public int ClearedCount => cleared.Count;
    public int TotalCount => puzzles.Count;
    public bool IsStageCleared => stageCleared;

    public bool HasNextStage
    {
        get
        {
            int idx = SceneManager.GetActiveScene().buildIndex;
            return idx >= 0 && idx + 1 < SceneManager.sceneCountInBuildSettings;
        }
    }

    void Awake()
    {
        Instance = this;
        if (puzzles.Count == 0) puzzles.AddRange(FindObjectsOfType<PuzzleManager>(true));
        puzzles.RemoveAll(p => p == null);
        if (ui == null) ui = FindObjectOfType<GameUI>(true);
        if (string.IsNullOrEmpty(stageTitle)) stageTitle = SceneManager.GetActiveScene().name;

        if (puzzles.Count == 0) Debug.LogWarning("[StageManager] 씬에 PuzzleManager가 없음 → 클리어 판정 불가", this);
        if (clearRule == ClearRule.FinalPuzzleOnly && finalPuzzle == null)
        {
            Debug.LogWarning("[StageManager] FinalPuzzleOnly인데 finalPuzzle이 비어 있음 → AllPuzzles로 동작", this);
            clearRule = ClearRule.AllPuzzles;
        }
    }

    void OnEnable()
    {
        foreach (var p in puzzles)
        {
            var pm = p;
            UnityAction h = () => OnPuzzleCleared(pm);
            handlers[pm] = h;
            pm.onCleared.AddListener(h);
        }
    }

    void OnDisable()
    {
        foreach (var kv in handlers)
            if (kv.Key != null) kv.Key.onCleared.RemoveListener(kv.Value);
        handlers.Clear();
    }

    void Start()
    {
        bool firstScene = SceneManager.GetActiveScene().buildIndex == 0;
        if (ui != null && showStartMenuOnFirstScene && firstScene) ui.ShowStartMenu();
        else if (ui != null) ui.ShowToast(stageTitle);
    }

    void Update()
    {
        if (!keyboardShortcuts || Keyboard.current == null) return;
        var kb = Keyboard.current;
        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
        {
            if (ui != null && ui.IsStartMenuOpen) StartGame();
            else if (stageCleared) NextStage();
        }
        if (kb.rKey.wasPressedThisFrame) RestartStage();
        if (kb.cKey.wasPressedThisFrame && !stageCleared) StageClear();   // 발표/테스트용 강제 클리어
    }

    void OnPuzzleCleared(PuzzleManager pm)
    {
        if (stageCleared || !cleared.Add(pm)) return;
        Debug.Log($"[StageManager] {pm.name} 클리어 ({cleared.Count}/{puzzles.Count})");

        bool done = clearRule == ClearRule.FinalPuzzleOnly
            ? pm == finalPuzzle
            : cleared.Count >= puzzles.Count;

        if (done) StageClear();
        else if (ui != null) ui.ShowToast($"Puzzle Clear!  ({cleared.Count}/{puzzles.Count})");
    }

    void StageClear()
    {
        stageCleared = true;
        Debug.Log($"[StageManager] 스테이지 클리어: {stageTitle}");
        onStageCleared.Invoke();
        if (ui == null) return;
        if (HasNextStage) ui.ShowStageClear(stageTitle);
        else ui.ShowEnding();
    }

    // ---- UI 버튼에서 호출 ----
    public void StartGame()
    {
        if (ui != null) { ui.HideAll(); ui.ShowToast(stageTitle); }
    }

    public void NextStage()
    {
        if (!HasNextStage) { if (ui != null) ui.ShowEnding(); return; }
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    public void RestartStage() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

    public void BackToFirstStage() => SceneManager.LoadScene(0);

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
