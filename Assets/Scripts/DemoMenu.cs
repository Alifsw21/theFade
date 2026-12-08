using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class DemoMenu : MonoBehaviour
{
    [SerializeField] private PlayerMovement player;
    [SerializeField] private ColorCoreLevel level;
    [SerializeField] private TMP_Text objective;
    [SerializeField] private AudioSource openingMusic;
    [System.Serializable]
    private class StoryScene
    {
        public RectTransform slide;
        public string[] narration;
    }

    [SerializeField] private StoryScene[] storyScenes;

    [SerializeField] private RectTransform mainPanel, pausePanel, settingsPanel, worldPanel, gameOverPanel, storyPanel;
    [SerializeField] private TMP_Text soundCaption, subtitle;
    [SerializeField] private RectTransform narrationBand;
    private bool settingsFromPause;
    [SerializeField] private RectTransform hud;
    private RectTransform overlay;
    private Coroutine storyPlayback;
    [SerializeField] private RawImage[] hearts = new RawImage[PlayerMovement.MaxHealth];
    [SerializeField] private RectTransform armorRow;
    [SerializeField] private RectTransform staminaFill;
    [SerializeField] private Image staminaColor;
    private float displayedStamina = -1f;
    private int displayedArmor;
    private Rect fullHeartUV;
    private float displayedHealth = -1f;
    private float originalTimeScale;
    private static bool restartingLevel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRestartFlag() => restartingLevel = false;

    private void Awake()
    {
        originalTimeScale = Time.timeScale;
        AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        fullHeartUV = hearts[0].uvRect;
        foreach (var panel in new[] { mainPanel, pausePanel, settingsPanel, worldPanel, gameOverPanel, storyPanel })
            panel.gameObject.SetActive(false);
        player.Died += GameOver;
        if (restartingLevel)
        {
            restartingLevel = false;
            Play();
        }
        else
        {
            openingMusic.Play();
            MainMenu();
        }
    }

    private void LateUpdate()
    {
        if (!hud.gameObject.activeSelf) return;
        if (displayedStamina != player.Stamina)
        {
            displayedStamina = player.Stamina;
            staminaFill.anchorMax = new Vector2(displayedStamina / PlayerMovement.MaxStamina, 1f);
            staminaColor.color = player.CanAffordJump ? new Color32(242, 198, 110, 255) : new Color32(234, 127, 92, 255);
        }
        if (displayedArmor != player.Armor)
            UpdateArmorHearts(player.Armor);
        if (displayedHealth == player.Health) return;
        displayedHealth = player.Health;
        for (int i = 0; i < hearts.Length; i++)
        {
            float fill = Mathf.Clamp01(displayedHealth - i);
            var heart = hearts[i];
            heart.enabled = fill > 0f;
            var uv = fullHeartUV;
            uv.width *= fill;
            heart.uvRect = uv;
            var slot = (RectTransform)heart.rectTransform.parent;
            heart.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, slot.rect.width * fill);
        }
    }

    private void UpdateArmorHearts(int count)
    {
        armorRow.parent.gameObject.SetActive(count > 0);
        armorRow.parent.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 20 + 30 * count);
        for (int i = armorRow.childCount; i < count; i++)
        {
            var heart = Instantiate((RectTransform)armorRow.GetChild(0), armorRow);
            heart.name = "Hati Armor " + (i + 1);
            heart.anchoredPosition = new Vector2(30 * i, 0);
        }
        for (int i = 0; i < armorRow.childCount; i++)
            armorRow.GetChild(i).gameObject.SetActive(i < count);
        displayedArmor = count;
    }

    private void ShowPanel(RectTransform panel)
    {
        if (overlay) overlay.gameObject.SetActive(false);
        overlay = panel;
        overlay.gameObject.SetActive(true);
        player.enabled = level.enabled = false;
        Time.timeScale = 0f;
        hud.gameObject.SetActive(false);
    }

    private void MainMenu() => ShowPanel(mainPanel);
    private void Worlds() => ShowPanel(worldPanel);
    private void Pause() => ShowPanel(pausePanel);
    private void GameOver() => ShowPanel(gameOverPanel);

    private void Settings()
    {
        settingsFromPause = overlay == pausePanel;
        ShowPanel(settingsPanel);
        RefreshSoundCaption();
    }

    private void ToggleSound()
    {
        AudioListener.volume = AudioListener.volume > 0f ? 0f : 1f;
        PlayerPrefs.SetFloat("MasterVolume", AudioListener.volume);
        PlayerPrefs.Save();
        RefreshSoundCaption();
    }

    private void RefreshSoundCaption() =>
        soundCaption.text = AudioListener.volume > 0f ? "Suara: Aktif" : "Suara: Mati";

    private void BackFromSettings() => ShowPanel(settingsFromPause ? pausePanel : mainPanel);

    private void BeginStory()
    {
        ShowPanel(storyPanel);
        foreach (var scene in storyScenes)
        {
            scene.slide.anchoredPosition = Vector2.zero;
            scene.slide.gameObject.SetActive(false);
        }
        storyPlayback = StartCoroutine(PlayStory());
    }

    private void SkipStory()
    {
        if (storyPlayback == null) return;
        StopCoroutine(storyPlayback);
        storyPlayback = null;
        Play();
    }

    private IEnumerator PlayStory()
    {
        var current = storyScenes[0].slide;
        current.gameObject.SetActive(true);
        var band = narrationBand;
        band.gameObject.SetActive(true);

        for (int scene = 0; scene < storyScenes.Length; scene++)
        {
            if (scene > 0)
            {
                band.gameObject.SetActive(false);
                var next = storyScenes[scene].slide;
                next.gameObject.SetActive(true);
                const float slideDuration = .75f;
                for (float t = 0; t < slideDuration; t += Time.unscaledDeltaTime)
                {
                    float progress = Mathf.SmoothStep(0, 1, t / slideDuration);
                    float width = overlay.rect.width;
                    current.anchoredPosition = Vector2.left * (width * progress);
                    next.anchoredPosition = Vector2.right * (width * (1f - progress));
                    yield return null;
                }
                next.anchoredPosition = Vector2.zero;
                current.gameObject.SetActive(false);
                current = next;
                band.SetAsLastSibling();
                band.gameObject.SetActive(true);
            }

            foreach (string line in storyScenes[scene].narration)
            {
                subtitle.text = line;
                float readingTime = 1.2f + line.Split(' ').Length / 3f;
                yield return new WaitForSecondsRealtime(readingTime);
            }
        }
        storyPlayback = null;
        Play();
    }

    private void RestartLevel()
    {
        if (restartingLevel) return;
        restartingLevel = true;
        Time.timeScale = originalTimeScale;
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }

    private void Play()
    {
        openingMusic.Stop();
        if (overlay) overlay.gameObject.SetActive(false);
        overlay = null;
        Time.timeScale = originalTimeScale;
        player.enabled = level.enabled = true;
        hud.gameObject.SetActive(true);
        objective.gameObject.SetActive(true);
    }

    private void OnDestroy()
    {
        player.Died -= GameOver;
        Time.timeScale = originalTimeScale;
    }
}
