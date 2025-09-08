using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro; 

public class MainMenuController : MonoBehaviour
{
    [Header("Панели меню")]
    public GameObject mainPanel;
    public GameObject settingsPanel;
    public GameObject aboutPanel;
    public GameObject levelSelectPanel;

    [Header("Панель подтверждения выхода")]
    public GameObject exitConfirmationPanel;
    public Button confirmExitButton;
    public Button cancelExitButton;

    // --- ПОЛЯ ДЛЯ ПРИВЯЗКИ UI ЭЛЕМЕНТОВ ПАНЕЛИ НАСТРОЕК (ДЕРЖИМ ЗДЕСЬ И ПРИВЯЗЫВАЕМ В ИНСПЕКТОРЕ!) ---
    [Header("Настройки UI (привяжите в инспекторе)")]
    public Button resetButton; // Кнопка "Сбросить прогресс"
    public Slider volumeSlider; // Слайдер громкости
    public Button muteButton;   // Кнопка "Выключить звук" (изображение на ней)
    public Image muteButtonImage; // Изображение кнопки mute/unmute (для изменения иконки)
    public Sprite muteIcon;       // Спрайт для состояния "выключен звук" (должны быть те же, что и в AudioManager!)
    public Sprite unmuteIcon;     // Спрайт для состояния "включен звук" (должны быть те же, что и в AudioManager!)


    void Start()
    {
        // Изначально показываем главное меню и скрываем все остальные
        ShowPanel(mainPanel);
        exitConfirmationPanel.SetActive(false);

        // При первой загрузке сцены Главного меню, инициализируем слушателей для настроек
        // Это важно, так как Start() вызывается только один раз для этого скрипта.
        // Дальнейшие вызовы будут происходить при открытии панели настроек.
        // RefreshSettingsListeners() вызовется при OnSettingsClicked()
    }

    /// <summary>
    /// Общий метод для показа одной панели и скрытия остальных
    /// </summary>
    private void ShowPanel(GameObject panelToShow)
    {
        mainPanel.SetActive(panelToShow == mainPanel);
        settingsPanel.SetActive(panelToShow == settingsPanel);
        aboutPanel.SetActive(panelToShow == aboutPanel);
        levelSelectPanel.SetActive(panelToShow == levelSelectPanel);
        exitConfirmationPanel.SetActive(false);
    }

    // Нажата кнопка "Играть"
    public void OnPlayClicked()
    {
        ShowPanel(levelSelectPanel);
    }

    // Нажата кнопка "Настройки"
    public void OnSettingsClicked()
    {
        ShowPanel(settingsPanel);

        // --- КРИТИЧЕСКИ ВАЖНО: ПЕРЕДАЕМ АКТУАЛЬНЫЕ UI ЭЛЕМЕНТЫ В АУДИО МЕНЕДЖЕР ---
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.InitializeUIReferences(volumeSlider, muteButton, muteButtonImage);
            // AudioManager теперь сам загрузит и применит свои настройки к этим UI элементам
        }
        else
        {
            Debug.LogError("[MainMenuController] AudioManager.Instance is null. Cannot initialize UI references for audio.");
        }

