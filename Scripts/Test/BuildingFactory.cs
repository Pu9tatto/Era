using UnityEngine;

public class BuildingFactory : MonoBehaviour
{
    [Header("Building Prefabs")]
    [SerializeField] private GameObject _hutPrefab;
    [SerializeField] private GameObject _farmPrefab;
    [SerializeField] private GameObject _housePrefab;
    [SerializeField] private GameObject _towerPrefab;

    [Header("Settings")]
    [SerializeField] private BuildGridManager _gridManager;
    [SerializeField] private Transform _buildingsContainer;

    //private int _nextBuildingId = 1000;

    private void Start()
    {
        if (_gridManager == null)
            _gridManager = FindFirstObjectByType<BuildGridManager>();

        if (_buildingsContainer == null)
        {
            GameObject container = new GameObject("BuildingsContainer");
            _buildingsContainer = container.transform;
        }
    }

    // Создание здания по типу
    public Building CreateBuilding(BuildingType type, int gridX, int gridY)
    {
        Debug.Log($"=== BuildingFactory.CreateBuilding ===");
        Debug.Log($"Тип: {type}, Позиция: [{gridX},{gridY}]");

        // 1. Получаем префаб
        GameObject prefab = GetPrefabByType(type);

        if (prefab == null)
        {
            Debug.LogError("❌ Префаб не найден!");
            return null;
        }

        Debug.Log($"✅ Префаб получен: {prefab.name}");

        // 2. Получаем компонент Building из префаба
        Building prefabBuilding = prefab.GetComponent<Building>();

        if (prefabBuilding == null)
        {
            Debug.LogError("❌ Префаб не содержит компонент Building!");
            return null;
        }

        Debug.Log($"✅ Компонент Building найден: {prefabBuilding.BuildingName}");

        // 3. Создаем контейнер если нужно
        if (_buildingsContainer == null)
        {
            Debug.Log("Создаю контейнер для зданий...");
            GameObject container = new GameObject("BuildingsContainer");
            _buildingsContainer = container.transform;
        }

        // 4. Создаем экземпляр здания
        Debug.Log("Создаю экземпляр здания...");
        GameObject buildingObj = Instantiate(prefab, _buildingsContainer);

        if (buildingObj == null)
        {
            Debug.LogError("❌ Instantiate вернул null!");
            return null;
        }

        Debug.Log($"✅ Экземпляр создан: {buildingObj.name}");

        // 5. Получаем компонент Building
        Building building = buildingObj.GetComponent<Building>();

        if (building == null)
        {
            Debug.LogError("❌ Созданный объект не имеет компонента Building!");
            Destroy(buildingObj);
            return null;
        }

        Debug.Log($"✅ Компонент Building получен");

        // 6. Устанавливаем позицию
        building.SetGridPosition(gridX, gridY);
        Debug.Log($"Позиция установлена: [{gridX},{gridY}]");

        // 7. Обновляем визуальную позицию
        if (_gridManager != null)
        {
            Vector3 worldPos = _gridManager.GetWorldPosition(gridX, gridY, false);
            building.UpdateVisualPosition(worldPos);
            Debug.Log($"Визуальная позиция обновлена: {worldPos}");
        }
        else
        {
            Debug.LogWarning("⚠ GridManager не назначен, позиция не обновлена");
        }

        Debug.Log($"✅ УСПЕХ: Здание '{building.BuildingName}' создано");

        return building;
    }

    // Создание случайного здания
    public Building CreateRandomBuilding(int gridX, int gridY)
    {
        BuildingType randomType = (BuildingType)Random.Range(0, 4);
        return CreateBuilding(randomType, gridX, gridY);
    }

    // Создание здания по имени
    public Building CreateBuildingByName(string buildingName, int gridX, int gridY)
    {
        BuildingType type = GetTypeByName(buildingName);
        return CreateBuilding(type, gridX, gridY);
    }

    private GameObject GetPrefabByType(BuildingType type)
    {
        return type switch
        {
            BuildingType.Hut => _hutPrefab,
            BuildingType.Farm => _farmPrefab,
            BuildingType.House => _housePrefab,
            BuildingType.Tower => _towerPrefab,
            _ => _hutPrefab
        };
    }

    private BuildingType GetTypeByName(string name)
    {
        return name.ToLower() switch
        {
            "хижина" or "hut" => BuildingType.Hut,
            "ферма" or "farm" => BuildingType.Farm,
            "дом" or "house" => BuildingType.House,
            "башня" or "tower" => BuildingType.Tower,
            _ => BuildingType.Hut
        };
    }

    public enum BuildingType
    {
        Hut,
        Farm,
        House,
        Tower
    }

    // Методы для тестирования
    [ContextMenu("Тест: Создать хижину в центре")]
    private void TestCreateHut()
    {
        if (_gridManager == null) return;

        int centerX = _gridManager.GridWidth / 2;
        int centerY = _gridManager.GridHeight / 2;

        CreateBuilding(BuildingType.Hut, centerX, centerY);
    }

    [ContextMenu("Тест: Создать случайное здание")]
    private void TestCreateRandom()
    {
        if (_gridManager == null) return;

        // Пробуем найти свободное место
        for (int attempt = 0; attempt < 50; attempt++)
        {
            int x = Random.Range(0, _gridManager.GridWidth - 2);
            int y = Random.Range(0, _gridManager.GridHeight - 2);

            if (CreateRandomBuilding(x, y) != null)
                break;
        }
    }
}