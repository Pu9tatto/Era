using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class DiceInputHandler : MonoBehaviour
{
    [Header("Input Actions")]
    [SerializeField] private InputActionReference _rollAction;
    [SerializeField] private InputActionReference _selectAction;
    [SerializeField] private InputActionReference _cancelAction;

    [Header("Настройки")]
    [SerializeField] private float _raycastDistance = 100f;
    [SerializeField] private LayerMask _diceLayerMask = ~0;

    private DiceSelectionSystem _selectionSystem;
    private DiceRollSystem _rollSystem;
    private Camera _mainCamera;
    private bool _isInitialized = false;

    public void Initialize(
        DiceSelectionSystem selectionSystem,
        DiceRollSystem rollSystem,
        Camera camera = null)
    {
        _selectionSystem = selectionSystem;
        _rollSystem = rollSystem;
        _mainCamera = camera ?? Camera.main;

        SetupInputActions();
        _isInitialized = true;
    }

    private void SetupInputActions()
    {
        if (_rollAction != null)
        {
            _rollAction.action.Enable();
            _rollAction.action.performed += OnRollAction;
        }

        if (_selectAction != null)
        {
            _selectAction.action.Enable();
            _selectAction.action.performed += OnSelectAction;
        }

        if (_cancelAction != null)
        {
            _cancelAction.action.Enable();
            _cancelAction.action.performed += OnCancelAction;
        }
    }

    private void OnRollAction(InputAction.CallbackContext context)
    {
        if (!_isInitialized || _rollSystem == null) return;
        if (_rollSystem.IsRolling) return;

        _rollSystem.PerformRoll();
    }

    private void OnSelectAction(InputAction.CallbackContext context)
    {
        if (!_isInitialized || _selectionSystem == null || _rollSystem == null) return;
        if (_rollSystem.IsRolling || _selectionSystem.IsFinalized) return;

        Vector2 screenPosition = Mouse.current.position.ReadValue();

        // Проверяем, не кликнули ли по UI
        if (EventSystem.current.IsPointerOverGameObject())
            return;

        HandleScreenPosition(screenPosition);
    }

    private void OnCancelAction(InputAction.CallbackContext context)
    {
        if (!_isInitialized || _selectionSystem == null) return;

        _selectionSystem.ClearSelection();
    }

    public void HandleScreenPosition(Vector2 screenPosition)
    {
        if (_mainCamera == null || _selectionSystem == null) return;

        Ray ray = _mainCamera.ScreenPointToRay(screenPosition);
        if (Physics.Raycast(ray, out var hit, _raycastDistance, _diceLayerMask))
        {
            Debug.Log(hit.collider.gameObject.name);
            _selectionSystem.HandleRaycastHit(hit);
        }
    }

    private void OnDestroy()
    {
        Cleanup();
    }

    private void Cleanup()
    {
        if (_rollAction != null)
        {
            _rollAction.action.performed -= OnRollAction;
        }

        if (_selectAction != null)
        {
            _selectAction.action.performed -= OnSelectAction;
        }

        if (_cancelAction != null)
        {
            _cancelAction.action.performed -= OnCancelAction;
        }
    }
}