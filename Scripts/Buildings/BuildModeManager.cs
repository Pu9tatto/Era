using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class BuildModeManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BuildGridManager _gridManager;
    [SerializeField] private BuildingManager _buildingManager;
    [SerializeField] private BuildingFactory _buildingFactory;
    [SerializeField] private Camera _mainCamera;
    
    [Header("Ghost Settings")]
    [SerializeField] private GameObject _ghostPrefab;
    [SerializeField] private Material _validGhostMaterial;
    [SerializeField] private Material _invalidGhostMaterial;
    
    [Header("UI References")]
    [SerializeField] private GameObject _buildModePanel;
    [SerializeField] private TMP_Text _buildModeText;
    [SerializeField] private Button[] _buildingButtons;
    [SerializeField] private TMP_Text[] _buildingButtonTexts;
    [SerializeField] private GameObject _hintPanel;
    [SerializeField] private TMP_Text _hintText;
    
    [Header("Input Actions")]
    [SerializeField] private InputActionReference _confirmBuildAction;
    [SerializeField] private InputActionReference _cancelBuildAction;
    
    [Header("Building Prefabs")]
    [SerializeField] private Building[] _availableBuildings;
    
    // Состояние
    private BuildingGhost _currentGhost;
    private Building _selectedBuildingPrefab;
    private bool _isBuildModeActive = false;
    private bool _isPlacingBuilding = false;
    
    // События
    public System.Action<Building> OnBuildModeStarted;
    public System.Action OnBuildModeEnded;
    public System.Action<Building, int, int> OnBuildingPlaced;

    private void Start()
    {
        Debug.Log("BuildModeManager: Start");
        Initialize();
    }

    private void Initialize()
    {
        // Находим ссылки
        FindReferences();
        
        // Проверяем связи
        ValidateReferences();
        
        // Инициализируем UI
        InitializeUI();
        
        // Инициализируем Input System
        InitializeInputSystem();
        
        // Скрываем панели
        SetUIActive(false);
        
        Debug.Log("BuildModeManager: Инициализация завершена");
    }

    private void FindReferences()
    {
        if (_gridManager == null)
            _gridManager = FindFirstObjectByType<BuildGridManager>();
            
        if (_buildingManager == null)
            _buildingManager = FindFirstObjectByType<BuildingManager>();
            
        if (_buildingFactory == null)
            _buildingFactory = FindFirstObjectByType<BuildingFactory>();
            
        if (_mainCamera == null)
            _mainCamera = Camera.main;
    }

    private void ValidateReferences()
    {
        Debug.Log("=== ПРОВЕРКА СВЯЗЕЙ ===");
        Debug.Log($"GridManager: {_gridManager != null}");
        Debug.Log($"BuildingManager: {_buildingManager != null}");
        Debug.Log($"BuildingFactory: {_buildingFactory != null}");
        Debug.Log($"MainCamera: {_mainCamera != null}");
        Debug.Log($"GhostPrefab: {_ghostPrefab != null}");
        Debug.Log($"AvailableBuildings: {_availableBuildings?.Length ?? 0}");
        
        if (_gridManager == null) Debug.LogError("❌ GridManager не найден!");
        if (_buildingManager == null) Debug.LogError("❌ BuildingManager не найден!");
        if (_buildingFactory == null) Debug.LogWarning("⚠ BuildingFactory не найден (может быть не нужно)");
        if (_mainCamera == null) Debug.LogError("❌ Main Camera не найден!");
        if (_ghostPrefab == null) Debug.LogError("❌ Ghost Prefab не назначен!");
        if (_availableBuildings == null || _availableBuildings.Length == 0) 
            Debug.LogError("❌ AvailableBuildings не назначены!");
    }

    private void InitializeUI()
    {
        if (_buildingButtons != null && _availableBuildings != null)
        {
            for (int i = 0; i < Mathf.Min(_buildingButtons.Length, _availableBuildings.Length); i++)
            {
                int index = i;
                Building building = _availableBuildings[i];
                
                // Очищаем старые обработчики
                _buildingButtons[i].onClick.RemoveAllListeners();
                
                // Настраиваем текст
                if (_buildingButtonTexts != null && i < _buildingButtonTexts.Length)
                {
                    _buildingButtonTexts[i].text = $"{building.BuildingName}\n({building.SizeX}x{building.SizeY})";
                }
                
                // Добавляем обработчик
                _buildingButtons[i].onClick.AddListener(() => 
                {
                    Debug.Log($"🎯 Кнопка нажата: {building.BuildingName}");
                    StartBuildMode(building);
                });
            }
        }
    }

    private void InitializeInputSystem()
    {
        //Debug.Log("Инициализация Input System...");
        
        if (_confirmBuildAction != null)
        {
            _confirmBuildAction.action.performed -= OnConfirmBuild;
            _confirmBuildAction.action.performed += OnConfirmBuild;
            _confirmBuildAction.action.Enable();
            //Debug.Log($"✅ Подписались на {_confirmBuildAction.action.name}");
        }
        else
        {
            //Debug.LogWarning("⚠ ConfirmBuildAction не назначен");
        }
        
        if (_cancelBuildAction != null)
        {
            _cancelBuildAction.action.performed -= OnCancelBuild;
            _cancelBuildAction.action.performed += OnCancelBuild;
            _cancelBuildAction.action.Enable();
        }
    }

    // Запуск режима строительства
    public void StartBuildMode(Building buildingPrefab)
    {
        //Debug.Log($"=== StartBuildMode: {buildingPrefab?.BuildingName} ===");
        
        if (_isBuildModeActive)
        {
            //Debug.Log("⚠ Режим уже активен");
            EndBuildMode();
            return;
        }
        
        if (buildingPrefab == null)
        {
            //Debug.LogError("❌ buildingPrefab is null!");
            return;
        }
        
        _selectedBuildingPrefab = buildingPrefab;
        _isBuildModeActive = true;
        
        //Debug.Log($"✅ Начинаем режим строительства: {buildingPrefab.BuildingName}");
        
        // Создаем призрак
        CreateGhost(buildingPrefab);
        
        // Обновляем UI
        UpdateUI();
        
        OnBuildModeStarted?.Invoke(buildingPrefab);
        
        //Debug.Log($"🎮 Режим строительства активен для: {buildingPrefab.BuildingName}");
    }

    private void CreateGhost(Building buildingPrefab)
    {
        if (_ghostPrefab == null)
        {
            //Debug.LogError("❌ Ghost Prefab не назначен!");
            return;
        }
        
        // Уничтожаем старый призрак
        if (_currentGhost != null)
        {
            Destroy(_currentGhost.gameObject);
            _currentGhost = null;
        }
        
        // Создаем новый призрак
        GameObject ghostObj = Instantiate(_ghostPrefab);
        _currentGhost = ghostObj.GetComponent<BuildingGhost>();
        
        if (_currentGhost == null)
        {
            //Debug.LogWarning("⚠ GameObject не имеет BuildingGhost, добавляем...");
            _currentGhost = ghostObj.AddComponent<BuildingGhost>();
        }
        
        // Инициализируем призрак
        _currentGhost.InitializeWithBuilding(buildingPrefab, _gridManager);
        
        //Debug.Log($"👻 Призрак создан: {buildingPrefab.BuildingName}");
    }

    // Подтверждение строительства
    private void OnConfirmBuild(InputAction.CallbackContext context)
    {
        //Debug.Log($"🖱️ OnConfirmBuild вызван (кадр {Time.frameCount})");
        
        if (!_isBuildModeActive)
        {
            //Debug.Log("❌ BuildMode не активен");
            return;
        }
        
        if (_currentGhost == null)
        {
            //Debug.Log("❌ Призрак не существует");
            return;
        }
        
        if (_isPlacingBuilding)
        {
            //Debug.Log("❌ Уже в процессе размещения");
            return;
        }
        
        if (!_currentGhost.IsValidPosition)
        {
            //Debug.Log($"❌ Невалидная позиция: [{_currentGhost.CurrentGridX},{_currentGhost.CurrentGridY}]");
            return;
        }
        
        //Debug.Log($"✅ Все условия выполнены!");
        PlaceBuilding();
    }

    // Размещение здания
    private void PlaceBuilding()
    {
        _isPlacingBuilding = true;
        
        try
        {
            int gridX = _currentGhost.CurrentGridX;
            int gridY = _currentGhost.CurrentGridY;
            
            //Debug.Log($"🏗️  Пытаемся разместить {_selectedBuildingPrefab.BuildingName} в [{gridX},{gridY}]");
            
            if (_buildingManager == null)
            {
                //Debug.LogError("❌ BuildingManager не найден!");
                return;
            }
            
            // Преобразуем префаб в тип
            BuildingFactory.BuildingType buildingType = GetBuildingType(_selectedBuildingPrefab);
            
            //Debug.Log($"🔧 Тип здания: {buildingType}");
            
            // Создаем здание через BuildingManager
            Building newBuilding = _buildingManager.PlaceBuilding(buildingType, gridX, gridY);
            
            if (newBuilding != null)
            {
                //Debug.Log($"✅ Здание создано: {newBuilding.BuildingName} в [{gridX},{gridY}]");
                
                // Событие
                OnBuildingPlaced?.Invoke(newBuilding, gridX, gridY);
                
                // Завершаем режим
                EndBuildMode();
            }
            else
            {
                //Debug.LogError("❌ BuildingManager не смог создать здание!");
            }
        }
        finally
        {
            _isPlacingBuilding = false;
        }
    }

    // Определение типа здания
    private BuildingFactory.BuildingType GetBuildingType(Building building)
    {
        if (building == null) return BuildingFactory.BuildingType.Hut;
        
        string name = building.BuildingName.ToLower();
        
        if (name.Contains("хижина") || name.Contains("hut")) 
            return BuildingFactory.BuildingType.Hut;
        if (name.Contains("ферма") || name.Contains("farm")) 
            return BuildingFactory.BuildingType.Farm;
        if (name.Contains("дом") || name.Contains("house")) 
            return BuildingFactory.BuildingType.House;
        if (name.Contains("башня") || name.Contains("tower")) 
            return BuildingFactory.BuildingType.Tower;
            
        return BuildingFactory.BuildingType.Hut;
    }

    // Отмена строительства
    private void OnCancelBuild(InputAction.CallbackContext context)
    {
        //Debug.Log("❌ OnCancelBuild");
        EndBuildMode();
    }

    // Завершение режима
    public void EndBuildMode()
    {
        if (!_isBuildModeActive) return;
        
        //Debug.Log("=== EndBuildMode ===");
        
        // Уничтожаем призрак
        if (_currentGhost != null)
        {
            Destroy(_currentGhost.gameObject);
            _currentGhost = null;
        }
        
        // Сбрасываем состояние
        _selectedBuildingPrefab = null;
        _isBuildModeActive = false;
        _isPlacingBuilding = false;
        
        // Обновляем UI
        UpdateUI();
        
        // Событие
        OnBuildModeEnded?.Invoke();
        
        //Debug.Log("✅ Режим строительства завершен");
    }

    private void UpdateUI()
    {
        bool isActive = _isBuildModeActive;
        
        // Панель режима
        if (_buildModePanel != null)
        {
            _buildModePanel.SetActive(isActive);
        }
        
        // Текст
        if (_buildModeText != null)
        {
            _buildModeText.text = isActive && _selectedBuildingPrefab != null
                ? $"Строим: {_selectedBuildingPrefab.BuildingName}"
                : "Выберите здание";
        }
        
        // Подсказка
        if (_hintPanel != null)
        {
            _hintPanel.SetActive(isActive);
        }
        
        if (_hintText != null && isActive)
        {
            string confirm = "ЛКМ";
            string cancel = "ПКМ/Esc";
            
            if (_confirmBuildAction?.action != null)
                confirm = _confirmBuildAction.action.bindings[0].ToDisplayString();
                
            if (_cancelBuildAction?.action != null)
                cancel = _cancelBuildAction.action.bindings[0].ToDisplayString();
            
            _hintText.text = $"<b>{_selectedBuildingPrefab?.BuildingName}</b>\n" +
                            $"{confirm} - разместить\n" +
                            $"{cancel} - отмена";
        }
    }

    private void SetUIActive(bool active)
    {
        if (_buildModePanel != null) _buildModePanel.SetActive(active);
        if (_hintPanel != null) _hintPanel.SetActive(active);
    }

    // Обновление для отладки
    private void Update()
    {
        // Альтернативный ввод для тестирования (старый Input System)
        if (_isBuildModeActive && Input.GetMouseButtonDown(0))
        {
            Debug.Log("🖱️ ЛКМ нажата (старый Input)");
            OnConfirmBuild(new InputAction.CallbackContext());
        }
        
        if (_isBuildModeActive && Input.GetKeyDown(KeyCode.Escape))
        {
            Debug.Log("⎋ Escape нажата");
            EndBuildMode();
        }
        
        // Отображение информации о призраке
        if (_isBuildModeActive && _currentGhost != null && Time.frameCount % 30 == 0)
        {
            Debug.Log($"👻 Призрак: [{_currentGhost.CurrentGridX},{_currentGhost.CurrentGridY}], " +
                     $"Valid: {_currentGhost.IsValidPosition}");
        }
    }

    private void OnDestroy()
    {
        CleanupInputSystem();
    }

    private void CleanupInputSystem()
    {
        if (_confirmBuildAction != null)
            _confirmBuildAction.action.performed -= OnConfirmBuild;
            
        if (_cancelBuildAction != null)
            _cancelBuildAction.action.performed -= OnCancelBuild;
    }

    // Тестовые методы
    [ContextMenu("Тест: Запустить режим")]
    private void TestStartBuildMode()
    {
        if (_availableBuildings != null && _availableBuildings.Length > 0)
        {
            StartBuildMode(_availableBuildings[0]);
        }
    }
    
    [ContextMenu("Тест: Завершить режим")]
    private void TestEndBuildMode()
    {
        EndBuildMode();
    }
    
    [ContextMenu("Тест: Проверить связи")]
    private void TestCheckConnections()
    {
        ValidateReferences();
    }
}