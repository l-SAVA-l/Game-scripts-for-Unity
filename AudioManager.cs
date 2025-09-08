using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI; // Для работы с UI элементами, такими как Slider, Button, Image
using UnityEngine.SceneManagement; // Добавлено для отслеживания загрузки сцен

public class AudioManager : MonoBehaviour
{
    // Синглтон - единственный экземпляр менеджера в игре
    public static AudioManager Instance { get; private set; }

    [Header("Audio Source")]
    public AudioSource musicAudioSource; // Для фоновой музыки

    [Header("Music Settings")]
    public AudioClip defaultBackgroundMusic; // Музыка по умолчанию для запуска

    [Header("Audio Mixer Settings")]
    public AudioMixer mainAudioMixer; // Твой главный AudioMixer
    // Имя параметра громкости в AudioMixer (ОЧЕНЬ ВАЖНО, ПРОВЕРЬ В СВОЕМ МИКСЕРЕ!)
    private const string MIXER_MASTER_VOLUME_PARAM = "Volume"; // <--- ПРОВЕРЬ ЭТО ИМЯ!

    // --- УДАЛЕНЫ ПУБЛИЧНЫЕ ССЫЛКИ НА UI ЭЛЕМЕНТЫ ИЗ ИНСПЕКТОРА
    // --- Теперь AudioManager будет получать их через метод InitializeUIReferences
    // --- ОСТАВЛЕНЫ только ссылки на спрайты иконок, т.к. это АССЕТЫ, а не ОБЪЕКТЫ СЦЕНЫ
    [Header("Mute Icons")]
    public Sprite muteIcon;           // Иконка звука выключен
    public Sprite unmuteIcon;         // Иконка звука включен

    // Внутренние ссылки на UI элементы (будут назначаться динамически)
    private Slider _masterVolumeSlider;
    private Button _muteButton;
    private Image _muteButtonImage;

    // Внутренние переменные состояния
    private float lastMasterVolumeBeforeMute = 1f; // Сохраняем громкость перед заглушением
    private bool isMuted = false;

    private void Awake()
    {
        // Реализация синглтона
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // Сохраняем AudioManager между сценами
            Debug.Log("[AudioManager] Единственный экземпляр создан и сохранен.");
        }
        else
        {
            // Если дубликат найден, уничтожаем его
            Debug.LogWarning("[AudioManager] Обнаружен дубликат AudioManager. Удаляю.");
            Destroy(gameObject);
            return; // Выходим, чтобы предотвратить дальнейшую инициализацию дубликата
        }