        // Перепривязываем слушателей MainMenuController
        RefreshSettingsListeners();
    }

    // Нажата кнопка "Об игре"
    public void OnAboutClicked()
    {
        ShowPanel(aboutPanel);
    }

    // Кнопка "Назад" внутри SettingsPanel и AboutPanel
    public void OnBackToMainMenu()
    {
        ShowPanel(mainPanel);
    }

    // Нажата кнопка "Выход" — показывает диалог подтверждения
    public void OnExitClicked()
    {
        // Скрываем все панели кроме панели подтверждения
        mainPanel.SetActive(false);
        settingsPanel.SetActive(false);
        aboutPanel.SetActive(false);
        levelSelectPanel.SetActive(false);
        exitConfirmationPanel.SetActive(true);
    }

    // Подтвердить выход
    public void OnConfirmExit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // Отменить выход — вернуться в главное меню
    public void OnCancelExit()
    {
        ShowPanel(mainPanel);
    }

    /// <summary>
    /// Этот метод переинициализирует слушателей событий для всех интерактивных элементов на панели настроек.
    /// Это необходимо, чтобы кнопки и слайдеры продолжали работать после повторной активации сцены.
    /// </summary>
    private void RefreshSettingsListeners()
    {
        Debug.Log("[MainMenuController] Refreshing Settings UI Listeners.");

        // --- Кнопка "Сбросить прогресс" ---
        if (resetButton != null)
        {
            resetButton.onClick.RemoveAllListeners(); // УДАЛЯЕМ ВСЕ ПРЕДЫДУЩИЕ СЛУШАТЕЛИ
            resetButton.onClick.AddListener(OnResetProgressClicked); // НАЗНАЧАЕМ НОВЫЙ СЛУШАТЕЛЬ
            Debug.Log("[MainMenuController] ResetButton listeners refreshed.");
        }
        else
        {
            Debug.LogWarning("[MainMenuController] ResetButton not assigned in Inspector!");
        }

        // --- Слайдер громкости (для вызова AudioManager) ---
        if (volumeSlider != null)
        {
            // Сами слушатели для слайдера теперь добавляются в AudioManager.InitializeUIReferences.
            // Здесь мы просто убедимся, что слайдер есть.
            Debug.Log("[MainMenuController] VolumeSlider reference available.");
        }
        else
        {
            Debug.LogWarning("[MainMenuController] VolumeSlider not assigned in Inspector!");
        }

        // --- Кнопка Mute (для вызова AudioManager) ---
        if (muteButton != null)
        {
            // Сами слушатели для кнопки Mute теперь добавляются в AudioManager.InitializeUIReferences.
            // Здесь мы просто убедимся, что кнопка есть.
            Debug.Log("[MainMenuController] MuteButton reference available.");
        }
        else
        {
            Debug.LogWarning("[MainMenuController] MuteButton not assigned in Inspector!");
        }
    }

    /// <summary>
    /// Вызывается при нажатии кнопки "Сбросить прогресс".
    /// </summary>
    public void OnResetProgressClicked()
    {
        Debug.Log("[MainMenuController] Reset Progress button clicked. Calling LevelManager.ResetProgress().");
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.ResetProgress();
            // После сброса прогресса, кнопки уровней в меню должны обновиться
            // LevelManager.Instance.UpdateLevelButtonsUI() вызывается внутри ResetProgress(), что хорошо.
        }
        else
        {
            Debug.LogError("[MainMenuController] LevelManager.Instance is null. Cannot reset progress.");
        }
    }

    /// <summary>
    /// Вызывается при изменении значения слайдера громкости.
    /// (Этот метод теперь может быть удален, т.к. AudioManager сам подписывается на событие слайдера)
    /// </summary>
    public void OnVolumeSliderChanged(float value)
    {
        // ЭТОТ МЕТОД БОЛЬШЕ НЕ НУЖЕН В MainMenuController, т.к. AudioManager сам подписывается
        // но оставим его пустым на случай, если где-то есть старая привязка.
        // В идеале, убедитесь, что в инспекторе нет OnClick() привязок к этому методу.
    }

    /// <summary>
    /// Вызывается при нажатии кнопки Mute/Unmute.
    /// (Этот метод теперь может быть удален, т.к. AudioManager сам подписывается на событие кнопки)
    /// </summary>
    public void OnMuteButtonClicked()
    {
        // ЭТОТ МЕТОД БОЛЬШЕ НЕ НУЖЕН В MainMenuController, т.к. AudioManager сам подписывается
        // но оставим его пустым на случай, если где-то есть старая привязка.
        // В идеале, убедитесь, что в инспекторе нет OnClick() привязок к этому методу.
    }
}
