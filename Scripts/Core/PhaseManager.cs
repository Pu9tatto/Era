using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;

public class PhaseManager : MonoBehaviour
{
    [System.Serializable]
    public class PhaseEvent : UnityEvent<GamePhase> { }

    [Header("Phase Settings")]
    [SerializeField] private GamePhase _currentPhase = GamePhase.None;
    [SerializeField] private float _phaseTransitionDelay = 0.5f;
    [SerializeField] private float _upkeepDisplayDuration = 3f;

    [Header("References")]
    [SerializeField] private DiceManager _diceManager;
    [SerializeField] private UpkeepUIManager _upkeepUI;

    [Header("Events")]
    public PhaseEvent OnPhaseStarted;
    public PhaseEvent OnPhaseEnded;

    private bool _isPhaseTransitioning = false;

    public GamePhase CurrentPhase => _currentPhase;
    public bool IsPhaseTransitioning => _isPhaseTransitioning;

    private PlayerData _playerData;
    private DiceRollSystem _rollSystem;
    private DiceSelectionSystem _selectionSystem;
    private DiceResultProcessor _resultProcessor;
    private DiceUIManager _UIManager;

    private void Start()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (_diceManager == null)
        {
            _diceManager = FindFirstObjectByType<DiceManager>();
        }

        _rollSystem = _diceManager.RollSystem;
        _selectionSystem = _diceManager.SelectionSystem;
        _resultProcessor = _diceManager.ResultProcessor;
        _UIManager = _diceManager.UIManager;

        _playerData = PlayerData.Instance;

        if (_playerData == null)
        {
            _playerData = new PlayerData();
            Debug.Log("PhaseManager: Создан новый PlayerData");
        }

        // Начинаем с фазы броска
        StartCoroutine(TransitionToPhase(GamePhase.Roll));
    }

    // Запуск следующей фазы
    public void NextPhase()
    {
        if (_isPhaseTransitioning) return;

        GamePhase nextPhase = GetNextPhase(_currentPhase);
        StartCoroutine(TransitionToPhase(nextPhase));
    }

    // Принудительный переход к фазе
    public void GoToPhase(GamePhase phase)
    {
        if (_isPhaseTransitioning) return;
        StartCoroutine(TransitionToPhase(phase));
    }

    private GamePhase GetNextPhase(GamePhase current)
    {
        switch (current)
        {
            case GamePhase.Roll: return GamePhase.Collecting;
            case GamePhase.Collecting: return GamePhase.Upkeep;
            case GamePhase.Upkeep: return GamePhase.Disaster;
            case GamePhase.Disaster: return GamePhase.Construction;
            case GamePhase.Construction: return GamePhase.Raid;
            case GamePhase.Raid: return GamePhase.EndRound;
            case GamePhase.EndRound: return GamePhase.Roll;
            default: return GamePhase.Roll;
        }
    }

    private IEnumerator TransitionToPhase(GamePhase newPhase)
    {
        _isPhaseTransitioning = true;

        // Завершаем текущую фазу
        if (_currentPhase != GamePhase.None)
        {
            OnPhaseEnded?.Invoke(_currentPhase);
            Debug.Log($"Фаза завершена: {_currentPhase}");
        }

        yield return new WaitForSeconds(_phaseTransitionDelay);

        // Начинаем новую фазу
        _currentPhase = newPhase;
        Debug.Log($"Начата фаза: {_currentPhase}");
        OnPhaseStarted?.Invoke(_currentPhase);

        // Выполняем логику фазы
        yield return StartCoroutine(ExecutePhaseLogic(newPhase));

        _isPhaseTransitioning = false;
    }

    private IEnumerator ExecutePhaseLogic(GamePhase phase)
    {
        switch (phase)
        {
            case GamePhase.Roll:
                yield return StartCoroutine(ExecuteRollPhase());
                break;
            case GamePhase.Collecting:
                yield return StartCoroutine(ExecuteCollectingPhase());
                break;
            case GamePhase.Upkeep:
                yield return StartCoroutine(ExecuteUpkeepPhase());
                break;
            case GamePhase.Disaster:
                yield return StartCoroutine(ExecuteDisasterPhase());
                break;
            case GamePhase.Construction:
                Debug.Log($"Фаза {phase} - заглушка");
                yield return new WaitForSeconds(1f);
                break;
            case GamePhase.Raid:
                Debug.Log($"Фаза {phase} - заглушка");
                yield return new WaitForSeconds(1f);
                break;
            case GamePhase.EndRound:
                yield return StartCoroutine(EndRound());
                break;
        }
    }

    private IEnumerator ExecuteRollPhase()
    {
        Debug.Log("=== ВЫПОЛНЕНИЕ ФАЗЫ БРОСКА> ===");
        _rollSystem.Reset();
        _selectionSystem.ResetRerolls();
        yield return new WaitForSeconds(1f);
        _UIManager.UpdateUI();
    }

    private IEnumerator ExecuteCollectingPhase()
    {
        Debug.Log("=== ФАЗА БРОСКА ЗАВЕРШЕНА ===");
        Debug.Log("=== ВЫПОЛНЕНИЕ ФАЗЫ СБОРА> ===");
        _selectionSystem.FinalizeSelection();
        _resultProcessor.ProcessFinalResults(new List<DicePrefab>(_rollSystem.ActiveDice));
        _UIManager.UpdateUI();
        yield return new WaitForSeconds(1f);
        Debug.Log("=== ФАЗА СБОРА ЗАВЕРШЕНА ===");
    }

    private IEnumerator ExecuteUpkeepPhase()
    {
        Debug.Log("=== ВЫПОЛНЕНИЕ ФАЗЫ СОДЕРЖАНИЯ ===");

        if (_playerData == null)
        {
            Debug.LogError("PlayerData не найден!");
            yield break;
        }

        // Выполняем фазу содержания
        var upkeepResult = _playerData.ProcessUpkeepPhase();

        // Показываем UI с результатами
        if (_upkeepUI != null)
        {
            _upkeepUI.ShowUpkeepResults(upkeepResult);
            yield return new WaitForSeconds(_upkeepDisplayDuration);
            _upkeepUI.HideUpkeepResults();
        }
        else
        {
            Debug.LogWarning("UpkeepUIManager не назначен!");
            Debug.Log(upkeepResult.ToString());
            yield return new WaitForSeconds(2f);
        }

        Debug.Log("=== ФАЗА СОДЕРЖАНИЯ ЗАВЕРШЕНА ===");
    }

    private IEnumerator ExecuteDisasterPhase()
    {
        Debug.Log("=== ВЫПОЛНЕНИЕ ФАЗЫ БЕДСТВИЙ ===");

        // Получаем DisasterPhaseManager
        var disasterManager = FindFirstObjectByType<DisasterPhaseManager>();
        if (disasterManager != null)
        {
            // Запускаем фазу бедствий
            disasterManager.ExecuteDisasterPhase();

            // Ждем немного для отображения логов
            yield return new WaitForSeconds(1f);
        }
        else
        {
            Debug.LogError("DisasterPhaseManager не найден на сцене!");
            yield return new WaitForSeconds(1f);
        }

        Debug.Log("=== ФАЗА БЕДСТВИЙ ЗАВЕРШЕНА ===");
    }

    private IEnumerator EndRound()
    {
        Debug.Log("=== КОНЕЦ РАУНДА ===");

        // Здесь можно добавить другие действия конца раунда

        yield return new WaitForSeconds(2f);
        Debug.Log("Начинаем новый раунд...");
    }
}