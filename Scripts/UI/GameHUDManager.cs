using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class GameHUDManager : MonoBehaviour
{
    [Header("Player References")]
    private PlayerData _playerData;
    [SerializeField] private PhaseManager _phaseManager;

    [Header("Resource Displays")]
    [SerializeField] private TMP_Text _chestText;
    [SerializeField] private TMP_Text _woodText;
    [SerializeField] private TMP_Text _stoneText;
    [SerializeField] private TMP_Text _foodText;
    [SerializeField] private TMP_Text _workerText;
    [SerializeField] private TMP_Text _swordsText;
    [SerializeField] private TMP_Text _shieldText;
    [SerializeField] private TMP_Text _skullsText;
    [SerializeField] private TMP_Text _hummerText;
    [SerializeField] private TMP_Text _featherText;
    [SerializeField] private TMP_Text _knowledgeText;
    [SerializeField] private TMP_Text _victoryPointText;


    [Header("Population Display")]
    [SerializeField] private TMP_Text _workersText;
    [SerializeField] private Image _workersIcon;
    [SerializeField] private GameObject _workersWarning;

    [Header("Phase Display")]
    [SerializeField] private TMP_Text _phaseText;
    [SerializeField] private Image _phaseIcon;
    [SerializeField] private Sprite[] _phaseIcons;

    [Header("Colors")]
    [SerializeField] private Color _normalColor = Color.white;
    [SerializeField] private Color _warningColor = Color.red;
    [SerializeField] private Color _positiveColor = Color.green;

    private void Start()
    {
        Initialize();
    }

    private void Initialize()
    {
        _playerData = PlayerData.Instance;

        if (_playerData == null)
        {
            _playerData = FindFirstObjectByType<DiceManager>()?.PlayerData;
        }

        if (_phaseManager == null)
        {
            _phaseManager = FindFirstObjectByType<PhaseManager>();
        }

        if (_playerData != null)
        {
            // Подписываемся на события изменения данных
            _playerData.OnDataChanged += UpdateAllUI;
        }

        if (_phaseManager != null)
        {
            // Подписываемся на события смены фаз
            _phaseManager.OnPhaseStarted.AddListener(OnPhaseChanged);
        }

        UpdateAllUI();
    }

    private void UpdateAllUI()
    {
        if (_playerData == null) return;

        // Обновляем ресурсы
        UpdateResourceText(_chestText, _playerData.Chest);
        UpdateResourceText(_woodText, _playerData.Wood);
        UpdateResourceText(_stoneText, _playerData.Stone);
        UpdateResourceText(_foodText, _playerData.Food);
        UpdateResourceText(_workerText, _playerData.TotalWorkers);
        UpdateResourceText(_swordsText, _playerData.Sword);
        UpdateResourceText(_shieldText, _playerData.Shield);
        UpdateResourceText(_skullsText, _playerData.Skull);
        UpdateResourceText(_hummerText, _playerData.Hummer);
        UpdateResourceText(_featherText, _playerData.Feather);
        UpdateResourceText(_knowledgeText, _playerData.Knowledge);
        UpdateResourceText(_victoryPointText, _playerData.VictoryPoints);

        // Обновляем информацию о населении
        UpdatePopulationUI();
    }

    private void UpdateResourceText(TMP_Text textElement, int value, string prefix = "")
    {
        if (textElement != null)
        {
            textElement.text = $"{prefix}{value}";

            // Подсветка если ресурсов мало
            if (value < 0)
            {
                textElement.color = _warningColor;
            }
            else if (value >= 5)
            {
                textElement.color = _positiveColor;
            }
            else
            {
                textElement.color = _normalColor;
            }
        }
    }

    private void UpdatePopulationUI()
    {
        if (_workersText != null)
        {
            _workersText.text = $"{_playerData.TotalWorkers}";

            // Проверяем, хватит ли еды на следующий раунд
            bool hasEnoughFood = _playerData.Food >= _playerData.FoodRequired;
            _workersText.color = hasEnoughFood ? _normalColor : _warningColor;
        }

        if (_workersWarning != null)
        {
            bool hasEnoughFood = _playerData.Food >= _playerData.FoodRequired;
            _workersWarning.SetActive(!hasEnoughFood);
        }
    }

    private void OnPhaseChanged(GamePhase newPhase)
    {
        if (_phaseText != null)
        {
            _phaseText.text = GetPhaseName(newPhase);
        }

        if (_phaseIcon != null && _phaseIcons != null && _phaseIcons.Length > (int)newPhase)
        {
            _phaseIcon.sprite = _phaseIcons[(int)newPhase];
        }
    }

    private string GetPhaseName(GamePhase phase)
    {
        switch (phase)
        {
            case GamePhase.Roll: return "БРОСОК";
            case GamePhase.Collecting: return "СБОР";
            case GamePhase.Upkeep: return "СОДЕРЖАНИЕ";
            case GamePhase.Disaster: return "БЕДСТВИЯ";
            case GamePhase.Construction: return "СТРОИТЕЛЬСТВО";
            case GamePhase.Raid: return "НАБЕГ";
            case GamePhase.EndRound: return "КОНЕЦ РАУНДА";
            default: return "ИГРА";
        }
    }

    // Метод для обновления UI извне
    public void ForceUpdateUI()
    {
        UpdateAllUI();
    }

    private void OnDestroy()
    {
        // Отписываемся от событий
        if (_playerData != null)
        {
            _playerData.OnDataChanged -= UpdateAllUI;
        }

        if (_phaseManager != null)
        {
            _phaseManager.OnPhaseStarted.RemoveListener(OnPhaseChanged);
        }
    }

    // Метод для тестирования
    [ContextMenu("Тест: Добавить жителя")]
    private void TestAddWorker()
    {
        if (_playerData != null)
        {
            _playerData.AddWorker(DiceType.Farmer);
            UpdateAllUI();
        }
    }

    [ContextMenu("Тест: Потратить еду")]
    private void TestSpendFood()
    {
        if (_playerData != null)
        {
            _playerData.Food -= 2;
            UpdateAllUI();
        }
    }
}