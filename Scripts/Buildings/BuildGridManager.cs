using UnityEngine;
using System.Collections.Generic;

[ExecuteAlways] // Для работы в редакторе
public class BuildGridManager : MonoBehaviour
{
    [Header("Grid Settings")]
    [SerializeField] private int _gridWidth = 14;
    [SerializeField] private int _gridHeight = 14;
    [SerializeField] private float _cellSize = 1.0f;
    [SerializeField] private float _gridHeightOffset = 0.01f; // Чтобы сетка была чуть выше поверхности

    [Header("Visualization")]
    [SerializeField] private bool _showGrid = true;
    [SerializeField] private Color _gridColor = Color.gray;
    [SerializeField] private Color _centerLineColor = Color.yellow;
    [SerializeField] private Material _gridLineMaterial;

    [Header("Occupation Data")]
    [SerializeField] private int[,] _gridOccupation;
    [SerializeField] private List<BuildingData> _buildings = new List<BuildingData>();

    private bool _isInitialized = false;

    public int GridWidth => _gridWidth;
    public int GridHeight => _gridHeight;
    public float CellSize => _cellSize;

    [System.Serializable]
    public class BuildingData
    {
        public int buildingId;
        public int gridX;
        public int gridY;
        public int width;
        public int height;
        public GameObject buildingObject;
    }

    private void Awake()
    {
        InitializeGrid();
    }

    private void InitializeGrid()
    {
        if (_isInitialized) return;

        // Создаем массив для хранения занятости
        _gridOccupation = new int[_gridWidth, _gridHeight];

        // Инициализируем все ячейки как свободные (0)
        for (int x = 0; x < _gridWidth; x++)
        {
            for (int y = 0; y < _gridHeight; y++)
            {
                _gridOccupation[x, y] = 0;
            }
        }

        Debug.Log($"Игровая сетка инициализирована: {_gridWidth}x{_gridHeight}, размер ячейки: {_cellSize}");
        _isInitialized = true;
    }

    // Преобразование координат сетки в мировые координаты
    public Vector3 GetWorldPosition(int gridX, int gridY, bool centerOfCell = true)
    {
        if (!_isInitialized) InitializeGrid();

        float offset = centerOfCell ? _cellSize * 0.5f : 0f;
        float x = transform.position.x + (gridX * _cellSize) + offset;
        float z = transform.position.z + (gridY * _cellSize) + offset;

        return new Vector3(x, transform.position.y + _gridHeightOffset, z);
    }

    // Преобразование мировых координат в координаты сетки
    public bool GetGridPosition(Vector3 worldPosition, out int gridX, out int gridY)
    {
        gridX = -1;
        gridY = -1;

        if (!_isInitialized) InitializeGrid();

        // Вычитаем позицию сетки
        Vector3 localPosition = worldPosition - transform.position;

        // Вычисляем координаты сетки
        gridX = Mathf.FloorToInt(localPosition.x / _cellSize);
        gridY = Mathf.FloorToInt(localPosition.z / _cellSize); // Unity Z = вперед/назад

        // Проверяем, находятся ли координаты в пределах сетки
        bool isValid = gridX >= 0 && gridX < _gridWidth && gridY >= 0 && gridY < _gridHeight;

        if (!isValid)
        {
            gridX = -1;
            gridY = -1;
        }

        return isValid;
    }

    // Проверка, свободна ли ячейка
    public bool IsCellEmpty(int gridX, int gridY)
    {
        if (!_isInitialized) InitializeGrid();

        if (!IsValidCell(gridX, gridY))
            return false;

        return _gridOccupation[gridX, gridY] == 0;
    }

    // Проверка, свободна ли область для здания
    public bool CanPlaceBuilding(int gridX, int gridY, int width, int height)
    {
        if (!_isInitialized) InitializeGrid();

        // Проверяем, чтобы здание помещалось в сетку
        if (gridX < 0 || gridY < 0 ||
            gridX + width > _gridWidth || gridY + height > _gridHeight)
        {
            Debug.LogWarning($"Здание не помещается в сетку: X={gridX}, Y={gridY}, W={width}, H={height}");
            return false;
        }

        // Проверяем все ячейки области
        for (int x = gridX; x < gridX + width; x++)
        {
            for (int y = gridY; y < gridY + height; y++)
            {
                if (!IsCellEmpty(x, y))
                {
                    Debug.Log($"Ячейка занята: X={x}, Y={y}");
                    return false;
                }
            }
        }

        return true;
    }

