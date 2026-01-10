using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(MeshRenderer))]
public class BuildingGhost : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Building _buildingPrefab;
    [SerializeField] private BuildGridManager _gridManager;

    [Header("Visual Settings")]
    [SerializeField] private Material _validMaterial;
    [SerializeField] private Material _invalidMaterial;
    [SerializeField] private float _ghostHeight = 0.1f;
    [SerializeField] private float _opacity = 0.6f;

    [Header("Grid Snap")]
    [SerializeField] private bool _snapToGrid = true;
    [SerializeField] private LayerMask _gridLayerMask = -1;

    [Header("Input")]
    [SerializeField] private PlayerInput _playerInput;

    // Состояние
    private MeshRenderer _meshRenderer;
    private Camera _mainCamera;
    private Mouse _mouse;
    private Touchscreen _touchscreen;
    private bool _isValidPosition = false;
    private int _currentGridX = -1;
    private int _currentGridY = -1;

    // Свойства
    public Building BuildingPrefab => _buildingPrefab;
    public bool IsValidPosition => _isValidPosition;
    public int CurrentGridX => _currentGridX;
    public int CurrentGridY => _currentGridY;
    public bool IsActive => gameObject.activeSelf;

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        _meshRenderer = GetComponent<MeshRenderer>();
        _mainCamera = Camera.main;

        // Получаем устройства ввода
        _mouse = Mouse.current;
        _touchscreen = Touchscreen.current;

        if (_gridManager == null)
        {
            _gridManager = FindFirstObjectByType<BuildGridManager>();
        }

        if (_playerInput == null)
        {
            _playerInput = FindFirstObjectByType<PlayerInput>();
        }

        SetupVisuals();
    }

    private void SetupVisuals()
    {
        if (_meshRenderer != null)
        {
            // Создаем копии материалов для настройки прозрачности
            if (_validMaterial != null)
                _validMaterial = Instantiate(_validMaterial);
            if (_invalidMaterial != null)
                _invalidMaterial = Instantiate(_invalidMaterial);

            // Настраиваем прозрачность
            SetMaterialOpacity(_validMaterial, _opacity);
            SetMaterialOpacity(_invalidMaterial, _opacity);

            // Начальный материал
            if (_validMaterial != null)
                _meshRenderer.material = _validMaterial;
        }

        // Устанавливаем высоту призрака
        Vector3 pos = transform.position;
        pos.y = _ghostHeight;
        transform.position = pos;
    }

    private void SetMaterialOpacity(Material material, float opacity)
    {
        if (material == null) return;

        Color color = material.color;
        color.a = opacity;
        material.color = color;

        // Включаем прозрачный рендеринг
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.DisableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }

    private void Update()
    {
        if (!IsActive || _buildingPrefab == null || _gridManager == null) return;

        UpdateGhostPosition();
    }

    private void UpdateGhostPosition()
    {
        if (_snapToGrid)
        {
            SnapToGrid();
        }
        else
        {
            FollowPointer();
        }
    }

    // Привязка к сетке
    public void SnapToGrid()
    {
        if (_gridManager == null || _buildingPrefab == null) return;

        // Получаем позицию курсора на сетке через Raycast
        Ray ray = _mainCamera.ScreenPointToRay(GetPointerPosition());
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 100f, _gridLayerMask))
        {
            // Преобразуем мировую позицию в координаты сетки
            if (_gridManager.GetGridPosition(hit.point, out int gridX, out int gridY))
            {
                _currentGridX = gridX;
                _currentGridY = gridY;

                // Центрируем для многоячеечных зданий
                Vector3 worldPosition = CalculateCenteredWorldPosition(gridX, gridY);

                // Обновляем позицию
                worldPosition.y = _ghostHeight;
                transform.position = worldPosition;

                // Проверяем, можно ли разместить здание
                CheckPositionValidity(gridX, gridY);
            }
        }
    }

    // Следование за указателем без привязки к сетке
    private void FollowPointer()
    {
        Ray ray = _mainCamera.ScreenPointToRay(GetPointerPosition());
        Plane plane = new Plane(Vector3.up, new Vector3(0, _ghostHeight, 0));

        if (plane.Raycast(ray, out float distance))
        {
            Vector3 point = ray.GetPoint(distance);
            transform.position = point;

            // Проверяем позицию на сетке
            if (_gridManager != null && _gridManager.GetGridPosition(point, out int gridX, out int gridY))
            {
                CheckPositionValidity(gridX, gridY);
            }
        }
    }

    // Вычисление центрированной позиции для многоячеечных зданий
    private Vector3 CalculateCenteredWorldPosition(int gridX, int gridY)
    {
        if (_gridManager == null || _buildingPrefab == null)
            return transform.position;

        // Получаем позицию угла ячейки
        Vector3 cornerPosition = _gridManager.GetWorldPosition(gridX, gridY, false);

        // Для зданий больше 1x1 вычисляем центр
        if (_buildingPrefab.SizeX > 1 || _buildingPrefab.SizeY > 1)
        {
            cornerPosition.x += (_buildingPrefab.SizeX * _gridManager.CellSize) * 0.5f;
            cornerPosition.z += (_buildingPrefab.SizeY * _gridManager.CellSize) * 0.5f;
        }
        else
        {
            // Для 1x1 зданий - центр ячейки
            cornerPosition.x += _gridManager.CellSize * 0.5f;
            cornerPosition.z += _gridManager.CellSize * 0.5f;
        }

        return cornerPosition;
    }

    // Проверка валидности позиции
    private void CheckPositionValidity(int gridX, int gridY)
    {
        if (_gridManager == null || _buildingPrefab == null)
        {
            _isValidPosition = false;
            return;
        }

        _isValidPosition = _gridManager.IsAreaBuildable(
            gridX, gridY,
            _buildingPrefab.SizeX, _buildingPrefab.SizeY
        );

        UpdateVisualFeedback();
    }

    // Обновление визуальной обратной связи
    private void UpdateVisualFeedback()
    {
        if (_meshRenderer == null) return;

        if (_isValidPosition && _validMaterial != null)
        {
            _meshRenderer.material = _validMaterial;

            // Плавное мерцание для валидной позиции
            float pulse = Mathf.Sin(Time.time * 3f) * 0.1f + 0.9f;
            Color color = _validMaterial.color;
            color.a = _opacity * pulse;
            _validMaterial.color = color;
        }
        else if (!_isValidPosition && _invalidMaterial != null)
        {
            _meshRenderer.material = _invalidMaterial;

            // Яркий красный для невалидной позиции
            Color color = _invalidMaterial.color;
            color.a = _opacity;
            _invalidMaterial.color = color;
        }
    }

    // Получение позиции указателя (мышь/тач)
    private Vector2 GetPointerPosition()
    {
        // Проверяем, какое устройство активно
        if (_mouse != null && _mouse.enabled)
        {
            return _mouse.position.ReadValue();
        }
        else if (_touchscreen != null && _touchscreen.enabled && Touchscreen.current.primaryTouch.press.isPressed)
        {
            return Touchscreen.current.primaryTouch.position.ReadValue();
        }
        else if (_playerInput != null)
        {
            // Используем PlayerInput для получения позиции
            switch (_playerInput.currentControlScheme)
            {
                case "KeyboardMouse":
                    if (_mouse != null)
                        return _mouse.position.ReadValue();
                    break;

                case "Touch":
                    if (_touchscreen != null && Touchscreen.current.primaryTouch.press.isPressed)
                        return Touchscreen.current.primaryTouch.position.ReadValue();
                    break;

                case "Gamepad":
                    // Для геймпада можно использовать правый стик
                    var gamepad = Gamepad.current;
                    if (gamepad != null)
                    {
                        // Используем последнюю позицию мыши или цент экрана
                        return new Vector2(Screen.width / 2, Screen.height / 2);
                    }
                    break;
            }
        }

        // Фолбэк на старый Input (для совместимости в редакторе)
#if UNITY_EDITOR
        return Input.mousePosition;
#else
        return Vector2.zero;
#endif
    }

    // Инициализация призрака с префабом
    public void InitializeWithBuilding(Building buildingPrefab, BuildGridManager gridManager = null)
    {
        _buildingPrefab = buildingPrefab;

        if (gridManager != null)
        {
            _gridManager = gridManager;
        }

        // Копируем меш из префаба
        MeshFilter prefabMeshFilter = buildingPrefab.GetComponent<MeshFilter>();
        MeshFilter ghostMeshFilter = GetComponent<MeshFilter>();

        if (prefabMeshFilter != null && ghostMeshFilter != null)
        {
            ghostMeshFilter.mesh = prefabMeshFilter.sharedMesh;
        }
        else
        {
            // Если меша нет, создаем простой куб
            if (ghostMeshFilter == null)
                ghostMeshFilter = gameObject.AddComponent<MeshFilter>();

            ghostMeshFilter.mesh = CreateSimpleMesh(buildingPrefab.SizeX, buildingPrefab.SizeY);
        }

        // Добавляем MeshRenderer если нет
        if (_meshRenderer == null)
        {
            _meshRenderer = gameObject.AddComponent<MeshRenderer>();
            SetupVisuals();
        }

        // Копируем масштаб
        transform.localScale = buildingPrefab.transform.localScale;

        // Активируем
        gameObject.SetActive(true);

        Debug.Log($"Призрак инициализирован для здания: {buildingPrefab.BuildingName}");
    }

    // Создание простого меша для призрака
    private Mesh CreateSimpleMesh(int sizeX, int sizeY)
    {
        Mesh mesh = new Mesh();

        float width = sizeX;
        float height = sizeY;

        Vector3[] vertices = new Vector3[]
        {
            new Vector3(0, 0, 0),
            new Vector3(width, 0, 0),
            new Vector3(0, 0, height),
            new Vector3(width, 0, height)
        };

        int[] triangles = new int[]
        {
            0, 2, 1,
            2, 3, 1
        };

        Vector2[] uv = new Vector2[]
        {
            new Vector2(0, 0),
            new Vector2(1, 0),
            new Vector2(0, 1),
            new Vector2(1, 1)
        };

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uv;
        mesh.RecalculateNormals();

        return mesh;
    }

    // Получение информации о текущей позиции
    public string GetPositionInfo()
    {
        if (!IsActive || _buildingPrefab == null)
            return "Призрак не активен";

        return $"Здание: {_buildingPrefab.BuildingName}, " +
               $"Позиция: [{_currentGridX},{_currentGridY}], " +
               $"Статус: {(_isValidPosition ? "Можно разместить" : "Нельзя разместить")}";
    }

    // Сброс состояния
    public void ResetGhost()
    {
        _currentGridX = -1;
        _currentGridY = -1;
        _isValidPosition = false;
        gameObject.SetActive(false);
    }

    // Рисуем Gizmos для отладки
    private void OnDrawGizmosSelected()
    {
        if (!IsActive || _buildingPrefab == null) return;

        // Рисуем контур области размещения
        Gizmos.color = _isValidPosition ? Color.green : Color.red;

        Vector3 center = transform.position;
        Vector3 size = new Vector3(
            _buildingPrefab.SizeX * (_gridManager?.CellSize ?? 1f),
            0.1f,
            _buildingPrefab.SizeY * (_gridManager?.CellSize ?? 1f)
        );

        Gizmos.DrawWireCube(center, size);

        // Показываем координаты сетки
#if UNITY_EDITOR
        UnityEditor.Handles.Label(center + Vector3.up, $"[{_currentGridX},{_currentGridY}]");
#endif
    }
}