        // Инициализация AudioSource для музыки
        if (musicAudioSource == null)
        {
            musicAudioSource = GetComponent<AudioSource>();
            if (musicAudioSource == null)
            {
                musicAudioSource = gameObject.AddComponent<AudioSource>();
                Debug.LogWarning("[AudioManager] musicAudioSource не назначен, добавлен автоматически.");
            }
        }
        musicAudioSource.loop = true; // Фоновая музыка обычно зациклена
    }

    private void OnEnable()
    {
        Debug.Log("[AudioManager] OnEnable called. Subscribing to sceneLoaded event.");
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        Debug.Log("[AudioManager] OnDisable called. Unsubscribing from sceneLoaded event.");
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // Этот метод будет вызван при загрузке ЛЮБОЙ сцены
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log($"[AudioManager] OnSceneLoaded: Scene '{scene.name}' (Index: {scene.buildIndex}) loaded.");
        // Здесь мы пока не трогаем UI, это делает MainMenuController
        // Главное - сбросить Time.timeScale, если он был изменен (например, на паузе)
        Time.timeScale = 1f;
    }

    private void Start()
    {
        // Проверка ссылок на компоненты, которые не UI и должны быть назначены в инспекторе
        if (mainAudioMixer == null) Debug.LogError("[AudioManager] mainAudioMixer не назначен! Громкость микшера не будет управляться.");
        if (musicAudioSource == null) Debug.LogError("[AudioManager] musicAudioSource не назначен! Музыка не будет воспроизводиться.");
        if (muteIcon == null || unmuteIcon == null) Debug.LogWarning("[AudioManager] Иконки mute/unmute не назначены в AudioManager.");

        // Запуск музыки по умолчанию, если она назначена и не играет
        if (defaultBackgroundMusic != null && musicAudioSource != null && !musicAudioSource.isPlaying)
        {
            musicAudioSource.clip = defaultBackgroundMusic;
            musicAudioSource.Play();
            Debug.Log($"[AudioManager] Запускаю музыку по умолчанию: {defaultBackgroundMusic.name}");
        }
        else if (defaultBackgroundMusic == null)
        {
            Debug.LogWarning("[AudioManager] Фоновая музыка по умолчанию не назначена.");
        }

        // Загрузка сохраненных настроек (без привязки к UI здесь)
        LoadVolumeSettingsOnly();
    }

    /// <summary>
    /// Этот метод вызывается MainMenuController для передачи актуальных UI элементов.
    /// </summary>
    public void InitializeUIReferences(Slider slider, Button button, Image buttonImage)
    {
        Debug.Log("[AudioManager] InitializeUIReferences called by MainMenuController.");
        _masterVolumeSlider = slider;
        _muteButton = button;
        _muteButtonImage = buttonImage;

        // Теперь, когда у нас есть ссылки на UI, мы можем их настроить.
        // Сначала удалим старые слушатели, чтобы избежать дублирования.
        if (_muteButton != null)
        {
            _muteButton.onClick.RemoveAllListeners();
            _muteButton.onClick.AddListener(ToggleMute);
        }
        else
        {
            Debug.LogWarning("[AudioManager] Mute Button passed to InitializeUIReferences is null!");
        }

        if (_masterVolumeSlider != null)
        {
            _masterVolumeSlider.onValueChanged.RemoveAllListeners();
            _masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeSliderChanged);
        }
        else
        {
            Debug.LogWarning("[AudioManager] Master Volume Slider passed to InitializeUIReferences is null!");
        }

        // После получения ссылок и переподписки, загружаем и применяем настройки
        LoadAndApplyVolumeSettingsToUI();
    }

    // Вызывается из Slider.OnValueChanged (через MainMenuController)
    public void SetMasterVolume(float sliderValue)
    {
        // Защита от log10(0)
        float safeValue = Mathf.Max(sliderValue, 0.0001f);
        float dB = Mathf.Log10(safeValue) * 20;

        if (mainAudioMixer != null)
        {
            mainAudioMixer.SetFloat(MIXER_MASTER_VOLUME_PARAM, dB);
            // Debug.Log($"[AudioManager] Громкость '{MIXER_MASTER_VOLUME_PARAM}' установлена на: {dB} dB (Slider: {sliderValue})");
        }
        else
        {
            Debug.LogWarning("[AudioManager] AudioMixer не назначен, не могу установить громкость.");
        }

        // Сохраняем значение ползунка
        PlayerPrefs.SetFloat("MasterVolume", sliderValue);
        PlayerPrefs.Save();

        // Если не заглушено, обновляем lastMasterVolumeBeforeMute
        if (!isMuted)
        {
            lastMasterVolumeBeforeMute = sliderValue;
            PlayerPrefs.SetFloat("LastMasterVolumeBeforeMute", lastMasterVolumeBeforeMute);
            PlayerPrefs.Save();
        }
    }

    // Переключение Mute/Unmute
    public void ToggleMute()
    {
        isMuted = !isMuted; // Переключаем состояние

        if (isMuted)
        {
            // Заглушить: сохраняем текущую громкость перед заглушением
            // Используем _masterVolumeSlider.value, если он существует, иначе 1f
            lastMasterVolumeBeforeMute = (_masterVolumeSlider != null) ? _masterVolumeSlider.value : 1f;
            SetMasterVolume(0f); // Устанавливаем громкость микшера на 0
            if (_masterVolumeSlider != null)
            {
                _masterVolumeSlider.SetValueWithoutNotify(0f); // Обновляем ползунок без вызова OnMasterVolumeSliderChanged
            }
            Debug.Log("[AudioManager] Звук заглушен.");
        }
        else
        {
            // Размьютить: восстанавливаем громкость
            SetMasterVolume(lastMasterVolumeBeforeMute); // Устанавливаем громкость микшера на сохраненное значение
            if (_masterVolumeSlider != null)
            {
                _masterVolumeSlider.SetValueWithoutNotify(lastMasterVolumeBeforeMute); // Обновляем ползунок
            }
            Debug.Log("[AudioManager] Звук разглушен, восстановлено до: " + lastMasterVolumeBeforeMute);
        }

        // Сохраняем состояние mute
        PlayerPrefs.SetInt("IsMuted", isMuted ? 1 : 0);
        PlayerPrefs.SetFloat("LastMasterVolumeBeforeMute", lastMasterVolumeBeforeMute); // Сохраняем на всякий случай
        PlayerPrefs.Save();

        UpdateMuteButtonIcon();
    }

    // Обновление иконки кнопки Mute
    private void UpdateMuteButtonIcon()
    {
        if (_muteButtonImage != null && muteIcon != null && unmuteIcon != null)
        {
            _muteButtonImage.sprite = isMuted ? muteIcon : unmuteIcon;
            Debug.Log($"[AudioManager] Иконка mute обновлена на {(isMuted ? "muteIcon" : "unmuteIcon")}.");
        }
        else
        {
            // Проверьте эти назначения в Инспекторе (для muteIcon и unmuteIcon)
            // И убедитесь, что MainMenuController передает корректный muteButtonImage
            Debug.LogWarning("[AudioManager] Не могу обновить иконку mute. _muteButtonImage или иконки null. Проверьте назначения в инспекторе.");
        }
    }

    // Обработчик изменения значения ползунка громкости
    private void OnMasterVolumeSliderChanged(float value)
    {
        // Если пользователь двинул слайдер из 0 (или был заглушен) в >0, размьючиваем
        if (isMuted && value > 0.0001f)
        {
            isMuted = false;
            PlayerPrefs.SetInt("IsMuted", 0);
            PlayerPrefs.Save();
            Debug.Log("[AudioManager] Слайдер двинут >0, разглушаю.");
            UpdateMuteButtonIcon(); // Обновляем иконку
        }
        // Если не заглушен, но сдвинут в 0, то считаем, что пользователь заглушил
        else if (!isMuted && value <= 0.0001f)
        {
            isMuted = true;
            PlayerPrefs.SetInt("IsMuted", 1);
            PlayerPrefs.Save();
            Debug.Log("[AudioManager] Слайдер двинут в 0, заглушаю.");
            UpdateMuteButtonIcon();
        }
        SetMasterVolume(value); // Применяем громкость к микшеру
    }

    // Загрузка настроек громкости из PlayerPrefs - только значения, без UI
    private void LoadVolumeSettingsOnly()
    {
        isMuted = PlayerPrefs.GetInt("IsMuted", 0) == 1; // По умолчанию не заглушен
        lastMasterVolumeBeforeMute = PlayerPrefs.GetFloat("LastMasterVolumeBeforeMute", 1f); // По умолчанию полная громкость

        float loadedVolume = PlayerPrefs.GetFloat("MasterVolume", 1f); // Текущая громкость, по умолчанию 1f

        if (isMuted)
        {
            SetMasterVolume(0f); // Если заглушен, сразу ставим 0 на микшере
        }
        else
        {
            SetMasterVolume(loadedVolume); // Иначе применяем сохраненную громкость на микшере
        }
        Debug.Log($"[AudioManager] Загружены настройки (только в микшер): Muted={isMuted}, LastVol={lastMasterVolumeBeforeMute}, CurrentVol={loadedVolume}");
    }

    // Загрузка настроек громкости из PlayerPrefs и применение к UI
    private void LoadAndApplyVolumeSettingsToUI()
    {
        isMuted = PlayerPrefs.GetInt("IsMuted", 0) == 1; // По умолчанию не заглушен
        lastMasterVolumeBeforeMute = PlayerPrefs.GetFloat("LastMasterVolumeBeforeMute", 1f); // По умолчанию полная громкость

        float loadedVolume = PlayerPrefs.GetFloat("MasterVolume", 1f); // Текущая громкость, по умолчанию 1f

        if (isMuted)
        {
            SetMasterVolume(0f); // Если заглушен, сразу ставим 0
        }
        else
        {
            SetMasterVolume(loadedVolume); // Иначе применяем сохраненную громкость
        }

        if (_masterVolumeSlider != null)
        {
            // Устанавливаем значение слайдера, не вызывая его OnValueChanged
            _masterVolumeSlider.SetValueWithoutNotify(isMuted ? 0f : loadedVolume);
        }
        Debug.Log($"[AudioManager] Загружены настройки и применены к UI: Muted={isMuted}, LastVol={lastMasterVolumeBeforeMute}, CurrentVol={loadedVolume}");
        UpdateMuteButtonIcon(); // Обновляем иконку после загрузки настроек
    }

    // Отписываемся от событий при уничтожении, чтобы избежать утечек памяти
    void OnDestroy()
    {
        if (this == Instance)
        {
            if (_muteButton != null)
                _muteButton.onClick.RemoveListener(ToggleMute);
            if (_masterVolumeSlider != null)
                _masterVolumeSlider.onValueChanged.RemoveListener(OnMasterVolumeSliderChanged);
            Instance = null; // Clear static instance on destruction
        }
        SceneManager.sceneLoaded -= OnSceneLoaded; // Убедиться, что отписываемся
    }

    // --- Методы для внешнего использования ---

    public void PlayBackgroundMusic(AudioClip clip)
    {
        if (musicAudioSource != null && clip != null)
        {
            if (musicAudioSource.clip != clip)
            {
                musicAudioSource.clip = clip;
                musicAudioSource.Play();
                Debug.Log($"[AudioManager] Запущена фоновая музыка: {clip.name}");
            }
            else if (!musicAudioSource.isPlaying)
            {
                musicAudioSource.Play();
                Debug.Log($"[AudioManager] Возобновлена фоновая музыка: {clip.name}");
            }
        }
        else
        {
            Debug.LogWarning("[AudioManager] Не могу воспроизвести фоновую музыку: musicAudioSource или clip равен null.");
        }
    }

    public void StopBackgroundMusic()
    {
        if (musicAudioSource != null && musicAudioSource.isPlaying)
        {
            musicAudioSource.Stop();
            Debug.Log("[AudioManager] Фоновая музыка остановлена.");
        }
    }
}
