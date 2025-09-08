using UnityEngine;

[ExecuteAlways]
public class Tile : MonoBehaviour
{

    [field: SerializeField] public int X { get; private set; }
    [field: SerializeField] public int Y { get; private set; }

    [Header("Tile Properties (Manual Override)")]
    [Tooltip("Can units walk on this tile?")]
    [SerializeField] private bool _isWalkable = true;
    [Tooltip("Does this tile contain an obstacle?")]
    [SerializeField] private bool _hasObstacle = false;
    [Tooltip("Is this obstacle destructible (can be removed by player action)?")]
    [SerializeField] private bool _isDestructible = false;
    [Tooltip("Is this the goal tile for the current level?")]
    [SerializeField] private bool _isGoalTile = false;

    [field: SerializeField] public bool IsOccupied { get; private set; } = false;

    public bool IsWalkable
    {
        get => _isWalkable;
        set
        {
            _isWalkable = value;
            UpdateAppearance();
        }
    }

    public bool HasObstacle
    {
        get => _hasObstacle;
        set
        {
            _hasObstacle = value;
            if (_hasObstacle) IsWalkable = false;
            UpdateAppearance();
        }
    }

    public bool IsDestructible
    {
        get => _isDestructible;
        set
        {
            _isDestructible = value;
            if (_isDestructible) HasObstacle = true;
            UpdateAppearance();
        }
    }

    public bool IsGoalTile
    {
        get => _isGoalTile;
        set
        {
            _isGoalTile = value;
            UpdateAppearance();
        }
    }

    private GridManager _gridManager;
    private SpriteRenderer _spriteRenderer;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        if (_spriteRenderer == null && !Application.isPlaying)
        {
            _spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        }
    }

    public void Init(int x, int y, bool isWalkable, GridManager gridManagerRef)
    {
        X = x;
        Y = y;
        _gridManager = gridManagerRef;
        IsWalkable = isWalkable;
        UpdateAppearance();
    }

    // --- НОВЫЙ МЕТОД ДЛЯ УСТАНОВКИ ССЫЛКИ НА GRIDMANAGER ПРИ ЗАПУСКЕ ИГРЫ ---
    public void SetGridManagerReference(GridManager gridManagerRef)
    {
        _gridManager = gridManagerRef;
    }
    // ----------------------------------------------------------------------

    public void SetObstacle(bool hasObstacle)
    {
        HasObstacle = hasObstacle;
    }

    public void SetDestructible(bool isDestructible)
    {
        IsDestructible = isDestructible;
    }

    public void SetOccupied(bool occupied)
    {
        IsOccupied = occupied;
        UpdateAppearance();
    }

    public void DestroyObstacle()
    {
        if (HasObstacle && IsDestructible) // Убедимся, что это разрушаемое препятствие
        {
            HasObstacle = false;
            IsDestructible = false;
            IsWalkable = true; // Сделать плитку проходимой после разрушения
            UpdateAppearance();
            Debug.Log($"Obstacle at ({X},{Y}) destroyed!");
        }
    }

    private void UpdateAppearance()
    {
        if (_spriteRenderer == null) return;
        if (_gridManager == null) // Пока GridManager не инициализировался, используем дефолтный цвет
        {
            _spriteRenderer.color = Color.white;
            return;
        }

        Color targetColor = _gridManager.DefaultColor;

        if (IsGoalTile)
        {
            targetColor = _gridManager.GoalTileColor;
        }
        else if (HasObstacle)
        {
            if (IsDestructible)
            {
                targetColor = _gridManager.DestructibleObstacleColor;
            }
            else
            {
                targetColor = _gridManager.ObstacleColor; // Неразрушаемое препятствие
            }
        }
        else if (!IsWalkable)
        {
            targetColor = _gridManager.NonWalkableColor;
        }

        // IsOccupied перебивает все, кроме GoalTile (можно настроить приоритет)
        if (IsOccupied)
        {
            targetColor = _gridManager.OccupiedColor;
        }

        _spriteRenderer.color = targetColor;
    }

    public void HighlightTile(Color color)
    {
        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = color;
        }
    }

    public void ResetHighlight()
    {
        UpdateAppearance(); // Сбрасываем подсветку, возвращаясь к обычному состоянию
    }
}