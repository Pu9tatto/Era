using UnityEngine;
using System.Collections;

public class DisasterPhaseManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PhaseManager _phaseManager;

    [Header("Disaster Settings")]
    [SerializeField] private bool _autoTransition = true;
    [SerializeField] private float _phaseDelay = 1f;

    private PlayerData _playerData;

    private void Start()
    {
        Initialize();
    }

    private void Initialize()
    {
        _playerData = PlayerData.Instance;

        if (_phaseManager == null)
        {
            _phaseManager = FindFirstObjectByType<PhaseManager>();
        }

    }

    private void OnPhaseStarted(GamePhase phase)
    {
        if (phase == GamePhase.Disaster)
        {
            ExecuteDisasterPhase();
        }
    }

    public void ExecuteDisasterPhase()
    {
        Debug.Log("=== НАЧАЛО ФАЗЫ БЕДСТВИЙ ===");

        if (_playerData == null)
        {
            Debug.LogError("DisasterPhaseManager: PlayerData не найден!");
            return;
        }

        int skullCount = _playerData.Skull;

        if (skullCount <= 0)
        {
            Debug.Log("Фаза Бедствий пропущена (нет черепов)");
            CompleteDisasterPhase();
            return;
        }

        Debug.Log($"<color=orange>Обнаружено черепов: {skullCount}</color>");

        // Применяем бедствие в зависимости от количества черепов
        ApplyDisaster(skullCount);

        // Завершаем фазу
        CompleteDisasterPhase();
    }

    private void ApplyDisaster(int skullCount)
    {
        string disasterName = "";
        string disasterEffect = "";

        switch (skullCount)
        {
            case 1:
                disasterName = "Разбойники (Bandits)";
                break;

            case 2:
                disasterName = "Чума (Plague)";
                break;

            case 3:
                disasterName = "Предательство (Betrayal)";
                break;

            case 4:
                disasterName = "Пожар (Fire)";
                break;

            case 5:
                disasterName = "Атака (Attack)";
                break;

            default: // 6 и более черепов
                disasterName = "БУНТ (Revolt)";
                break;
        }

        // Выводим информацию о бедствии
        Debug.Log($"<color=red>БЕДСТВИЕ: {disasterName}!</color>");
        Debug.Log($"<color=yellow>{disasterEffect}</color>");

        // Дополнительная информация о текущем состоянии
        Debug.Log($"Текущие ресурсы: Еда={_playerData.Food}, Дерево={_playerData.Wood}, " +
                  $"Камень={_playerData.Stone}, Жители={_playerData.TotalWorkers}, Очки={_playerData.VictoryPoints}");
    }

    private void CompleteDisasterPhase()
    {
        Debug.Log("=== ФАЗА БЕДСТВИЙ ЗАВЕРШЕНА ===");

        // Сбрасываем черепы
        if (_playerData != null)
        {
            Debug.Log($"Обработано черепов: {_playerData.Skull}");
            //_playerData.ResetRoundTrackers();
        }

        // Автоматический переход к следующей фазе
        if (_autoTransition && _phaseManager != null)
        {
            StartCoroutine(TransitionToNextPhase());
        }
    }

    private IEnumerator TransitionToNextPhase()
    {
        Debug.Log($"Ожидание {_phaseDelay} секунд перед переходом...");
        yield return new WaitForSeconds(_phaseDelay);

        if (_phaseManager != null)
        {
            Debug.Log("<color=green>Переход к фазе Строительства...</color>");
            _phaseManager.NextPhase();
        }
    }

    // Метод для ручного запуска (для тестирования)
    [ContextMenu("Тест: Запустить фазу бедствий")]
    public void TestExecuteDisasterPhase()
    {
        ExecuteDisasterPhase();
    }

    [ContextMenu("Тест: Добавить черепов")]
    public void TestAddSkulls()
    {
        if (_playerData != null)
        {
            _playerData.Skull += 3;
            Debug.Log($"Добавлено 3 черепа. Теперь: {_playerData.Skull}");
        }
    }

    private void OnDestroy()
    {
        // Отписываемся от событий
        if (_phaseManager != null)
        {
            _phaseManager.OnPhaseStarted.RemoveListener(OnPhaseStarted);
        }
    }
}