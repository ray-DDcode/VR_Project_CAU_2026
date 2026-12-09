using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

// VR 월드 스페이스 UI (시작 메뉴 / 퍼즐 클리어 토스트 / 스테이지 클리어 / 엔딩)
// 씬에 직접 UI를 배치하지 않아도 되도록 실행 시 코드로 생성함.
// 버튼은 XR Ray(트리거)와 마우스 둘 다로 누를 수 있음.
public class GameUI : MonoBehaviour
{
    [Header("표시")]
    public string gameTitle = "VR Lab Puzzle";
    [TextArea] public string howToPlay = "Trigger : Pick up\nA : Place     B : Switch item";
    [Tooltip("한글을 쓰려면 한글 TMP 폰트를 지정 (비우면 TMP 기본 폰트 → 한글 깨짐)")]
    public TMP_FontAsset font;

    [Header("배치 (카메라 기준)")]
    public float distance = 1.6f;
    public float heightOffset = -0.1f;
    public float toastSeconds = 2.5f;

    [Header("색상")]
    public Color panelColor = new(0.07f, 0.09f, 0.13f, 0.92f);
    public Color buttonColor = new(0.18f, 0.52f, 0.92f, 1f);
    public Color textColor = Color.white;

    const float Scale = 0.0015f;   // 800 x 500 px → 1.2m x 0.75m

    Canvas menuCanvas, toastCanvas;
    TMP_Text titleText, bodyText, toastText;
    Transform buttonRow;
    Coroutine toastRoutine;

    public bool IsStartMenuOpen { get; private set; }
    public bool IsMenuOpen => menuCanvas != null && menuCanvas.gameObject.activeSelf;

    static StageManager Stage => StageManager.Instance;

    void Awake()
    {
        EnsureEventSystem();
        BuildMenu();
        BuildToast();
        HideAll();
    }

    void LateUpdate()
    {
        // 토스트는 시야를 따라다님
        if (toastCanvas != null && toastCanvas.gameObject.activeSelf)
            PlaceInFront(toastCanvas.transform, distance * 0.9f, 0.25f, smooth: true);
    }

    // ---------------- 화면 ----------------
    public void ShowStartMenu()
    {
        ShowMenu(gameTitle, howToPlay,
            ("Start", () => Stage?.StartGame()),
            ("Quit", () => Stage?.QuitGame()));
        IsStartMenuOpen = true;
    }

    public void ShowStageClear(string stageName)
    {
        ShowMenu("STAGE CLEAR!", stageName,
            ("Next Stage", () => Stage?.NextStage()),
            ("Restart", () => Stage?.RestartStage()));
    }

    public void ShowEnding()
    {
        ShowMenu("ALL CLEAR!", "Thank you for playing",
            ("Play Again", () => Stage?.BackToFirstStage()),
            ("Quit", () => Stage?.QuitGame()));
    }

    public void ShowToast(string message)
    {
        if (toastText == null) return;
        toastText.text = message;
        toastCanvas.gameObject.SetActive(true);
        PlaceInFront(toastCanvas.transform, distance * 0.9f, 0.25f, smooth: false);
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(HideToastLater());
    }

    public void HideAll()
    {
        IsStartMenuOpen = false;
        if (menuCanvas != null) menuCanvas.gameObject.SetActive(false);
        if (toastCanvas != null) toastCanvas.gameObject.SetActive(false);
    }

    IEnumerator HideToastLater()
    {
        yield return new WaitForSeconds(toastSeconds);
        toastCanvas.gameObject.SetActive(false);
        toastRoutine = null;
    }

    void ShowMenu(string title, string body, params (string label, UnityAction onClick)[] buttons)
    {
        IsStartMenuOpen = false;
        titleText.text = title;
        bodyText.text = body;

        for (int i = buttonRow.childCount - 1; i >= 0; i--) Destroy(buttonRow.GetChild(i).gameObject);
        foreach (var (label, onClick) in buttons) CreateButton(buttonRow, label, onClick);

        menuCanvas.gameObject.SetActive(true);
        PlaceInFront(menuCanvas.transform, distance, heightOffset, smooth: false);
    }