    // Размещение здания
    public bool PlaceBuilding(int gridX, int gridY, int width, int height, int buildingId, GameObject buildingPrefab = null)
    {
        if (!_isInitialized) InitializeGrid();

        if (!CanPlaceBuilding(gridX, gridY, width, height))
            return false;

        // Помечаем ячейки как занятые
        for (int x = gridX; x < gridX + width; x++)
        {
            for (int y = gridY; y < gridY + height; y++)
            {
                _gridOccupation[x, y] = buildingId;
            }
        }

        var buildingData = new BuildingData
        {
            buildingId = buildingId,
            gridX = gridX,
            gridY = gridY,
            width = width,
            height = height,
            buildingObject = null // Не создаем здесь объект!
        };

        _buildings.Add(buildingData);

        Debug.Log($"Ячейки заняты зданием ID={buildingId} на [{gridX},{gridY}], размер {width}x{height}");
        return true;
    }

    // Удаление здания
    public bool RemoveBuilding(int buildingId)
    {
        var building = _buildings.Find(b => b.buildingId == buildingId);
        if (building == null) return false;

        // Освобождаем ячейки
        for (int x = building.gridX; x < building.gridX + building.width; x++)
        {
            for (int y = building.gridY; y < building.gridY + building.height; y++)
            {
                if (IsValidCell(x, y))
                {
                    _gridOccupation[x, y] = 0;
                }
            }
        }

        // Удаляем объект
        if (building.buildingObject != null)
        {
            Destroy(building.buildingObject);
        }

        _buildings.Remove(building);
        Debug.Log($"Здание удалено: ID={buildingId}");

        return true;
    }

    // Получение здания по ID
    public BuildingData GetBuilding(int buildingId)
    {
        return _buildings.Find(b => b.buildingId == buildingId);
    }

    // Проверка валидности ячейки
    private bool IsValidCell(int gridX, int gridY)
    {
        return gridX >= 0 && gridX < _gridWidth && gridY >= 0 && gridY < _gridHeight;
    }

    // Получение информации о сетке
    public string GetGridInfo()
    {
        if (!_isInitialized) InitializeGrid();

        int freeCells = 0;
        int occupiedCells = 0;

        for (int x = 0; x < _gridWidth; x++)
        {
            for (int y = 0; y < _gridHeight; y++)
            {
                if (_gridOccupation[x, y] == 0)
                    freeCells++;
                else
                    occupiedCells++;
            }
        }

        return $"Сетка: {_gridWidth}x{_gridHeight}, " +
               $"Свободно: {freeCells}, Занято: {occupiedCells}, " +
               $"Зданий: {_buildings.Count}";
    }

    // Визуализация сетки в редакторе
    private void OnDrawGizmos()
    {
        if (!_showGrid) return;

        Gizmos.color = _gridColor;
        Vector3 startPos = transform.position;
        startPos.y += _gridHeightOffset;

        // Вертикальные линии
        for (int x = 0; x <= _gridWidth; x++)
        {
            Vector3 lineStart = startPos + new Vector3(x * _cellSize, 0, 0);
            Vector3 lineEnd = lineStart + new Vector3(0, 0, _gridHeight * _cellSize);
            Gizmos.DrawLine(lineStart, lineEnd);
        }

        // Горизонтальные линии
        for (int y = 0; y <= _gridHeight; y++)
        {
            Vector3 lineStart = startPos + new Vector3(0, 0, y * _cellSize);
            Vector3 lineEnd = lineStart + new Vector3(_gridWidth * _cellSize, 0, 0);
            Gizmos.DrawLine(lineStart, lineEnd);
        }

        // Центральные линии (если сетка имеет четные размеры)
        if (_gridWidth % 2 == 0 || _gridHeight % 2 == 0)
        {
            Gizmos.color = _centerLineColor;

            // Вертикальная центральная линия
            if (_gridWidth % 2 == 0)
            {
                float centerX = (_gridWidth / 2) * _cellSize;
                Vector3 lineStart = startPos + new Vector3(centerX, 0, 0);
                Vector3 lineEnd = lineStart + new Vector3(0, 0, _gridHeight * _cellSize);
                Gizmos.DrawLine(lineStart, lineEnd);
            }

            // Горизонтальная центральная линия
            if (_gridHeight % 2 == 0)
            {
                float centerY = (_gridHeight / 2) * _cellSize;
                Vector3 lineStart = startPos + new Vector3(0, 0, centerY);
                Vector3 lineEnd = lineStart + new Vector3(_gridWidth * _cellSize, 0, 0);
                Gizmos.DrawLine(lineStart, lineEnd);
            }
        }

        // Отображение занятых ячеек
        if (_gridOccupation != null && _gridOccupation.Length == _gridWidth * _gridHeight)
        {
            Gizmos.color = new Color(1, 0, 0, 0.3f);
            for (int x = 0; x < _gridWidth; x++)
            {
                for (int y = 0; y < _gridHeight; y++)
                {
                    if (_gridOccupation[x, y] != 0)
                    {
                        Vector3 cellCenter = startPos + new Vector3(
                            x * _cellSize + _cellSize * 0.5f,
                            0,
                            y * _cellSize + _cellSize * 0.5f
                        );
                        Gizmos.DrawCube(cellCenter, new Vector3(_cellSize * 0.9f, 0.1f, _cellSize * 0.9f));
                    }
                }
            }
        }
    }

