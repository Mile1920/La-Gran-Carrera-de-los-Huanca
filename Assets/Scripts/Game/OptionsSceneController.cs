using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class OptionsSceneController : MonoBehaviour
{
    public Slider volumeSlider;
    public Text volumeValue;
    public Button backButton;
    public Button playButton;

    void Start()
    {
        AdaptOptionsCanvasToFullScreen();
        AndeanAudioSystem.EnsureInstance().StopBikeLoopSounds();

        float saved = PlayerPrefs.GetFloat("volumen_juego", 0.8f);
        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(saved);
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }
        SetVolume(saved);
        if (backButton != null) backButton.onClick.AddListener(() => SceneManager.LoadScene("Menu"));
        if (playButton != null) playButton.onClick.AddListener(() => SceneManager.LoadScene("Nivel 3"));
    }

    static void AdaptOptionsCanvasToFullScreen()
    {
        var canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        foreach (Transform child in canvas.transform)
        {
            if (child.name.Contains("Fondo") || child.name.Contains("Image"))
            {
                if (child is RectTransform rt)
                {
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
            }
        }
    }

#if UNITY_EDITOR
    public static void EditorApplyLayoutPreview() => AdaptOptionsCanvasToFullScreen();
#endif

    void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat("volumen_juego", value);
        AndeanAudioSystem.EnsureInstance().SetMasterVolume(value);
        if (volumeValue != null) volumeValue.text = Mathf.RoundToInt(value * 100) + " %";
    }
}