    // ---------------- 배치 ----------------
    void PlaceInFront(Transform t, float dist, float up, bool smooth)
    {
        var cam = Camera.main != null ? Camera.main.transform : transform;
        var fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up);
        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
        fwd.Normalize();

        var pos = cam.position + fwd * dist + Vector3.up * up;
        var rot = Quaternion.LookRotation(fwd, Vector3.up);
        if (smooth)
        {
            float k = 1f - Mathf.Exp(-6f * Time.deltaTime);
            t.SetPositionAndRotation(Vector3.Lerp(t.position, pos, k), Quaternion.Slerp(t.rotation, rot, k));
        }
        else t.SetPositionAndRotation(pos, rot);
    }

    // ---------------- 생성 ----------------
    void BuildMenu()
    {
        menuCanvas = CreateCanvas("GameMenu", new Vector2(800, 500), interactive: true);
        var bg = AddImage(menuCanvas.transform, "Panel", panelColor);
        Stretch(bg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        titleText = CreateText(menuCanvas.transform, "Title", 68, FontStyles.Bold);
        Stretch(titleText.rectTransform, new Vector2(0, 0.68f), new Vector2(1, 0.95f), new(30, 0), new(-30, 0));

        bodyText = CreateText(menuCanvas.transform, "Body", 34, FontStyles.Normal);
        Stretch(bodyText.rectTransform, new Vector2(0, 0.32f), new Vector2(1, 0.68f), new(40, 0), new(-40, 0));

        var row = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.layer = gameObject.layer;
        row.transform.SetParent(menuCanvas.transform, false);
        Stretch((RectTransform)row.transform, new Vector2(0, 0.06f), new Vector2(1, 0.28f), new(60, 0), new(-60, 0));
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 40;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;
        buttonRow = row.transform;
    }

    void BuildToast()
    {
        toastCanvas = CreateCanvas("GameToast", new Vector2(700, 120), interactive: false);
        var bg = AddImage(toastCanvas.transform, "Panel", new Color(panelColor.r, panelColor.g, panelColor.b, 0.8f));
        Stretch(bg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        toastText = CreateText(toastCanvas.transform, "Text", 44, FontStyles.Bold);
        Stretch(toastText.rectTransform, Vector2.zero, Vector2.one, new(20, 0), new(-20, 0));
    }

    Canvas CreateCanvas(string name, Vector2 size, bool interactive)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        go.layer = LayerMask.NameToLayer("UI") >= 0 ? LayerMask.NameToLayer("UI") : gameObject.layer;
        go.transform.SetParent(transform, false);

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        canvas.sortingOrder = 100;

        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one * Scale;

        if (interactive)
        {
            go.AddComponent<GraphicRaycaster>();              // 마우스 / 에디터
            go.AddComponent<TrackedDeviceGraphicRaycaster>(); // XR 컨트롤러 Ray
        }
        return canvas;
    }

    Image AddImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    TMP_Text CreateText(Transform parent, string name, float size, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = textColor;
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = true;
        t.raycastTarget = false;
        return t;
    }

    void CreateButton(Transform parent, string label, UnityAction onClick)
    {
        var img = AddImage(parent, $"Button_{label}", buttonColor);
        var btn = img.gameObject.AddComponent<Button>();
        var colors = btn.colors;
        colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
        colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(onClick);

        var text = CreateText(img.transform, "Label", 36, FontStyles.Bold);
        Stretch(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        text.text = label;
    }

    static void Stretch(RectTransform rt, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
    {
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = offMin; rt.offsetMax = offMax;
    }

    // XR Ray로 UI를 누르려면 EventSystem에 XRUIInputModule이 필요
    static void EnsureEventSystem()
    {
        var es = FindObjectOfType<EventSystem>();
        if (es == null)
        {
            es = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        }
        if (es.GetComponent<XRUIInputModule>() != null) return;

        foreach (var m in es.GetComponents<BaseInputModule>()) m.enabled = false;
        es.gameObject.AddComponent<XRUIInputModule>();
        Debug.Log("[GameUI] EventSystem에 XRUIInputModule 추가 (XR Ray로 UI 클릭 가능)");
    }
}
