using System.Collections; // Этот нужен для IEnumerator
using System.Collections.Generic; // Этот нужен для List<Tile>
using UnityEngine;

public class PlayerUnit : MonoBehaviour
{
    // Singleton для удобства доступа
    public static PlayerUnit Instance { get; private set; }

    [Header("Player Settings")]
    [Tooltip("Скорость перемещения игрока между клетками.")]
    [SerializeField] private float _moveSpeed = 5f;
    [Tooltip("Стартовая плитка для игрока. НАЗНАЧЬТЕ ВРУЧНУЮ В ИНСПЕКТОРЕ ПОСЛЕ ГЕНЕРАЦИИ СЕТКИ!")]
    [SerializeField] private Tile _startTile; // Ссылка на стартовую плитку, которую ты вручную назначишь
    
    [Header("Animation")]
    public Animator animator;
    // Текущие координаты игрока на сетке (обновляются при перемещении)
    public int CurrentX { get; private set; }
    public int CurrentY { get; private set; }

    // Ссылка на GridManager (будет найдена автоматически)
    private GridManager _gridManager;
    // Ссылка на SpriteRenderer игрока (для визуализации)
    private SpriteRenderer _spriteRenderer;
    // Список плиток, которые в данный момент подсвечены как доступные для действия
    private List<Tile> _highlightedTiles = new List<Tile>();

    // Флаг, чтобы предотвратить множественные действия во время анимации
    private bool _isMoving = false;

