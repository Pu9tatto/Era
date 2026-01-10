using UnityEngine;

[System.Serializable]
public class Building : MonoBehaviour
{
    [Header("Building Info")]
    [SerializeField] private string _buildingName = "Новое здание";
    [SerializeField] private int _sizeX = 1;
    [SerializeField] private int _sizeY = 1;
    [SerializeField] private Color _buildingColor = Color.white;
    [SerializeField] private int _buildingId = 0;

    [Header("Grid Position")]
    [SerializeField] private int _gridPosX = -1;
    [SerializeField] private int _gridPosY = -1;

    [Header("Resources")]
    [SerializeField] private int _foodCost = 0;
    [SerializeField] private int _woodCost = 0;
    [SerializeField] private int _stoneCost = 0;
    [SerializeField] private int _victoryPoints = 1;

    [Header("Visual")]
    [SerializeField] private MeshRenderer _mainRenderer;
    [SerializeField] private GameObject _selectionIndicator;

    // Свойства для доступа
    public string BuildingName => _buildingName;
    public int SizeX => _sizeX;
    public int SizeY => _sizeY;
    public Color BuildingColor => _buildingColor;
    public int GridPosX => _gridPosX;
    public int GridPosY => _gridPosY;
    public int BuildingId => _buildingId;
    public int FoodCost => _foodCost;
    public int WoodCost => _woodCost;
    public int StoneCost => _stoneCost;
    public int VictoryPoints => _victoryPoints;

    // Событие для обновления визуализации
    public System.Action<Building> OnBuildingUpdated;

    private void Start()
    {
        InitializeVisuals();
    }

    private void InitializeVisuals()
    {
        // Автоматически находим рендерер если не назначен
        if (_mainRenderer == null)
        {
            _mainRenderer = GetComponent<MeshRenderer>();
        }

        // Устанавливаем цвет здания
        if (_mainRenderer != null)
        {
            Material material = new Material(_mainRenderer.sharedMaterial);
            material.color = _buildingColor;
            _mainRenderer.material = material;
        }

        // Скрываем индикатор выбора если он есть
        if (_selectionIndicator != null)
        {
            _selectionIndicator.SetActive(false);
        }
    }

    // Установка позиции на сетке
    public void SetGridPosition(int gridX, int gridY)
    {
        _gridPosX = gridX;
        _gridPosY = gridY;

        Debug.Log($"Здание '{_buildingName}' установлено на позицию [{gridX},{gridY}]");

        OnBuildingUpdated?.Invoke(this);
    }

    // Обновление визуальной позиции в мире
    public void UpdateVisualPosition(Vector3 worldPosition)
    {
        transform.position = worldPosition;

        // Для зданий размером больше 1x1 нужно корректировать позицию
        if (_sizeX > 1 || _sizeY > 1)
        {
            Vector3 offset = new Vector3(
                (_sizeX) * 0.5f,
                0,
                (_sizeY) * 0.5f
            );
            transform.position += offset;
        }
    }

    // Получение мировых границ здания
    public Bounds GetWorldBounds(float cellSize = 1f)
    {
        Vector3 center = transform.position;
        Vector3 size = new Vector3(_sizeX * cellSize, 2f, _sizeY * cellSize);
        return new Bounds(center, size);
    }

    // Подсветка здания (при выборе или наведении)
    public void SetHighlighted(bool highlighted)
    {
        if (_selectionIndicator != null)
        {
            _selectionIndicator.SetActive(highlighted);
        }

        // Альтернативно можно менять цвет материала
        if (_mainRenderer != null)
        {
            Color highlightColor = highlighted ?
                Color.Lerp(_buildingColor, Color.white, 0.3f) : _buildingColor;

            _mainRenderer.material.color = highlightColor;
        }
    }

    // Проверка, находится ли точка внутри здания (в координатах сетки)
    public bool ContainsGridPosition(int gridX, int gridY)
    {
        if (_gridPosX < 0 || _gridPosY < 0) return false;

        return gridX >= _gridPosX && gridX < _gridPosX + _sizeX &&
               gridY >= _gridPosY && gridY < _gridPosY + _sizeY;
    }

    // Установка ID здания (используется BuildGridManager)
    public void SetBuildingId(int id)
    {
        _buildingId = id;
        gameObject.name = $"{_buildingName}_{id}";
    }

    // Получение стоимости строительства
    public (int food, int wood, int stone) GetCost()
    {
        return (_foodCost, _woodCost, _stoneCost);
    }

    // Получение информации о здании
    public string GetBuildingInfo()
    {
        return $"{_buildingName} (ID: {_buildingId})\n" +
               $"Размер: {_sizeX}x{_sizeY}\n" +
               $"Позиция: [{_gridPosX},{_gridPosY}]\n" +
               $"Стоимость: Еда={_foodCost}, Дерево={_woodCost}, Камень={_stoneCost}\n" +
               $"Победные очки: {_victoryPoints}";
    }

    // Для отладки в редакторе
    private void OnDrawGizmosSelected()
    {
        if (_sizeX <= 0 || _sizeY <= 0) return;

        Gizmos.color = new Color(_buildingColor.r, _buildingColor.g, _buildingColor.b, 0.3f);

        Vector3 size = new Vector3(_sizeX, 0.1f, _sizeY);
        Vector3 center = transform.position;

        // Корректировка центра для зданий > 1x1
        if (_sizeX > 1 || _sizeY > 1)
        {
            center = new Vector3(
                transform.position.x - ((_sizeX - 1) * 0.5f),
                transform.position.y,
                transform.position.z - ((_sizeY - 1) * 0.5f)
            );
        }

        Gizmos.DrawCube(center, size);
        Gizmos.DrawWireCube(center, size);
    }

#if UNITY_EDITOR
    [ContextMenu("Обновить визуализацию")]
    private void UpdateVisualsInEditor()
    {
        InitializeVisuals();
        Debug.Log($"Визуализация здания '{_buildingName}' обновлена");
    }

    [ContextMenu("Показать информацию о здании")]
    private void ShowBuildingInfo()
    {
        Debug.Log(GetBuildingInfo());
    }
#endif
}