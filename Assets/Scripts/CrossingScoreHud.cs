using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
public class CrossingScoreHud : MonoBehaviour
{
    [SerializeField] private GridPlayerMovement player;

    private const float PulseDuration = 0.24f;
    private static readonly Color Ink = new Color(0.06f, 0.1f, 0.15f, 1f);

    private RectTransform safeAreaLayout;
    private Text scoreText;
    private Text finalScoreText;
    private GameObject gameOverOverlay;
    private Button retryButton;
    private Font hudFont;
    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;
    private int displayedScore = -1;
    private float pulseElapsed = PulseDuration;

    private void Awake()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        gameObject.AddComponent<GraphicRaycaster>();

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(720f, 1280f);
        scaler.matchWidthOrHeight = 0.5f;
        hudFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        safeAreaLayout = CreateRect("Safe Area", transform);
        scoreText = CreateText("Score Label", safeAreaLayout, string.Empty, 46, TextAnchor.MiddleLeft);
        RectTransform label = scoreText.rectTransform;
        label.anchorMin = label.anchorMax = new Vector2(0f, 1f);
        label.pivot = new Vector2(0f, 1f);
        label.anchoredPosition = new Vector2(24f, -20f);
        label.sizeDelta = new Vector2(360f, 80f);

        Outline outline = scoreText.gameObject.AddComponent<Outline>();
        outline.effectColor = Ink;
        outline.effectDistance = new Vector2(2f, -2f);

        BuildGameOverMenu();
    }

    private void BuildGameOverMenu()
    {
        RectTransform overlay = CreateRect("Game Over Overlay", transform);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        Image backdrop = overlay.gameObject.AddComponent<Image>();
        backdrop.color = new Color(0.02f, 0.04f, 0.07f, 0.7f);
        gameOverOverlay = overlay.gameObject;

        RectTransform panel = CreateRect("Game Over Panel", overlay);
        panel.sizeDelta = new Vector2(480f, 350f);
        Image panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.color = Ink;

        Text title = CreateText("Game Over Title", panel, "It's over", 48, TextAnchor.MiddleCenter);
        title.rectTransform.anchoredPosition = new Vector2(0f, 103f);
        title.rectTransform.sizeDelta = new Vector2(440f, 66f);

        finalScoreText = CreateText("Final Score", panel, string.Empty, 38, TextAnchor.MiddleCenter);
        finalScoreText.rectTransform.anchoredPosition = new Vector2(0f, 28f);
        finalScoreText.rectTransform.sizeDelta = new Vector2(440f, 58f);

        RectTransform buttonLayout = CreateRect("Try Again Button", panel);
        buttonLayout.anchoredPosition = new Vector2(0f, -82f);
        buttonLayout.sizeDelta = new Vector2(340f, 88f);
        Image buttonImage = buttonLayout.gameObject.AddComponent<Image>();
        buttonImage.color = new Color(0.96f, 0.78f, 0.44f);
        retryButton = buttonLayout.gameObject.AddComponent<Button>();
        retryButton.targetGraphic = buttonImage;
        retryButton.onClick.AddListener(RestartRun);

        Text buttonLabel = CreateText("Try Again Label", buttonLayout, "Try Again", 36, TextAnchor.MiddleCenter);
        buttonLabel.color = Ink;
        buttonLabel.rectTransform.anchorMin = Vector2.zero;
        buttonLabel.rectTransform.anchorMax = Vector2.one;
        buttonLabel.rectTransform.offsetMin = buttonLabel.rectTransform.offsetMax = Vector2.zero;

        gameOverOverlay.SetActive(false);
    }

    private void LateUpdate()
    {
        UpdateSafeArea();
        int score = player == null ? 0 : player.Score;
        if (score != displayedScore)
        {
            if (displayedScore >= 0 && score > displayedScore)
                pulseElapsed = 0f;

            displayedScore = score;
            scoreText.text = $"Score {score}";
        }

        if (pulseElapsed < PulseDuration)
        {
            pulseElapsed = Mathf.Min(pulseElapsed + Time.unscaledDeltaTime, PulseDuration);
            float progress = pulseElapsed / PulseDuration;
            float scale = 1f + Mathf.Sin(progress * Mathf.PI) * 0.22f;
            scoreText.rectTransform.localScale = Vector3.one * scale;
        }

        if (player != null && player.IsRunOver && !gameOverOverlay.activeSelf)
            ShowGameOver(score);
    }

    private void UpdateSafeArea()
    {
        Rect area = Screen.safeArea;
        Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
        if (screenSize.x <= 0 || screenSize.y <= 0 ||
            (area == lastSafeArea && screenSize == lastScreenSize))
            return;

        lastSafeArea = area;
        lastScreenSize = screenSize;
        safeAreaLayout.anchorMin = new Vector2(area.xMin / screenSize.x, area.yMin / screenSize.y);
        safeAreaLayout.anchorMax = new Vector2(area.xMax / screenSize.x, area.yMax / screenSize.y);
        safeAreaLayout.offsetMin = safeAreaLayout.offsetMax = Vector2.zero;
    }

    private void ShowGameOver(int score)
    {
        if (EventSystem.current == null)
            new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));

        finalScoreText.text = $"Your score {score}";
        scoreText.gameObject.SetActive(false);
        gameOverOverlay.SetActive(true);
        retryButton.Select();
    }

    private void RestartRun()
    {
        retryButton.interactable = false;
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject element = new GameObject(name, typeof(RectTransform));
        RectTransform rect = (RectTransform)element.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private Text CreateText(string name, Transform parent, string value, int size, TextAnchor alignment)
    {
        Text text = CreateRect(name, parent).gameObject.AddComponent<Text>();
        text.font = hudFont;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }
}