    // КЭШИРОВАННАЯ ССЫЛКА НА ГЛАВНУЮ КАМЕРУ (исправляет NullReferenceException)
    private Camera _mainCamera;


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }

        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        // Убедимся, что _gridManager инициализируется ПЕРЕД использованием
        _gridManager = GridManager.Instance;
        if (_gridManager == null)
        {
            Debug.LogError("GridManager not found in the scene at PlayerUnit.Start()! Script Execution Order problem or GridManager is missing/disabled.");
            enabled = false;
            return;
        }

        if (animator == null)
        {
            animator = GetComponent<Animator>();
            if (animator == null)
            {
                Debug.LogWarning("[PlayerUnit] Компонент Animator не найден на GameObject PlayerUnit. Анимации не будут проигрываться.");
            }
        }

        _mainCamera = Camera.main;
        if (_mainCamera == null)
        {
            Debug.LogError("Main Camera not found! Ensure your camera has the 'MainCamera' tag.");
            enabled = false;
            return;
        }

        if (_startTile == null)
        {
            Debug.LogError("Start Tile is not assigned for PlayerUnit! Please assign it in the Inspector.");
            enabled = false;
            return;
        }

        Debug.Log($"PlayerUnit.Start(): _startTile is set to Tile ({_startTile.X},{_startTile.Y}) in Inspector.");
        InitPlayerPosition(_startTile.X, _startTile.Y);
        Debug.Log($"PlayerUnit.Start(): After InitPlayerPosition, CurrentX={CurrentX}, CurrentY={CurrentY}.");

        if (animator != null)
        {
            animator.SetBool("IsRunning", false);
        }
    }

    private void Update()
    {
        {
            // Проверяем, находится ли игра на паузе.
            // Если да, выходим из Update(), чтобы не обрабатывать ввод и не двигаться.
            if (Time.timeScale == 0f)
            {
                if (animator != null)
                {
                    animator.SetBool("IsRunning", false);
                }
                return; // Выходим из Update()
            }

            // Например:
            HandleInput();
            // MoveLogic();
            if (animator != null)
            {
                animator.SetBool("IsRunning", _isMoving);
            }
        }
    }

    /// <summary>
    /// Инициализирует позицию игрока на указанных координатах сетки.
    /// </summary>
    public void InitPlayerPosition(int x, int y)
    {
        Debug.Log($"InitPlayerPosition called with x={x}, y={y}.");

        // Освобождаем предыдущую клетку (если игрок уже был где-то)
        // Используем GetTileAtPosition, так как это у тебя в скрипте.
        Tile previousTile = _gridManager.GetTileAtPosition(CurrentX, CurrentY);
        if (previousTile != null)
        {
            previousTile.SetOccupied(false); // Используем SetOccupied метод
            Debug.Log($"InitPlayerPosition: Previous tile ({previousTile.X},{previousTile.Y}) is set to not occupied.");
        }

        CurrentX = x;
        CurrentY = y;

        Debug.Log($"InitPlayerPosition: Player's new grid coordinates are ({CurrentX},{CurrentY}).");

        Tile currentTile = _gridManager.GetTileAtPosition(CurrentX, CurrentY);
        if (currentTile != null)
        {
            Debug.Log($"InitPlayerPosition: Found currentTile at ({currentTile.X},{currentTile.Y}) with world position {currentTile.transform.position}.");

            // Позиционируем игрока по центру визуальной плитки
            Vector3 playerInitialPosition = new Vector3(
                currentTile.transform.position.x, // ИСПОЛЬЗУЕМ currentTile (не targetTile)
                currentTile.transform.position.y, // ИСПОЛЬЗУЕМ currentTile (не targetTile)
                transform.position.z
            );
            transform.position = playerInitialPosition;
            currentTile.SetOccupied(true); // Используем SetOccupied метод
            Debug.Log($"InitPlayerPosition: Player's world position set to {transform.position}, scale set to {transform.localScale}. Tile ({CurrentX},{CurrentY}) set to occupied.");
        }
        else
        {
            Debug.LogError($"Failed to initialize player at ({x},{y}). Tile not found. Is grid generated in editor and _startTile correctly assigned? Or maybe GridManager didn't collect tiles correctly.");
            enabled = false;
        }
    }

    /// <summary>
    /// Обрабатывает ввод игрока (клики мышью).
    /// </summary>
    private void HandleInput()
    {
        if (Time.timeScale == 0f)
        {
            return;
        }
        // Пока игрок движется, игнорируем ввод
        if (_isMoving) return;

        if (Input.GetMouseButtonDown(0))
        {
            Vector3 mouseWorldPos = _mainCamera.ScreenToWorldPoint(Input.mousePosition);
            mouseWorldPos.z = transform.position.z;

            Debug.DrawRay(mouseWorldPos, Vector2.zero, Color.red, 1f);
            Debug.Log($"Raycasting from world position: {mouseWorldPos}");

            RaycastHit2D hit = Physics2D.Raycast(mouseWorldPos, Vector2.zero);

            if (hit.collider != null)
            {
                Debug.Log($"Clicked on: {hit.collider.gameObject.name}");

                if (hit.collider.GetComponent<PlayerUnit>() != null)
                {
                    Debug.Log("Hit PlayerUnit collider. Player clicked. Showing available moves.");
                    ShowAvailableMoves();
                }
                else if (hit.collider.GetComponent<Tile>() != null)
                {
                    Tile clickedTile = hit.collider.GetComponent<Tile>();
                    Debug.Log($"Hit Tile collider: {clickedTile.gameObject.name} at ({clickedTile.X},{clickedTile.Y})");

                    Debug.Log($"Clicked Tile ({clickedTile.X},{clickedTile.Y}). Checking if it's highlighted.");

                    if (_highlightedTiles.Contains(clickedTile))
                    {
                        Debug.Log($"Clicked Tile ({clickedTile.X},{clickedTile.Y}) IS in highlighted tiles. Attempting to move/act.");
                        Debug.Log($"Properties of clicked Tile ({clickedTile.X},{clickedTile.Y}): IsWalkable={clickedTile.IsWalkable}, IsOccupied={clickedTile.IsOccupied}, HasObstacle={clickedTile.HasObstacle}, IsDestructible={clickedTile.IsDestructible}.");

                        ResetHighlightedTiles();

                        if (clickedTile.IsWalkable && !clickedTile.IsOccupied)
                        {
                            Debug.Log($"Moving player to ({clickedTile.X},{clickedTile.Y})");
                            StartCoroutine(MovePlayerCoroutine(clickedTile.X, clickedTile.Y));
                        }
                        else if (clickedTile.HasObstacle && clickedTile.IsDestructible)
                        {
                            Debug.Log("[PlayerUnit] Condition met: HasObstacle and IsDestructible. Calling TriggerAttackAnimation."); // Этот лог
                            TriggerAttackAnimation();
                            clickedTile.DestroyObstacle();
                            Debug.Log("[PlayerUnit] DestroyObstacle called after TriggerAttackAnimation.");
                            Debug.Log($"Destroying obstacle at ({clickedTile.X},{clickedTile.Y})");
                            clickedTile.DestroyObstacle();
                        }
                        else
                        {
                            Debug.Log($"Action on tile ({clickedTile.X},{clickedTile.Y}). Not movable (IsWalkable={clickedTile.IsWalkable}, IsOccupied={clickedTile.IsOccupied}) or not a destructible obstacle (HasObstacle={clickedTile.HasObstacle}, IsDestructible={clickedTile.IsDestructible}).");
                        }
                    }
                    else
                    {
                        Debug.Log($"Clicked Tile ({clickedTile.X},{clickedTile.Y}) is NOT in highlighted tiles. Resetting highlights.");
                        ResetHighlightedTiles();
                    }
                }
                else
                {
                    Debug.Log($"Clicked on something else: {hit.collider.gameObject.name} (not player, not tile). Resetting highlights.");
                    ResetHighlightedTiles();
                }
            }
            else
            {
                Debug.Log("Clicked on empty space. Raycast hit nothing. Resetting highlights.");
                ResetHighlightedTiles();
            }
        }
    }

    /// <summary>
    /// Подсвечивает доступные для перемещения или разрушения клетки.
    /// </summary>
    private void ShowAvailableMoves()
    {
        ResetHighlightedTiles();

        Tile currentTile = _gridManager.GetTileAtPosition(CurrentX, CurrentY);
        if (currentTile == null)
        {
            Debug.LogError("Current player tile not found!");
            return;
        }

        Debug.Log($"Player at ({CurrentX},{CurrentY}). Checking neighbors...");

        (int dx, int dy)[] directions = { (0, 1), (0, -1), (1, 0), (-1, 0) };

        foreach (var dir in directions)
        {
            int checkX = CurrentX + dir.dx;
            int checkY = CurrentY + dir.dy;

            Tile neighborTile = _gridManager.GetTileAtPosition(checkX, checkY);

            if (neighborTile == null)
            {
                Debug.Log($"Neighbor tile at ({checkX},{checkY}) is NULL (likely out of grid bounds).");
                continue;
            }

            Debug.Log($"Checking Tile ({checkX},{checkY}): " +
                      $"IsWalkable={neighborTile.IsWalkable}, " +
                      $"IsOccupied={neighborTile.IsOccupied}, " +
                      $"HasObstacle={neighborTile.HasObstacle}, " +
                      $"IsDestructible={neighborTile.IsDestructible}");

            if (neighborTile.IsWalkable && !neighborTile.IsOccupied)
            {
                neighborTile.HighlightTile(_gridManager.HighlightMoveColor);
                _highlightedTiles.Add(neighborTile);
                Debug.Log($"SUCCESS: Highlighted for MOVE: ({checkX},{checkY})");
            }
            else if (neighborTile.HasObstacle && neighborTile.IsDestructible)
            {
                neighborTile.HighlightTile(_gridManager.HighlightDestructibleColor);
                _highlightedTiles.Add(neighborTile);
                Debug.Log($"SUCCESS: Highlighted for DESTROY: ({checkX},{checkY})");
            }
            else
            {
                Debug.Log($"Skipping Tile ({checkX},{checkY}): Conditions not met for highlight.");
            }
        }

        if (_highlightedTiles.Count == 0)
        {
            Debug.LogWarning("WARNING: No tiles were highlighted. Check neighbor tile properties in Inspector.");
        }
        else
        {
            Debug.Log($"Successfully highlighted {_highlightedTiles.Count} tiles.");
        }
    }

    /// <summary>
    /// Сбрасывает подсветку со всех ранее подсвеченных плиток.
    /// </summary>
    private void ResetHighlightedTiles()
    {
        foreach (Tile tile in _highlightedTiles)
        {
            if (tile != null) { tile.ResetHighlight(); }
        }
        _highlightedTiles.Clear();
    }

    /// <summary>
    /// Корутина для плавной анимации перемещения игрока.
    /// </summary>
    private IEnumerator MovePlayerCoroutine(int targetX, int targetY)
    {
        Debug.Log($"[MoveCoroutine] Starting MovePlayerCoroutine to target ({targetX},{targetY}).");
        _isMoving = true;

        // Освобождаем предыдущую клетку
        Tile oldTile = _gridManager.GetTileAtPosition(CurrentX, CurrentY);
        if (oldTile != null)
        {
            oldTile.SetOccupied(false); // Используем SetOccupied метод
            Debug.Log($"[MoveCoroutine] Previous tile ({oldTile.X},{oldTile.Y}) is now NOT occupied.");
        }
        else
        {
            Debug.LogWarning($"[MoveCoroutine] Current tile ({CurrentX},{CurrentY}) not found when trying to unoccupy.");
        }

        // Обновляем логические координаты игрока
        CurrentX = targetX;
        CurrentY = targetY;
        Debug.Log($"[MoveCoroutine] Player logical coordinates updated to ({CurrentX},{CurrentY}).");

        // Получаем целевую плитку (используем "newTile" для согласованности)
        Tile newTile = _gridManager.GetTileAtPosition(CurrentX, CurrentY);
        if (newTile == null)
        {
            Debug.LogError($"[MoveCoroutine] Target tile ({targetX},{targetY}) is NULL. Cannot move!");
            _isMoving = false;
            yield break;
        }

        newTile.SetOccupied(true); // Используем SetOccupied метод
        Debug.Log($"[MoveCoroutine] Target tile ({newTile.X},{newTile.Y}) is now OCCUPIED.");

        // Вычисляем целевую мировую позицию (центр визуальной плитки)
        Vector3 targetWorldPosition = new Vector3(
            newTile.transform.position.x, // ИСПОЛЬЗУЕМ newTile
            newTile.transform.position.y, // ИСПОЛЬЗУЕМ newTile
            transform.position.z
        );
        Debug.Log($"[MoveCoroutine] Calculated target world position: {targetWorldPosition}.");

        Vector3 startPosition = transform.position;
        float duration = 0.2f; // Длительность движения в секундах (можете настроить)
        float elapsedTime = 0f;

        Debug.Log($"[MoveCoroutine] Starting movement animation from {startPosition} to {targetWorldPosition} for duration {duration}s.");

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);

            transform.position = Vector3.Lerp(startPosition, targetWorldPosition, t);
            yield return null;
        }

        // Убедимся, что игрок точно на целевой позиции
        transform.position = targetWorldPosition;
        Debug.Log($"[MoveCoroutine] Player reached target position ({CurrentX},{CurrentY}) at world position {transform.position}.");

        _isMoving = false;
        Debug.Log($"[MoveCoroutine] MovePlayerCoroutine finished. _isMoving set to false.");

        // Если это целевая плитка, просто выводим сообщение (без смены уровня)
        if (newTile.IsGoalTile)
        {
            Debug.Log("Reached Goal Tile! Level Finished!");

            // Проверяем, существует ли LevelManager.Instance
            if (LevelManager.Instance != null)
            {
                // Загружаем следующий уровень или возвращаемся в меню
                LevelManager.Instance.LoadNextLevel();
            }
            else
            {
                Debug.LogError("LevelManager.Instance is null! Cannot load next level. Make sure LevelManager GameObject is in MainMenu and set to DontDestroyOnLoad.");
                // В качестве запасного варианта можно просто загрузить главное меню
                // SceneManager.LoadScene(0); // Замени 0 на индекс твоей сцены MainMenu
            }
        }
    }
    public void TriggerAttackAnimation()
    {
        Debug.Log("[PlayerUnit] TriggerAttackAnimation method ENTERED.");
        if (animator != null)
        {
            animator.SetTrigger("Attack"); // Activates the "Attack" trigger in the Animator Controller
            Debug.Log("[PlayerUnit] Triggered Attack animation.");
        }
        else
        {
            Debug.LogWarning("[PlayerUnit] Animator is null. Cannot trigger attack animation.");
        }
    }
}