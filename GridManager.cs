using UnityEngine;
using System.Collections.Generic;

[ExecuteAlways] // Позволяет скрипту работать в редакторе
public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    [Header("Grid Dimensions")]
    [SerializeField] private int _width = 10;
    [SerializeField] private int _height = 10;

    [Header("Tile Visuals & Behavior")]
    [SerializeField] private GameObject _tilePrefab;

    [Tooltip("The Z-position for all generated tiles. Use a small negative value (e.g., -1) to place them above background.")]
    [SerializeField] private float _tileZPosition = -1f;

    [Tooltip("The visual scale of each tile. This defines its size and affects spacing.")]
    [SerializeField] private float _tileSizeVisualScale = 1f;

    [Tooltip("Additional spacing between tiles in Unity units. Creates a visual gap.")]
    [SerializeField] private float _cellPadding = 0f;

    // --- ЦВЕТА КЛЕТОК (будут видны в Инспекторе) ---
    [Tooltip("Default color for walkable tiles.")]
    [SerializeField] private Color _defaultColor = Color.white;
    [Tooltip("Color for non-walkable tiles (not obstacles).")]
    [SerializeField] private Color _nonWalkableColor = Color.grey;
    [Tooltip("Color for impassable obstacles.")]
    [SerializeField] private Color _obstacleColor = Color.red;
    [Tooltip("Color for destructible obstacles.")]
    [SerializeField] private Color _destructibleObstacleColor = Color.yellow;
    [Tooltip("Color for the goal tile.")]
    [SerializeField] private Color _goalTileColor = Color.green;
    [Tooltip("Color for tiles currently occupied by a unit.")]
    [SerializeField] private Color _occupiedColor = Color.blue;
    // --- ЦВЕТА ПОДСВЕТКИ ДЛЯ ИГРОКА ---
    [Tooltip("Highlight color for tiles the player can move to.")]
    [SerializeField] private Color _highlightMoveColor = Color.cyan;
    [Tooltip("Highlight color for destructible obstacles the player can destroy.")]
    [SerializeField] private Color _highlightDestructibleColor = Color.magenta;
    // ------------------------------------

    // Публичные свойства для доступа к параметрам GridManager
    public int Width => _width;
    public int Height => _height;
    public float TileSizeWithPadding => _tileSizeVisualScale + _cellPadding;
    public float TileSizeVisualScale => _tileSizeVisualScale;

    // Публичные свойства для всех цветов
    public Color DefaultColor => _defaultColor;
    public Color NonWalkableColor => _nonWalkableColor;
    public Color ObstacleColor => _obstacleColor;
    public Color DestructibleObstacleColor => _destructibleObstacleColor;
    public Color GoalTileColor => _goalTileColor;
    public Color OccupiedColor => _occupiedColor;
    public Color HighlightMoveColor => _highlightMoveColor;
    public Color HighlightDestructibleColor => _highlightDestructibleColor;

    // Массив для хранения всех тайлов сетки
    private Tile[,] _grid;
    // Родительский объект для всех тайлов
    private GameObject _tileParent;

    private void Awake()
    {
        // Singleton-паттерн: убеждаемся, что есть только один GridManager
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    private void Start()
    {
        // В режиме игры, если _grid не заполнен, собираем тайлы со сцены.
        // Это происходит после ручной генерации в редакторе.
        if (Application.isPlaying && _grid == null)
        {
            CollectTilesOnStart();
        }
        // Если ты хочешь, чтобы сетка генерировалась автоматически при запуске игры,
        // раскомментируй строку ниже, но тогда не нужна ручная генерация.
        // else if (Application.isPlaying && _grid == null) { GenerateGridInEditor(); }
    }

    /// <summary>
    /// Генерирует сетку тайлов. Вызывается ТОЛЬКО ИЗ КОНТЕКСТНОГО МЕНЮ В РЕДАКТОРЕ!
    /// </summary>
    [ContextMenu("Generate Grid")]
    public void GenerateGridInEditor()
    {
        if (_tilePrefab == null)
        {
            Debug.LogError("Tile Prefab is not assigned in GridManager. Cannot generate grid.");
            return;
        }

        ClearGridInEditor();

        if (_tileParent == null)
        {
            _tileParent = new GameObject("Tiles");
            _tileParent.transform.SetParent(transform);
            _tileParent.transform.localPosition = Vector3.zero;
        }

        _grid = new Tile[_width, _height];

        for (int y = 0; y < _height; y++)
        {
            for (int x = 0; x < _width; x++)
            {
                Vector3 worldPosition = new Vector3(x * TileSizeWithPadding, y * TileSizeWithPadding, _tileZPosition);

                GameObject tileGO = Instantiate(_tilePrefab, worldPosition, Quaternion.identity, _tileParent.transform);
                tileGO.name = $"Tile ({x},{y})";

                tileGO.transform.localScale = new Vector3(_tileSizeVisualScale, _tileSizeVisualScale, 1f);

                Tile tile = tileGO.GetComponent<Tile>();
                if (tile == null)
                {
                    tile = tileGO.AddComponent<Tile>();
                }

                // Инициализируем тайл. Здесь важно передать ссылку на этот GridManager.
                tile.Init(x, y, true, this);
                _grid[x, y] = tile;
            }
        }
        Debug.Log($"Grid generated with {_width}x{_height} tiles in Editor!");
    }

    /// <summary>
    /// Очищает сетку в редакторе. Вызывается ТОЛЬКО ИЗ КОНТЕКСТНОГО МЕНЮ В РЕДАКТОРЕ!
    /// </summary>
    [ContextMenu("Clear Grid")]
    public void ClearGridInEditor()
    {
        if (_tileParent != null)
        {
            DestroyImmediate(_tileParent);
            _tileParent = null;
        }
        _grid = null;
        Debug.Log("Grid cleared in Editor!");
    }

    
    /// <summary>
    /// Собирает все существующие на сцене объекты Tile и заполняет ими внутренний массив _grid.
    /// Вызывается при запуске игры, чтобы GridManager мог работать с плитами, настроенными вручную в редакторе.
    /// </summary>
    private void CollectTilesOnStart()
    {
        // Находим все объекты Tile на сцене
        Tile[] allTiles = FindObjectsOfType<Tile>();
        // --- НОВЫЙ ДЕБАГ-ЛОГ ---
        Debug.Log($"GridManager.CollectTilesOnStart(): Found {allTiles.Length} Tile objects on scene.");
        // -----------------------

        // Инициализируем _grid с нужными размерами
        if (_width == 0 || _height == 0)
        {
            Debug.LogError("Grid dimensions (Width/Height) are 0. Cannot collect tiles.");
            return;
        }
        _grid = new Tile[_width, _height];
        // --- НОВЫЙ ДЕБАГ-ЛОГ ---
        Debug.Log($"GridManager.CollectTilesOnStart(): Initialized _grid with dimensions {_width}x{_height}.");
        // -----------------------

        // Заполняем массив _grid найденными плитками
        foreach (Tile tile in allTiles)
        {
            // Убедимся, что плитка находится в пределах ожидаемых размеров сетки
            if (tile.X >= 0 && tile.X < _width && tile.Y >= 0 && tile.Y < _height)
            {
                _grid[tile.X, tile.Y] = tile;
                tile.SetGridManagerReference(this); // Это важно!
                tile.ResetHighlight(); // Обновим внешний вид на всякий случай
                                       // --- НОВЫЙ ДЕБАГ-ЛОГ ---
                Debug.Log($"GridManager.CollectTilesOnStart(): Placed Tile ({tile.X},{tile.Y}) into _grid array.");
                // -----------------------
            }
            else
            {
                Debug.LogWarning($"GridManager.CollectTilesOnStart(): Tile at ({tile.X},{tile.Y}) is outside grid dimensions ({_width}x{_height}). Ignoring this tile.");
            }
        }

        Debug.Log("Tiles collected and grid re-initialized from existing scene objects!");

        // Дополнительная проверка, если ты хочешь убедиться, что все ячейки заполнены
        int nullTiles = 0;
        for (int y = 0; y < _height; y++)
        {
            for (int x = 0; x < _width; x++)
            {
                if (_grid[x, y] == null)
                {
                    Debug.LogWarning($"Grid cell ({x},{y}) is EMPTY after collection. Missing a tile? This might cause problems!");
                    nullTiles++;
                }
            }
        }
        if (nullTiles == 0)
        {
            Debug.Log("SUCCESS: All grid cells are filled with Tile references after collection.");
        }
        else
        {
            Debug.LogError($"ERROR: {nullTiles} grid cells are NULL after collection. Grid is incomplete!");
        }
    }


    /// <summary>
    /// Возвращает объект Tile по заданным координатам.
    /// </summary>
    public Tile GetTileAtPosition(int x, int y)
    {
        if (_grid == null)
        {
            // Эта ошибка теперь менее вероятна, так как _grid будет заполнен в Start().
            Debug.LogError("Attempted to get tile from a null grid. Did CollectTilesOnStart() fail?");
            return null;
        }
        if (x >= 0 && x < _width && y >= 0 && y < _height)
        {
            return _grid[x, y];
        }
        return null;
    }

    // Этот метод не вызывается напрямую из PlayerUnit в текущей логике, но может быть полезен
    public bool IsWalkable(int x, int y)
    {
        Tile tile = GetTileAtPosition(x, y);
        return tile != null && tile.IsWalkable;
    }
}