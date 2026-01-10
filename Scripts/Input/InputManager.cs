using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputController : MonoBehaviour
{
    // Ссылка на DiceManager
    [SerializeField] private DiceManager diceManager;

    // Input Actions
    private InputAction rollAction;
    private InputAction diceCount1Action;
    private InputAction diceCount2Action;
    private InputAction diceCount3Action;

    void Awake()
    {
        // Создаем Input Action Asset
        CreateInputActions();
    }

    void CreateInputActions()
    {
        // Создаем новый набор действий
        var inputActions = new InputActionMap("DiceControls");

        // Действие для броска
        rollAction = inputActions.AddAction("Roll", binding: "<Keyboard>/space");
        rollAction.performed += ctx => diceManager?.RollSystem.PerformRoll();

        // Действия для изменения количества кубиков
        diceCount1Action = inputActions.AddAction("Set3Dice", binding: "<Keyboard>/1");
        diceCount1Action.performed += ctx => diceManager?.SetDiceCount(3);

        diceCount2Action = inputActions.AddAction("Set5Dice", binding: "<Keyboard>/2");
        diceCount2Action.performed += ctx => diceManager?.SetDiceCount(5);

        diceCount3Action = inputActions.AddAction("Set8Dice", binding: "<Keyboard>/3");
        diceCount3Action.performed += ctx => diceManager?.SetDiceCount(8);

        // Включаем все действия
        inputActions.Enable();
    }

    void OnEnable()
    {
        // Включаем действия при активации
        rollAction?.Enable();
        diceCount1Action?.Enable();
        diceCount2Action?.Enable();
        diceCount3Action?.Enable();
    }

    void OnDisable()
    {
        // Отключаем действия при деактивации
        rollAction?.Disable();
        diceCount1Action?.Disable();
        diceCount2Action?.Disable();
        diceCount3Action?.Disable();
    }
}