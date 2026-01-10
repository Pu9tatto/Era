using UnityEngine;
using System.Collections.Generic;

public class BuildingManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BuildGridManager _gridManager;
    [SerializeField] private BuildingFactory _buildingFactory;

    [Header("Building List")]
    [SerializeField] private List<Building> _allBuildings = new List<Building>();

    [Header("Building Prefabs (назначаем вручную)")]
    [SerializeField] private GameObject _hutPrefab;
    [SerializeField] private GameObject _farmPrefab;
    [SerializeField] private GameObject _housePrefab;
    [SerializeField] private GameObject _towerPrefab;

    private int _nextBuildingId = 1000;
    private PlayerData _playerData;

    // События
    public System.Action<Building> OnBuildingPlaced;
    public System.Action<Building> OnBuildingRemoved;

    private void Start()
    {
        Initialize();
    }

    private void Initialize()
    {
        _playerData = PlayerData.Instance;

        if (_gridManager == null)
            _gridManager = FindFirstObjectByType<BuildGridManager>();

        if (_buildingFactory == null)
            _buildingFactory = GetComponent<BuildingFactory>();

        if (_playerData == null)
            _playerData = FindFirstObjectByType<DiceManager>()?.PlayerData;
    }

    // Размещение нового здания
    public Building PlaceBuilding(BuildingFactory.BuildingType type, int gridX, int gridY)
    {
        Debug.Log($"=== BuildingManager.PlaceBuilding ДЕТАЛЬНАЯ ОТЛАДКА ===");
        Debug.Log($"Тип: {type}, Позиция: [{gridX},{gridY}]");

        // 1. Проверяем GridManager
        if (_gridManager == null)
        {
            Debug.LogError("❌ _gridManager is null!");
            return null;
        }
        Debug.Log($"✅ GridManager найден: {_gridManager.name}");

        // 2. Проверяем BuildingFactory
        if (_buildingFactory == null)
        {
            Debug.LogError("❌ _buildingFactory is null!");
            return null;
        }
        Debug.Log($"✅ BuildingFactory найден: {_buildingFactory.name}");

        // 3. Пробуем получить префаб
        GameObject prefab = GetPrefabByType(type);
        Debug.Log($"Префаб получен: {prefab?.name ?? "NULL"}");

        if (prefab == null)
        {
            Debug.LogError("❌ Не удалось получить префаб!");
            return null;
        }

        // 4. Получаем компонент Building
        Building prefabBuilding = prefab.GetComponent<Building>();
        Debug.Log($"Компонент Building: {prefabBuilding?.BuildingName ?? "NULL"}");

        if (prefabBuilding == null)
        {
            Debug.LogError("❌ Префаб не содержит компонент Building!");
            return null;
        }

        // 5. Проверяем ресурсы
        bool canAfford = CanAffordBuilding(prefabBuilding);
        Debug.Log($"Ресурсы достаточно: {canAfford}");

        if (!canAfford)
        {
            Debug.LogWarning($"❌ Недостаточно ресурсов для {prefabBuilding.BuildingName}");
            return null;
        }

        // 6. Проверяем возможность размещения в сетке
        bool canPlace = _gridManager.CanPlaceBuilding(gridX, gridY, prefabBuilding.SizeX, prefabBuilding.SizeY);
        Debug.Log($"Можно разместить в сетке: {canPlace}");

        if (!canPlace)
        {
            Debug.LogWarning($"❌ Нельзя разместить здание на [{gridX},{gridY}]");
            return null;
        }

        // 7. Генерируем ID
        int buildingId = _nextBuildingId++;
        Debug.Log($"Сгенерирован ID: {buildingId}");

        // 8. Размечаем ячейки в сетке
        bool gridSuccess = _gridManager.PlaceBuilding(gridX, gridY,
            prefabBuilding.SizeX, prefabBuilding.SizeY, buildingId);
        Debug.Log($"Ячейки заняты в GridManager: {gridSuccess}");

        if (!gridSuccess)
        {
            Debug.LogError("❌ Не удалось занять ячейки в сетке!");
            return null;
        }

        // 9. Создаем здание через фабрику
        Debug.Log($"Создаем здание через фабрику...");
        Building building = _buildingFactory.CreateBuilding(type, gridX, gridY);
        Debug.Log($"Фабрика вернула: {building?.BuildingName ?? "NULL"}");

        if (building == null)
        {
            Debug.LogError("❌ Фабрика не смогла создать здание!");
            // Освобождаем ячейки в сетке
            _gridManager.RemoveBuilding(buildingId);
            return null;
        }

        // 10. Устанавливаем ID
        building.SetBuildingId(buildingId);
        Debug.Log($"ID установлен: {building.BuildingId}");

        // 11. Вычитаем ресурсы
        SpendResources(prefabBuilding);

        // 12. Добавляем в список
        _allBuildings.Add(building);
        Debug.Log($"Добавлено в список. Всего зданий: {_allBuildings.Count}");

        // 13. Событие
        OnBuildingPlaced?.Invoke(building);

        Debug.Log($"✅ УСПЕХ: Здание '{building.BuildingName}' создано в [{gridX},{gridY}]");

        return building;
    }


    // Проверка ресурсов
    private bool CanAffordBuilding(Building building)
    {
        if (_playerData == null)
        {
            Debug.LogWarning("PlayerData не найден, пропускаем проверку ресурсов");
            return true;
        }

        return _playerData.HasEnoughResources(
            building.FoodCost,
            building.WoodCost,
            building.StoneCost
        );
    }

    // Трата ресурсов
    private void SpendResources(Building building)
    {
        if (_playerData == null) return;

        bool success = _playerData.SpendResources(
            building.FoodCost,
            building.WoodCost,
            building.StoneCost
        );

        if (success)
        {
            Debug.Log($"Ресурсы потрачены: Еда={building.FoodCost}, Дерево={building.WoodCost}, Камень={building.StoneCost}");
        }
    }

    // Получение префаба по типу
    private GameObject GetPrefabByType(BuildingFactory.BuildingType type)
    {
        // Этот метод должен быть в BuildingFactory
        // Временно - просто находим префабы по имени
        GameObject prefab = type switch
        {
            BuildingFactory.BuildingType.Hut => _hutPrefab,
            BuildingFactory.BuildingType.Farm => _farmPrefab,
            BuildingFactory.BuildingType.House => _housePrefab,
            BuildingFactory.BuildingType.Tower => _towerPrefab,
            _ => _hutPrefab
        };

        if (prefab == null)
        {
            Debug.LogError($"❌ Префаб для типа {type} не назначен в BuildingManager!");
        }

        return prefab;
    }

    // Удаление здания
    public bool RemoveBuilding(int buildingId)
    {
        Building building = _allBuildings.Find(b => b.BuildingId == buildingId);
        if (building == null)
        {
            Debug.LogWarning($"Здание с ID {buildingId} не найдено");
            return false;
        }

        // Освобождаем ячейки в сетке
        if (_gridManager != null)
        {
            _gridManager.RemoveBuilding(buildingId);
        }

        // Удаляем из списка
        _allBuildings.Remove(building);

        // Уничтожаем игровой объект
        Destroy(building.gameObject);

        Debug.Log($"Здание удалено: {building.BuildingName} (ID: {buildingId})");

        OnBuildingRemoved?.Invoke(building);

        return true;
    }

    // Получение здания по ID
    public Building GetBuilding(int buildingId)
    {
        return _allBuildings.Find(b => b.BuildingId == buildingId);
    }

    // Получение всех зданий
    public List<Building> GetAllBuildings()
    {
        return new List<Building>(_allBuildings);
    }

    // Получение зданий определенного типа
    public List<Building> GetBuildingsBySize(int sizeX, int sizeY)
    {
        return _allBuildings.FindAll(b => b.SizeX == sizeX && b.SizeY == sizeY);
    }

    // Подсчет победных очков от всех зданий
    public int CalculateTotalVictoryPoints()
    {
        int total = 0;
        foreach (var building in _allBuildings)
        {
            total += building.VictoryPoints;
        }
        return total;
    }

    // Получение информации о всех зданиях
    public string GetBuildingsInfo()
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("=== ИНФОРМАЦИЯ О ЗДАНИЯХ ===");
        sb.AppendLine($"Всего зданий: {_allBuildings.Count}");
        sb.AppendLine($"Всего победных очков: {CalculateTotalVictoryPoints()}");
        sb.AppendLine();

        foreach (var building in _allBuildings)
        {
            sb.AppendLine($"- {building.BuildingName} (ID: {building.BuildingId})");
            sb.AppendLine($"  Позиция: [{building.GridPosX},{building.GridPosY}], Размер: {building.SizeX}x{building.SizeY}");
        }

        return sb.ToString();
    }

    // Тестовые методы
    [ContextMenu("Показать информацию о зданиях")]
    private void DebugBuildingsInfo()
    {
        Debug.Log(GetBuildingsInfo());
    }

    [ContextMenu("Создать тестовые здания")]
    private void CreateTestBuildings()
    {
        if (_gridManager == null || _buildingFactory == null) return;

        // Создаем по одному зданию каждого типа
        PlaceBuilding(BuildingFactory.BuildingType.Hut, 2, 2);
        PlaceBuilding(BuildingFactory.BuildingType.Farm, 5, 5);
        PlaceBuilding(BuildingFactory.BuildingType.House, 8, 8);
        PlaceBuilding(BuildingFactory.BuildingType.Tower, 11, 11);
    }
}