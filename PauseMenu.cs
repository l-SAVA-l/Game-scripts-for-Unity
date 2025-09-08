using UnityEngine;
using UnityEngine.UI; // Для работы с Button
using TMPro;        // Для работы с TextMeshPro
using UnityEngine.SceneManagement; // Для загрузки сцен

public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;         // Ссылка на PausePanel
    public Button continueButton;         // Кнопка "Продолжить"
    public Button exitButton;             // Кнопка "Выйти в меню"
    public TextMeshProUGUI levelNumberText; // Текстовое поле для номера уровня

    private bool isPaused = false;

    void Start()
    {
        // Убедимся, что панель изначально скрыта
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
        else
        {
            Debug.LogError("PausePanel не назначен в инспекторе PauseMenu!");
        }

        // Назначаем слушателей для кнопок
        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(ResumeGame);
        }
        else
        {
            Debug.LogError("ContinueButton не назначен в инспекторе PauseMenu!");
        }

        if (exitButton != null)
        {
            exitButton.onClick.RemoveAllListeners();
            exitButton.onClick.AddListener(ExitToMainMenu);
        }
        else
        {
            Debug.LogError("ExitButton не назначен в инспекторе PauseMenu!");
        }

        // Обновляем номер уровня при старте сцены
        UpdateLevelNumberDisplay();
    }

    void Update()
    {
        // Отслеживаем нажатие кнопки ESC
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void PauseGame()
    {
        isPaused = true;
        pausePanel.SetActive(true); // Показываем панель паузы
        Time.timeScale = 0f;        // Останавливаем время игры
        Debug.Log("Игра на паузе.");
    }

    public void ResumeGame()
    {
        isPaused = false;
        pausePanel.SetActive(false); // Скрываем панель паузы
        Time.timeScale = 1f;         // Возобновляем время игры
        Debug.Log("Игра возобновлена.");
    }

    // В методе ExitToMainMenu() в PauseMenu.cs:
    public void ExitToMainMenu()
    {
        ResumeGame(); // Сначала возобновляем время
        if (LevelManager.Instance != null)
        {
            // Используем LoadMainMenu из LevelManager
            LevelManager.Instance.LoadMainMenu();
        }
        else
        {
            Debug.LogError("LevelManager.Instance не найден! Не могу выйти в главное меню. Загружаю сцену с индексом 0.");
            SceneManager.LoadScene(0); // Запасной вариант
        }
        Debug.Log("Выход в главное меню.");
    }

    // В методе UpdateLevelNumberDisplay() в PauseMenu.cs:
    private void UpdateLevelNumberDisplay()
    {
        if (levelNumberText != null && LevelManager.Instance != null)
        {
            // Используем GetCurrentLevelNumberForDisplay из LevelManager
            int currentLevelNumber = LevelManager.Instance.GetCurrentLevelNumberForDisplay();
            if (currentLevelNumber > 0) // Если это игровой уровень
            {
                levelNumberText.text = $"Уровень {currentLevelNumber}";
            }
            else if (currentLevelNumber == 0) // Если это главное меню
            {
                levelNumberText.text = "Главное меню";
            }
            else // Для других неизвестных сцен
            {
                levelNumberText.text = "Уровень: N/A";
            }
        }
        else if (levelNumberText != null) // Если levelNumberText назначен, но LevelManager.Instance нет
        {
            levelNumberText.text = "Уровень (N/A)";
        }
        else
        {
            Debug.LogWarning("LevelNumberText или LevelManager.Instance не назначен/не найден в PauseMenu.");
        }
    }
    // Если ты перезапускаешь сцену, которая не является 0й,
    // убедись, что Time.timeScale снова 1.0f
    void OnDisable()
    {
        // Если объект с меню деактивируется (например, при загрузке новой сцены),
        // убедимся, что время не остается на 0.
        if (Time.timeScale == 0f)
        {
            Time.timeScale = 1f;
        }
    }
}