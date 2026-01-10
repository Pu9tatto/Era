using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(DicePool))]
public class DiceManager : MonoBehaviour
{
    [Header("Подсистемы")]
    [SerializeField] private DiceRollSystem _rollSystem;
    [SerializeField] private DiceSelectionSystem _selectionSystem;
    [SerializeField] private DiceResultProcessor _resultProcessor;
    [SerializeField] private DiceUIManager _uiManager;
    [SerializeField] private DiceInputHandler _inputHandler;

    [Header("Референсы")]
    [SerializeField] private Transform _diceSpawnCenter;
    [SerializeField] private PhaseManager _phaseManager;

    private DicePool _dicePool;
    private PlayerData _playerData;
    private bool _isInitialized = false;

    // Свойства для доступа извне
    public DiceRollSystem RollSystem => _rollSystem;
    public DiceSelectionSystem SelectionSystem => _selectionSystem;
    public DiceResultProcessor ResultProcessor => _resultProcessor;
    public DiceUIManager UIManager => _uiManager;
    public DiceInputHandler InputHandler => _inputHandler;
    public DicePool DicePool => _dicePool;
    public PlayerData PlayerData => _playerData;

    private void Awake()
    {
        Initialize();
    }

    public void Initialize()
    {
        if (_isInitialized) return;

        InitializePool();
        InitializePlayerData();
        InitializeSubsystems();
        InitializeUI();
        InitializeInput();

        _isInitialized = true;
    }

    private void InitializePool()
    {
        _dicePool = GetComponent<DicePool>();
        if (_dicePool == null)
        {
            _dicePool = gameObject.AddComponent<DicePool>();
        }
    }

    private void InitializePlayerData()
    {
        _playerData = PlayerData.Instance;
        if (_playerData == null)
        {
            _playerData = new PlayerData();
            Debug.Log("Создан новый PlayerData с начальными значениями");
        }
    }

    private void InitializeSubsystems()
    {
        // DiceRollSystem
        if (_rollSystem == null)
        {
            _rollSystem = GetComponent<DiceRollSystem>() ?? gameObject.AddComponent<DiceRollSystem>();
        }
        _rollSystem.Initialize(_dicePool, _diceSpawnCenter);

        // DiceSelectionSystem
        if (_selectionSystem == null)
        {
            _selectionSystem = GetComponent<DiceSelectionSystem>() ?? gameObject.AddComponent<DiceSelectionSystem>();
        }

        // DiceResultProcessor
        if (_resultProcessor == null)
        {
            _resultProcessor = GetComponent<DiceResultProcessor>() ?? gameObject.AddComponent<DiceResultProcessor>();
        }
        _resultProcessor.Initialize(_playerData);
    }

    private void InitializeUI()
    {
        if (_uiManager == null)
        {
            _uiManager = GetComponent<DiceUIManager>() ?? gameObject.AddComponent<DiceUIManager>();
        }

        _uiManager.Initialize(_rollSystem, _selectionSystem, _resultProcessor);
    }

    private void InitializeInput()
    {
        if (_inputHandler == null)
        {
            _inputHandler = GetComponent<DiceInputHandler>() ?? gameObject.AddComponent<DiceInputHandler>();
        }

        _inputHandler.Initialize(_selectionSystem, _rollSystem);
    }

    // Публичные методы для внешнего использования
    public void StartNewRound()
    {
        _selectionSystem.ResetRerolls();
        _selectionSystem.ResetAllDiceStates();
        _rollSystem.ReturnAllDiceToPool();
    }

    public void ForceStopRoll()
    {
        _rollSystem.StopRoll();
    }

    public void SetDiceCount(int count)
    {
        _rollSystem.SetDiceCount(count);
    }

    private void OnDestroy()
    {
        Cleanup();
    }

    private void Cleanup()
    {
        if (_rollSystem != null)
        {
            _rollSystem.ReturnAllDiceToPool();
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // Автоматическая настройка ссылок в редакторе
        if (_rollSystem == null) _rollSystem = GetComponent<DiceRollSystem>();
        if (_selectionSystem == null) _selectionSystem = GetComponent<DiceSelectionSystem>();
        if (_resultProcessor == null) _resultProcessor = GetComponent<DiceResultProcessor>();
        if (_uiManager == null) _uiManager = GetComponent<DiceUIManager>();
        if (_inputHandler == null) _inputHandler = GetComponent<DiceInputHandler>();
    }
#endif
}