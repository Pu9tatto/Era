using UnityEngine;
using UnityEngine.InputSystem;

public class GridTest : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BuildGridManager _gridManager;
    [SerializeField] private GameObject _testCubePrefab;

    [Header("Test Settings")]
    [SerializeField] private int _testX = 7;
    [SerializeField] private int _testY = 7;

    [Header("Input Actions")]
    [SerializeField] private InputActionReference _placeTestCubeAction;
    [SerializeField] private InputActionReference _showInfoAction;
    [SerializeField] private InputActionReference _clearGridAction;
    [SerializeField] private InputActionReference _randomPlacementAction;
    [SerializeField] private InputActionReference _buildingSize1Action;
    [SerializeField] private InputActionReference _buildingSize2Action;
    [SerializeField] private InputActionReference _buildingSize3Action;
    [SerializeField] private InputActionReference _buildingSize4Action;

    private GameObject _testCube;
    private int _buildingCounter = 1;
    private bool _inputInitialized = false;

    private void Start()
    {
        Initialize();
    }

    private void Initialize()
    {
        // Находим Grid Manager
        if (_gridManager == null)
        {
            _gridManager = FindFirstObjectByType<BuildGridManager>();
        }

        if (_gridManager != null)
        {
            Debug.Log($"GridTest: Найден BuildGridManager. Сетка: {_gridManager.GridWidth}x{_gridManager.GridHeight}");
        }
        else
        {
            Debug.LogError("GridTest: BuildGridManager не найден!");
        }

        // Инициализируем Input System
        InitializeInputSystem();
    }

    private void InitializeInputSystem()
    {
        // Активируем все Input Actions
        ActivateInputAction(_placeTestCubeAction, OnPlaceTestCube);
        ActivateInputAction(_showInfoAction, OnShowInfo);
        ActivateInputAction(_clearGridAction, OnClearGrid);
        ActivateInputAction(_randomPlacementAction, OnRandomPlacement);
        ActivateInputAction(_buildingSize1Action, () => TestPlaceBuilding(1, 1));
        ActivateInputAction(_buildingSize2Action, () => TestPlaceBuilding(2, 1));
        ActivateInputAction(_buildingSize3Action, () => TestPlaceBuilding(2, 2));
        ActivateInputAction(_buildingSize4Action, () => TestPlaceBuilding(3, 2));

        _inputInitialized = true;
        Debug.Log("GridTest: Input System инициализирован");
    }

    private void ActivateInputAction(InputActionReference actionRef, System.Action callback)
    {
        if (actionRef != null && actionRef.action != null)
        {
            actionRef.action.Enable();
            actionRef.action.performed += ctx => callback?.Invoke();
        }
        else
        {
            Debug.LogWarning($"GridTest: InputActionReference не назначен или действие не найдено");
        }
    }

    private void OnPlaceTestCube()
    {
        PlaceTestCube();
    }

    private void OnShowInfo()
    {
        ShowGridInfo();
    }

    private void OnClearGrid()
    {
        ClearTestBuildings();
    }

    private void OnRandomPlacement()
    {
        TestRandomPlacement();
    }

    private void PlaceTestCube()
    {
        if (_gridManager == null)
        {
            Debug.LogWarning("GridManager не найден");
            return;
        }

        // Получаем мировую позицию для ячейки
        Vector3 worldPosition = _gridManager.GetWorldPosition(_testX, _testY);

        // Создаем или перемещаем тестовый куб
        if (_testCube == null)
        {
            if (_testCubePrefab != null)
            {
                _testCube = Instantiate(_testCubePrefab, worldPosition, Quaternion.identity);
                _testCube.name = "TestCube";
                Debug.Log($"Создан тестовый куб в ячейке [{_testX},{_testY}]");
            }
            else
            {
                _testCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _testCube.transform.position = worldPosition;
                _testCube.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
                _testCube.name = "TestCube";
                Debug.Log($"Создан примитивный куб в ячейке [{_testX},{_testY}]");
            }
        }
        else
        {
            _testCube.transform.position = worldPosition;
            Debug.Log($"Тестовый куб перемещен в ячейку [{_testX},{_testY}]");
        }

        // Выводим информацию о позиции
        Debug.Log($"Мировая позиция ячейки [{_testX},{_testY}]: {worldPosition}");

        // Проверяем обратное преобразование
        if (_gridManager.GetGridPosition(worldPosition, out int checkX, out int checkY))
        {
            Debug.Log($"Обратное преобразование: мир -> сетка: [{checkX},{checkY}]");
        }
    }

    private void ShowGridInfo()
    {
        if (_gridManager != null)
        {
            Debug.Log(_gridManager.GetGridInfo());
        }
        else
        {
            Debug.LogWarning("GridManager не найден");
        }
    }

    private void TestPlaceBuilding(int width, int height)
    {
        if (_gridManager == null)
        {
            Debug.LogWarning("GridManager не найден");
            return;
        }

        // Пробуем разместить здание в случайной позиции
        int attempts = 0;
        int maxAttempts = 100;

        while (attempts < maxAttempts)
        {
            int randomX = Random.Range(0, _gridManager.GridWidth - width + 1);
            int randomY = Random.Range(0, _gridManager.GridHeight - height + 1);

            if (_gridManager.CanPlaceBuilding(randomX, randomY, width, height))
            {
                _gridManager.PlaceBuilding(randomX, randomY, width, height, _buildingCounter++, null);
                Debug.Log($"Размещено здание {width}x{height} на [{randomX},{randomY}]");
                return;
            }

            attempts++;
        }

        Debug.LogWarning($"Не удалось разместить здание {width}x{height} после {maxAttempts} попыток");
    }

    private void TestRandomPlacement()
    {
        if (_gridManager == null)
        {
            Debug.LogWarning("GridManager не найден");
            return;
        }

        // Разные размеры зданий для теста
        int[,] buildingSizes = { { 1, 1 }, { 2, 1 }, { 1, 2 }, { 2, 2 }, { 3, 1 }, { 1, 3 }, { 3, 2 }, { 2, 3 } };

        // Размещаем 4 случайных здания
        foreach (int buildingId in new int[] { 100, 101, 102, 103 })
        {
            int sizeIndex = Random.Range(0, buildingSizes.GetLength(0));
            int width = buildingSizes[sizeIndex, 0];
            int height = buildingSizes[sizeIndex, 1];

            TestPlaceSpecificBuilding(buildingId, width, height);
        }
    }

    private void TestPlaceSpecificBuilding(int buildingId, int width, int height)
    {
        if (_gridManager == null) return;

        int attempts = 0;
        int maxAttempts = 50;

        while (attempts < maxAttempts)
        {
            int randomX = Random.Range(0, _gridManager.GridWidth - width + 1);
            int randomY = Random.Range(0, _gridManager.GridHeight - height + 1);

            if (_gridManager.CanPlaceBuilding(randomX, randomY, width, height))
            {
                // Создаем визуальное представление здания
                GameObject buildingObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                buildingObj.transform.localScale = new Vector3(width * 0.9f, 0.5f, height * 0.9f);

                // Вычисляем центр для многоячеечного здания
                Vector3 worldPos = _gridManager.GetWorldPosition(randomX, randomY, false);
                worldPos.x += (width * _gridManager.CellSize) * 0.5f;
                worldPos.z += (height * _gridManager.CellSize) * 0.5f;

                buildingObj.transform.position = worldPos;
                buildingObj.name = $"Building_{buildingId}_{width}x{height}";

                // Устанавливаем случайный цвет
                Renderer renderer = buildingObj.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.material.color = Random.ColorHSV(0f, 1f, 0.5f, 1f, 0.8f, 1f);
                }

                // Размещаем в системе
                _gridManager.PlaceBuilding(randomX, randomY, width, height, buildingId, buildingObj);
                return;
            }

            attempts++;
        }
    }

    private void ClearTestBuildings()
    {
        if (_gridManager != null)
        {
            // Для простоты просто пересоздаем сетку
            _gridManager.ClearGrid();
            Debug.Log("Тестовые здания очищены");
        }
        else
        {
            Debug.LogWarning("GridManager не найден");
        }
    }

    // Метод для тестирования через контекстное меню
    [ContextMenu("Тест: Разместить куб")]
    private void ContextMenuPlaceTestCube()
    {
        PlaceTestCube();
    }

    [ContextMenu("Тест: Показать информацию")]
    private void ContextMenuShowInfo()
    {
        ShowGridInfo();
    }

    [ContextMenu("Тест: Очистить сетку")]
    private void ContextMenuClearGrid()
    {
        ClearTestBuildings();
    }

    [ContextMenu("Тест: Случайное размещение")]
    private void ContextMenuRandomPlacement()
    {
        TestRandomPlacement();
    }

    private void OnGUI()
    {
        if (_gridManager == null) return;

        GUILayout.BeginArea(new Rect(10, 10, 350, 250));

        GUILayout.Label("=== ТЕСТ СЕТКИ (Input System) ===", new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold });
        GUILayout.Label($"Сетка: {_gridManager.GridWidth}x{_gridManager.GridHeight}");
        GUILayout.Label($"Текущая ячейка: [{_testX},{_testY}]");
        GUILayout.Label($"Всего зданий: {_buildingCounter - 1}");

        GUILayout.Space(10);

        GUILayout.Label("Назначение кнопок:", new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold });

        if (_placeTestCubeAction?.action != null)
            GUILayout.Label($"• {_placeTestCubeAction.action.bindings[0].ToDisplayString()} - Разместить тестовый куб");

        if (_showInfoAction?.action != null)
            GUILayout.Label($"• {_showInfoAction.action.bindings[0].ToDisplayString()} - Информация о сетке");

        if (_clearGridAction?.action != null)
            GUILayout.Label($"• {_clearGridAction.action.bindings[0].ToDisplayString()} - Очистить тестовые здания");

        if (_randomPlacementAction?.action != null)
            GUILayout.Label($"• {_randomPlacementAction.action.bindings[0].ToDisplayString()} - Случайное размещение");

        GUILayout.Label("Размеры зданий:");
        if (_buildingSize1Action?.action != null)
            GUILayout.Label($"  {_buildingSize1Action.action.bindings[0].ToDisplayString()} - 1x1");
        if (_buildingSize2Action?.action != null)
            GUILayout.Label($"  {_buildingSize2Action.action.bindings[0].ToDisplayString()} - 2x1");
        if (_buildingSize3Action?.action != null)
            GUILayout.Label($"  {_buildingSize3Action.action.bindings[0].ToDisplayString()} - 2x2");
        if (_buildingSize4Action?.action != null)
            GUILayout.Label($"  {_buildingSize4Action.action.bindings[0].ToDisplayString()} - 3x2");

        GUILayout.Space(10);

        // Кнопки для редактора
        if (Application.isEditor)
        {
            if (GUILayout.Button("Разместить куб (Editor)"))
                PlaceTestCube();

            if (GUILayout.Button("Случайное здание (Editor)"))
                TestRandomPlacement();

            if (GUILayout.Button("Очистить сетку (Editor)"))
                ClearTestBuildings();
        }

        GUILayout.EndArea();
    }

    private void OnDestroy()
    {
        CleanupInputSystem();
    }

    private void CleanupInputSystem()
    {
        if (!_inputInitialized) return;

        // Отписываемся от всех действий
        DeactivateInputAction(_placeTestCubeAction);
        DeactivateInputAction(_showInfoAction);
        DeactivateInputAction(_clearGridAction);
        DeactivateInputAction(_randomPlacementAction);
        DeactivateInputAction(_buildingSize1Action);
        DeactivateInputAction(_buildingSize2Action);
        DeactivateInputAction(_buildingSize3Action);
        DeactivateInputAction(_buildingSize4Action);

        Debug.Log("GridTest: Input System очищен");
    }

    private void DeactivateInputAction(InputActionReference actionRef)
    {
        if (actionRef != null && actionRef.action != null)
        {
            actionRef.action.Disable();
        }
    }
}