    // Визуализация сетки в игре (GL Lines)
    private void OnRenderObject()
    {
        if (!_showGrid || _gridLineMaterial == null) return;

        _gridLineMaterial.SetPass(0);

        GL.PushMatrix();
        GL.MultMatrix(transform.localToWorldMatrix);
        GL.Begin(GL.LINES);

        GL.Color(_gridColor);

        // Вертикальные линии
        for (int x = 0; x <= _gridWidth; x++)
        {
            Vector3 lineStart = new Vector3(x * _cellSize, _gridHeightOffset, 0);
            Vector3 lineEnd = new Vector3(x * _cellSize, _gridHeightOffset, _gridHeight * _cellSize);

            GL.Vertex(lineStart);
            GL.Vertex(lineEnd);
        }

        // Горизонтальные линии
        for (int y = 0; y <= _gridHeight; y++)
        {
            Vector3 lineStart = new Vector3(0, _gridHeightOffset, y * _cellSize);
            Vector3 lineEnd = new Vector3(_gridWidth * _cellSize, _gridHeightOffset, y * _cellSize);

            GL.Vertex(lineStart);
            GL.Vertex(lineEnd);
        }

        GL.End();
        GL.PopMatrix();
    }
    public bool IsAreaBuildable(int gridX, int gridY, int sizeX, int sizeY)
    {
        if (!_isInitialized) InitializeGrid();

        // Проверка границ сетки
        if (gridX < 0 || gridY < 0 ||
            gridX + sizeX > _gridWidth ||
            gridY + sizeY > _gridHeight)
        {
            Debug.Log($"Область выходит за границы сетки: X={gridX}, Y={gridY}, W={sizeX}, H={sizeY}");
            return false;
        }

        // Проверка занятости ячеек
        for (int x = gridX; x < gridX + sizeX; x++)
        {
            for (int y = gridY; y < gridY + sizeY; y++)
            {
                if (!IsValidCell(x, y) || _gridOccupation[x, y] != 0)
                {
                    Debug.Log($"Ячейка [{x},{y}] занята: {_gridOccupation[x, y]}");
                    return false;
                }
            }
        }

        return true;
    }

    // Метод для подсветки области (для визуальной обратной связи)
    public void HighlightArea(int gridX, int gridY, int sizeX, int sizeY, Color color)
    {
        // Этот метод можно использовать для визуализации области
        // Например, в OnDrawGizmos или отдельном визуализаторе
#if UNITY_EDITOR
        Vector3 startPos = transform.position;
        startPos.y += _gridHeightOffset;

        Gizmos.color = color;

        for (int x = gridX; x < gridX + sizeX; x++)
        {
            for (int y = gridY; y < gridY + sizeY; y++)
            {
                Vector3 cellCenter = startPos + new Vector3(
                    x * _cellSize + _cellSize * 0.5f,
                    0.1f,
                    y * _cellSize + _cellSize * 0.5f
                );
                Gizmos.DrawCube(cellCenter, new Vector3(_cellSize * 0.9f, 0.05f, _cellSize * 0.9f));
            }
        }
#endif
    }

    // Получение информации об области
    public string GetAreaInfo(int gridX, int gridY, int sizeX, int sizeY)
    {
        int freeCells = 0;
        int occupiedCells = 0;

        for (int x = gridX; x < gridX + sizeX; x++)
        {
            for (int y = gridY; y < gridY + sizeY; y++)
            {
                if (IsValidCell(x, y))
                {
                    if (_gridOccupation[x, y] == 0)
                        freeCells++;
                    else
                        occupiedCells++;
                }
            }
        }

        return $"Область [{gridX},{gridY}] - [{gridX + sizeX - 1},{gridY + sizeY - 1}]: " +
               $"Свободно {freeCells}/{sizeX * sizeY}, Занято {occupiedCells}";
    }


#if UNITY_EDITOR
    [ContextMenu("Показать информацию о сетке")]
    private void DebugGridInfo()
    {
        Debug.Log(GetGridInfo());
    }

    [ContextMenu("Очистить сетку")]
    public void ClearGrid()
    {
        _gridOccupation = new int[_gridWidth, _gridHeight];
        _buildings.Clear();

        // Удаляем все дочерние объекты (здания)
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        Debug.Log("Сетка очищена");
    }

    [ContextMenu("Тест: Разместить тестовое здание")]
    private void TestPlaceBuilding()
    {
        // Размещаем здание в центре
        int centerX = _gridWidth / 2;
        int centerY = _gridHeight / 2;

        PlaceBuilding(centerX, centerY, 2, 2, 999, null);
        Debug.Log($"Тестовое здание размещено в центре [{centerX},{centerY}]");
    }
#endif
}