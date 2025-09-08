using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
using System.Linq;

public class LevelManager : MonoBehaviour
{
    // --- SINGLETON ---
    public static LevelManager Instance { get; private set; }

    // --- SCENE & LEVEL CONFIGURATION ---
    [Header("Scene & Level Configuration")]
    [Tooltip("Индекс сцены главного меню в Build Settings. Обычно 0.")]
    public int MainMenuBuildIndex = 0;

    [Tooltip("Индекс первой ИГРОВОЙ сцены в Build Settings. Уровни должны идти подряд после нее.")]
    public int FirstLevelBuildIndex = 1;

    [Tooltip("Общее количество игровых уровней. Используется для определения последнего уровня и UI кнопок.")]
    public int TotalGameLevels = 4; // Установите фактическое количество ваших уровней

    // --- PROGRESS MANAGEMENT ---
    private const string LastCompletedLevelKey = "LastCompletedLevel";
    public int LastCompletedLevel { get; private set; }

    // --- UI SPRITES & TAG ---
    [Header("UI Sprites & Tag")]
    [Tooltip("Спрайт для заблокированных (недоступных) уровней.")]
    public Sprite lockedSprite;
    [Tooltip("Спрайт для разблокированных, но не пройденных уровней.")]
    public Sprite unlockedSprite;
    [Tooltip("Спрайт для пройденных уровней.")]
    public Sprite completedSprite;

    [Tooltip("Тэг, который используется для всех кнопок уровней в MainMenu. Убедитесь, что все кнопки уровней имеют этот тэг.")]
    public string levelButtonTag = "LevelButton";

    // --- INTERNAL UI BUTTON CACHING LISTS ---
    private List<Button> currentLevelButtons = new List<Button>();
    private List<TextMeshProUGUI> cachedLevelButtonTexts = new List<TextMeshProUGUI>();
    private List<Image> cachedLevelButtonImages = new List<Image>();


    // --- UNITY LIFECYCLE METHODS ---
    private void Awake()
    {
        Debug.Log("[LevelManager] Awake called.");
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("[LevelManager] Instance set and DontDestroyOnLoad called for: " + gameObject.name);
        }
        else
        {
            Debug.LogWarning("[LevelManager] Duplicate instance found. Destroying: " + gameObject.name + ". Existing: " + Instance.gameObject.name);
            Destroy(gameObject);
            return;
        }

