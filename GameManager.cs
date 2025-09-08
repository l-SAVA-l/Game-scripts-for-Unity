using UnityEngine;
using UnityEngine.SceneManagement; // Для работы со сценами

public class GameManager : MonoBehaviour
{
    // Singleton-паттерн для легкого доступа к GameManager из любого места
    public static GameManager Instance { get; private set; }

    [Header("Level Management")]
    [Tooltip("Начальный индекс уровня, с которого начинается игра.")]
    [SerializeField] private int _startLevelIndex = 1;
    [Tooltip("Список имен сцен, которые являются уровнями в игре.")]
    [SerializeField] private string[] _levelScenes;

    private int _currentLevelIndex;

    private void Awake()
    {
        // Реализация Singleton: убедимся, что на сцене только один GameManager
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject); // Уничтожаем дубликат
        }
        else
        {
            Instance = this;
            // Делаем GameManager постоянным между сценами
            DontDestroyOnLoad(gameObject);
        }
    }

    private void Start()
    {
        // Инициализируем текущий уровень и загружаем его
        _currentLevelIndex = _startLevelIndex;
        LoadLevel(_currentLevelIndex);
    }

    /// <summary>
    /// Загружает указанный уровень по его индексу.
    /// </summary>
    /// <param name="levelIndex">Индекс уровня для загрузки.</param>
    public void LoadLevel(int levelIndex)
    {
        if (levelIndex < 0 || levelIndex >= _levelScenes.Length)
        {
            Debug.LogError($"Level index {levelIndex} is out of bounds. Total levels: {_levelScenes.Length}");
            // Здесь можно добавить логику для завершения игры или возврата в главное меню
            return;
        }

        _currentLevelIndex = levelIndex;
        // Загружаем сцену по имени
        SceneManager.LoadScene(_levelScenes[_currentLevelIndex]);
        Debug.Log($"Loading level: {_levelScenes[_currentLevelIndex]}");

        // Можно добавить задержку или эффекты перехода между сценами
        // Например, затемнение экрана
    }

    /// <summary>
    /// Вызывается, когда игрок успешно завершил текущий уровень.
    /// </summary>
    public void LevelCompleted()
    {
        Debug.Log($"Level {_levelScenes[_currentLevelIndex]} completed!");

        _currentLevelIndex++; // Переходим к следующему уровню

        if (_currentLevelIndex < _levelScenes.Length)
        {
            // Если есть следующий уровень, загружаем его
            LoadLevel(_currentLevelIndex);
        }
        else
        {
            // Все уровни пройдены
            Debug.Log("All levels completed! Game Finished!");
            // TODO: Добавить логику для экрана победы, возврата в главное меню и т.д.
            // Например: SceneManager.LoadScene("MainMenu");
        }
    }

    // --- Методы для потенциального управления паузой, сохранением и загрузкой ---
    public void PauseGame()
    {
        Time.timeScale = 0f;
        Debug.Log("Game Paused");
        // TODO: Показать UI паузы
    }

    public void ResumeGame()
    {
        Time.timeScale = 1f;
        Debug.Log("Game Resumed");
        // TODO: Скрыть UI паузы
    }

    // Дополнительные методы: SaveGame(), LoadGame() и т.д.
}