        LoadProgress(); // Load progress on game start
    }

    private void OnEnable()
    {
        Debug.Log("[LevelManager] OnEnable called. Subscribing to sceneLoaded event.");
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        Debug.Log("[LevelManager] OnDisable called. Unsubscribing from sceneLoaded event.");
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log($"[LevelManager] OnSceneLoaded: Scene '{scene.name}' (Index: {scene.buildIndex}) loaded.");
        if (scene.buildIndex == MainMenuBuildIndex)
        {
            Debug.Log("[LevelManager] MainMenu scene loaded. Attempting to update UI.");
            FindAndCacheLevelButtons();
            UpdateLevelButtonsUI();
            Debug.Log("[LevelManager] UpdateLevelButtonsUI called after MainMenu load completes.");
        }
        // Important: if the game was paused (Time.timeScale = 0f),
        // restore normal time flow when a new scene is loaded.
        Time.timeScale = 1f;
    }

    // --- SCENE AND LEVEL NUMBER MANAGEMENT METHODS ---

    /// <summary>
    /// Loads a scene by its build index.
    /// </summary>
    /// <param name="sceneIndex">The build index of the scene to load.</param>
    public void LoadSceneByIndex(int sceneIndex)
    {
        if (sceneIndex >= 0 && sceneIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(sceneIndex);
            Debug.Log($"[LevelManager] Loading scene with index: {sceneIndex} ({SceneManager.GetSceneByBuildIndex(sceneIndex).name})");
        }
        else
        {
            Debug.LogError($"[LevelManager] Attempted to load invalid scene index: {sceneIndex}. " +
                           $"Please check File -> Build Settings... (max index: {SceneManager.sceneCountInBuildSettings - 1}).");
        }
    }

    /// <summary>
    /// Loads the main menu scene.
    /// </summary>
    public void LoadMainMenu()
    {
        // Перед загрузкой Главного Меню, если мы были на игровом уровне,
        // сохраняем его как пройденный (если он был последним)
        //int currentSceneBuildIndex = SceneManager.GetActiveScene().buildIndex;
        //if (currentSceneBuildIndex >= FirstLevelBuildIndex && currentSceneBuildIndex < FirstLevelBuildIndex + TotalGameLevels)
        //{
        //    int currentLevelNumber = GetCurrentLevelNumberForDisplay();
        //    if (currentLevelNumber > 0) // Убедимся, что это реальный игровой уровень
        //    {
        //        Debug.Log($"[LevelManager] Before returning to MainMenu, marking current level {currentLevelNumber} as completed.");
        //        SaveProgress(currentLevelNumber);
        //    }
        //}

        LoadSceneByIndex(MainMenuBuildIndex);
        Debug.Log("[LevelManager] Loading Main Menu.");
    }

    /// <summary>
    /// Loads the next level in sequence.
    /// If the current level is the last one, it returns to the main menu or ends the game.
    /// </summary>
    public void LoadNextLevel()
    {
        int currentSceneBuildIndex = SceneManager.GetActiveScene().buildIndex;

        // Если текущая сцена - главное меню, то загружаем первый игровой уровень
        if (currentSceneBuildIndex == MainMenuBuildIndex)
        {
            LoadSceneByIndex(FirstLevelBuildIndex);
            Debug.Log("[LevelManager] Loading the first game level.");
            return;
        }

        // Вычисляем индекс следующего уровня
        int nextLevelBuildIndex = currentSceneBuildIndex + 1;

        // Получаем номер текущего уровня перед его завершением, чтобы сохранить прогресс
        int currentLevelNumber = GetCurrentLevelNumberForDisplay();
        if (currentLevelNumber > 0) // Убедимся, что это реальный игровой уровень
        {
            Debug.Log($"[LevelManager] Current level {currentLevelNumber} completed. Saving progress.");
            SaveProgress(currentLevelNumber); // Сохраняем прогресс текущего уровня
        }


        // Проверяем, не вышли ли мы за пределы игровых уровней
        // Последний игровой уровень будет иметь индекс (FirstLevelBuildIndex + TotalGameLevels - 1)
        if (nextLevelBuildIndex < FirstLevelBuildIndex + TotalGameLevels)
        {
            LoadSceneByIndex(nextLevelBuildIndex);
            Debug.Log($"[LevelManager] Loading next level: {nextLevelBuildIndex}");
        }
        else
        {
            Debug.Log("[LevelManager] All game levels completed! Returning to Main Menu.");
            LoadMainMenu(); // После завершения всех уровней, возвращаемся в главное меню (которое также сохранит прогресс)
        }
    }

    /// <summary>
    /// Reloads the current level.
    /// </summary>
    public void ReloadCurrentLevel()
    {
        int currentSceneBuildIndex = SceneManager.GetActiveScene().buildIndex;
        LoadSceneByIndex(currentSceneBuildIndex);
        Debug.Log($"[LevelManager] Reloading current level: {currentSceneBuildIndex}");
    }

    /// <summary>
    /// Returns the current game level number for UI display.
    /// Accounts for levels starting after the Main Menu in Build Settings.
    /// </summary>
    /// <returns>The current level number (starting from 1 for FirstLevelBuildIndex). Returns 0 for the main menu, or -1 for unknown scene types.</returns>
    public int GetCurrentLevelNumberForDisplay()
    {
        int currentBuildIndex = SceneManager.GetActiveScene().buildIndex;

        if (currentBuildIndex >= FirstLevelBuildIndex && currentBuildIndex < FirstLevelBuildIndex + TotalGameLevels)
        {
            return currentBuildIndex - FirstLevelBuildIndex + 1;
        }
        else if (currentBuildIndex == MainMenuBuildIndex)
        {
            return 0; // Represents the main menu
        }
        return -1; // Unknown scene type or scene outside game level range
    }

    // --- PROGRESS MANAGEMENT (YOUR EXISTING METHODS) ---

    private void LoadProgress()
    {
        LastCompletedLevel = PlayerPrefs.GetInt(LastCompletedLevelKey, 0);
        Debug.Log($"[LevelManager] Loaded progress: LastCompletedLevel = {LastCompletedLevel}");
    }

    private void SaveProgress(int levelIndex)
    {
        Debug.Log($"[LevelManager] SaveProgress called for level {levelIndex}. Current LastCompletedLevel: {LastCompletedLevel}");
        if (levelIndex > LastCompletedLevel)
        {
            LastCompletedLevel = levelIndex;
            PlayerPrefs.SetInt(LastCompletedLevelKey, LastCompletedLevel);
            PlayerPrefs.Save();
            Debug.Log($"[LevelManager] Progress updated and saved: LastCompletedLevel = {LastCompletedLevel}");
        }
        else
        {
            Debug.Log($"[LevelManager] Level {levelIndex} is not higher than current LastCompletedLevel ({LastCompletedLevel}). No save needed.");
        }
        UpdateLevelButtonsUI(); // Обновляем UI после сохранения прогресса
    }

    // --- THE LoadLevel METHOD (FIXED) ---
    // This method is called by level selection buttons in the Main Menu
    public void LoadLevel(int levelNumber)
    {
        Debug.Log($"[LevelManager] LoadLevel({levelNumber}) called. Current LastCompletedLevel: {LastCompletedLevel}");

        // Use FirstLevelBuildIndex and TotalGameLevels
        int sceneIndex = FirstLevelBuildIndex + (levelNumber - 1);
        bool isLevelLoadable = (levelNumber <= LastCompletedLevel) || (levelNumber == LastCompletedLevel + 1);

        if (isLevelLoadable || Application.isEditor) // Allow loading any level in editor
        {
            Debug.Log($"[LevelManager] Level {levelNumber}: isLevelLoadable = {isLevelLoadable}, Application.isEditor = {Application.isEditor}. Attempting scene load.");
            if (sceneIndex >= FirstLevelBuildIndex && sceneIndex < FirstLevelBuildIndex + TotalGameLevels)
            {
                Debug.Log($"[LevelManager] Valid scene index {sceneIndex} for Level {levelNumber}. Loading scene...");
                SceneManager.LoadScene(sceneIndex);
            }
            else
            {
                Debug.LogError($"[LevelManager] ERROR: Calculated scene index {sceneIndex} for level {levelNumber} is OUT OF RANGE! " +
                                 $"Expected range: {FirstLevelBuildIndex} to {FirstLevelBuildIndex + TotalGameLevels - 1}. " +
                                 "Please check Build Settings (File -> Build Settings...) and 'TotalGameLevels' in LevelManager Inspector.");
            }
        }
        else
        {
            Debug.LogWarning($"[LevelManager] Level {levelNumber} is locked! Cannot load. LastCompletedLevel: {LastCompletedLevel}.");
        }
    }

    // --- UI BUTTON CACHING (YOUR EXISTING METHOD) ---
    private void FindAndCacheLevelButtons()
    {
        Debug.Log("[LevelManager] FindAndCacheLevelButtons called. Searching for buttons with tag: " + levelButtonTag);
        currentLevelButtons.Clear();
        cachedLevelButtonTexts.Clear();
        cachedLevelButtonImages.Clear();

        GameObject[] buttonObjects = GameObject.FindGameObjectsWithTag(levelButtonTag);

        if (buttonObjects == null || buttonObjects.Length == 0)
        {
            Debug.LogWarning($"[LevelManager] No GameObjects found with tag '{levelButtonTag}' in the current scene! Skipping button caching.");
            return;
        }

        List<GameObject> sortedButtonObjects = buttonObjects.OrderBy(go => go.name).ToList();
        Debug.Log($"[LevelManager] Found {sortedButtonObjects.Count} GameObjects with tag '{levelButtonTag}'. Sorting by name...");

        foreach (GameObject go in sortedButtonObjects)
        {
            Button button = go.GetComponent<Button>();
            if (button != null)
            {
                currentLevelButtons.Add(button);
                Debug.Log($"[LevelManager] Successfully found and added button: {button.name}");

                Image buttonImage = button.GetComponent<Image>();
                if (buttonImage != null)
                {
                    cachedLevelButtonImages.Add(buttonImage);
                }
                else
                {
                    Debug.LogWarning($"Button '{button.name}' is missing an Image component! Skipping image caching for this button.", button);
                    cachedLevelButtonImages.Add(null);
                }

                TextMeshProUGUI buttonText = button.GetComponentInChildren<TextMeshProUGUI>();
                if (buttonText != null)
                {
                    cachedLevelButtonTexts.Add(buttonText);
                }
                else
                {
                    Debug.LogWarning($"Button '{button.name}' is missing a Text (TMP) child or TextMeshProUGUI component! Skipping text caching for this button.", button);
                    cachedLevelButtonTexts.Add(null);
                }
            }
            else
            {
                Debug.LogWarning($"[LevelManager] GameObject '{go.name}' has tag '{levelButtonTag}' but no Button component. Skipping.", go);
            }
        }
        Debug.Log($"[LevelManager] Caching complete. Cached {currentLevelButtons.Count} actual buttons, {cachedLevelButtonImages.Count} images and {cachedLevelButtonTexts.Count} texts.");
    }

    // --- UI UPDATE (YOUR EXISTING METHOD) ---
    public void UpdateLevelButtonsUI()
    {
        Debug.Log($"[LevelManager] UpdateLevelButtonsUI called. Current LastCompletedLevel: {LastCompletedLevel}");
        if (currentLevelButtons.Count == 0)
        {
            Debug.LogWarning("[LevelManager] 'currentLevelButtons' list is empty. Cannot update UI. Was FindAndCacheLevelButtons called?");
            return;
        }

        for (int i = 0; i < currentLevelButtons.Count; i++)
        {
            int levelNumber = i + 1; // Level number (1, 2, 3...)
            Button button = currentLevelButtons[i];

            Image buttonImage = (i < cachedLevelButtonImages.Count) ? cachedLevelButtonImages[i] : null;
            TextMeshProUGUI buttonText = (i < cachedLevelButtonTexts.Count) ? cachedLevelButtonTexts[i] : null;

            if (button == null)
            {
                Debug.LogWarning($"[LevelManager] Button reference at index {i} is null in 'currentLevelButtons' list. Skipping UI update for this index.");
                continue;
            }

            bool isUnlocked = (levelNumber <= LastCompletedLevel + 1);
            bool isCompleted = (levelNumber <= LastCompletedLevel);

            Debug.Log($"[LevelManager] Level {levelNumber} State: isUnlocked = {isUnlocked}, isCompleted = {isCompleted}");

            button.interactable = isUnlocked;

            if (buttonImage != null)
            {
                if (isUnlocked)
                {
                    if (isCompleted && completedSprite != null)
                    {
                        buttonImage.sprite = completedSprite;
                        Debug.Log($"[LevelManager] Level {levelNumber}: Set sprite to Completed.");
                    }
                    else if (unlockedSprite != null)
                    {
                        buttonImage.sprite = unlockedSprite;
                        Debug.Log($"[LevelManager] Level {levelNumber}: Set sprite to Unlocked.");
                    }
                    else
                    {
                        buttonImage.sprite = null;
                        Debug.Log($"[LevelManager] Level {levelNumber}: Unlocked, but no specific sprite. Set to null (missing sprite).");
                    }
                }
                else
                {
                    if (lockedSprite != null)
                    {
                        buttonImage.sprite = lockedSprite;
                        Debug.Log($"[LevelManager] Level {levelNumber}: Set sprite to Locked.");
                    }
                    else
                    {
                        buttonImage.sprite = null;
                        Debug.Log($"[LevelManager] Level {levelNumber}: Locked, but no specific sprite. Set to null (missing sprite).");
                    }
                }
                buttonImage.enabled = true;
            }
            else
            {
                Debug.LogWarning($"[LevelManager] Button Image component for Level {levelNumber} is null. Cannot set sprite.");
            }

            if (buttonText != null)
            {
                buttonText.enabled = isUnlocked;
                buttonText.text = $"{levelNumber}";
                Debug.Log($"[LevelManager] Level {levelNumber}: Text (TMP) enabled = {isUnlocked}, Text = '{buttonText.text}'");
            }
            else
            {
                Debug.LogWarning($"[LevelManager] Text (TMP) component for Level {levelNumber} is null. Cannot set text visibility.");
            }

            button.onClick.RemoveAllListeners();
            int tempLevelNum = levelNumber;
            button.onClick.AddListener(() => LoadLevel(tempLevelNum));
            Debug.Log($"[LevelManager] Level {levelNumber}: onClick listener re-added.");
        }
    }

    // --- RESET PROGRESS (YOUR EXISTING METHOD) ---
    public void ResetProgress()
    {
        Debug.Log("[LevelManager] ResetProgress called.");
        PlayerPrefs.DeleteKey(LastCompletedLevelKey);
        LastCompletedLevel = 0;
        PlayerPrefs.Save();
        Debug.Log($"[LevelManager] Progress has been reset. LastCompletedLevel is now: {LastCompletedLevel}");
        UpdateLevelButtonsUI(); // Обновляем UI после сброса прогресса
    }
}
