using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public class DiceResultProcessor : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text _resultText;
    [SerializeField] private TMP_Text _statusText;
    [SerializeField] private TMP_Text _resourcesSummaryText;

    [Header("Настройки")]
    [SerializeField] private bool _autoProcessResults = true;
    [SerializeField] private bool _highlightTopFaces = true;

    private PlayerData _playerData;
    private List<FaceReward> _currentRewards = new List<FaceReward>();
    private Dictionary<ResourceType, int> _resourcesSummary = new Dictionary<ResourceType, int>();

    // События
    public event System.Action<List<FaceReward>> OnResultsCollected;
    public event System.Action<PlayerData> OnResourcesProcessed;

    // Свойства
    public IReadOnlyList<FaceReward> CurrentRewards => _currentRewards;

    public void Initialize(PlayerData playerData = null)
    {
        _playerData = PlayerData.Instance;

        if (_playerData == null)
        {
            _playerData = PlayerData.Instance ?? new PlayerData();
            _playerData.OnDataChanged += HandleDataChanged;
        }
    }

    public void CollectResults(List<DicePrefab> dices)
    {
        _currentRewards.Clear();
        _resourcesSummary.Clear();

        if (dices == null || dices.Count == 0)
        {
            UpdateStatus("Нет кубиков для обработки");
            return;
        }

        foreach (var dicePrefab in dices)
        {
            if (dicePrefab == null || !dicePrefab.gameObject.activeInHierarchy)
                continue;

            var reward = dicePrefab.GetTopFaceReward();
            _currentRewards.Add(reward);

            // Суммируем ресурсы
            if (reward.rewards != null)
            {
                foreach (var resource in reward.rewards)
                {
                    if (!_resourcesSummary.ContainsKey(resource.type))
                        _resourcesSummary[resource.type] = 0;

                    _resourcesSummary[resource.type] += resource.amount;
                }
            }

            if (_highlightTopFaces)
            {
                HighlightTopFace(dicePrefab);
            }
        }

        UpdateResultsUI();
        UpdateResourcesSummaryUI();
        OnResultsCollected?.Invoke(_currentRewards);

        if (_autoProcessResults && _playerData != null)
        {
            ProcessRewards(_currentRewards);
        }
    }


    public void ProcessRewards(List<FaceReward> rewards)
    {
        if (_playerData == null)
        {
            //Debug.LogError("DiceResultProcessor: PlayerData не назначен!");
            return;
        }

        UpdateStatus("Обрабатываем результаты броска...");

        foreach (var reward in rewards)
        {
            ProcessSingleReward(reward);
        }

        //UpdateResourceUI();
        OnResourcesProcessed?.Invoke(_playerData);

        //Debug.Log($"Ресурсы после обработки: {_playerData.GetResourcesString()}");
    }

    private void ProcessSingleReward(FaceReward reward)
    {
        if (reward.rewards == null)
            return;

        foreach (var resource in reward.rewards)
        {
            _playerData.AddResource(resource.type, resource.amount);
        }
    }

    private void UpdateResourcesSummaryUI()
    {
        if (_resourcesSummaryText == null) return;

        var sb = new StringBuilder();
        sb.AppendLine("<b>Сводка ресурсов:</b>");
        sb.AppendLine();

        foreach (var kvp in _resourcesSummary)
        {
            sb.AppendLine($"• {GetResourceDisplayName(kvp.Key)}: +{kvp.Value}");
        }

        _resourcesSummaryText.text = sb.ToString();
    }
        private string GetResourceDisplayName(ResourceType type)
    {
        return type switch
        {
            ResourceType.Wood => "Дерево",
            ResourceType.Stone => "Камень",
            ResourceType.Chest => "Сундук",
            ResourceType.Food => "Еда",
            ResourceType.Skull => "Череп",
            ResourceType.Knowledge => "Знание",
            ResourceType.Sword => "Меч",
            ResourceType.Shield => "Щит",
            ResourceType.Feather => "Перо",
            ResourceType.VictoryPoints => "Победные очки",
            _ => type.ToString()
        };
    }

    public void ProcessFinalResults(List<DicePrefab> dice)
    {
        if (dice == null || dice.Count == 0) return;

        UpdateStatus("Зачисляем финальные ресурсы...");

        if (_playerData == null)
        {
            Debug.LogError("PlayerData не назначен!");
            return;
        }

        foreach (var dicePrefab in dice)
        {
            if (dicePrefab == null) continue;

            var reward = dicePrefab.GetTopFaceReward();
            ProcessSingleReward(reward);
        }

        //UpdateResourceUI();
        Debug.Log($"Финальные ресурсы: {_playerData}");
    }

    public void ResetRoundResources()
    {
        if (_playerData != null)
        {
            _playerData.ResetRoundTrackers();
        }
    }

    private void HandleDataChanged()
    {
        //UpdateResourceUI();
    }

    /*private void UpdateResourceUI()
    {
        var uiManager = FindFirstObjectByType<ResourceUIManager>();
        if (uiManager != null)
        {
            uiManager.SetPlayerData(_playerData);
        }
    }*/

    private void HighlightTopFace(DicePrefab dice)
    {
        // Реализация подсветки верхней грани
        // Можно добавить анимацию, изменение материала и т.д.
    }

    private void UpdateResultsUI()
    {
        if (_resultText == null) return;

        var sb = new StringBuilder();
        sb.AppendLine("<b>Результаты броска:</b>");
        sb.AppendLine();

        foreach (var result in _currentRewards)
        {
            sb.AppendLine($"• {result.GetDisplayName()}");
        }

        _resultText.text = sb.ToString();
    }

    public void UpdateStatus(string message)
    {
        if (_statusText != null)
        {
            _statusText.text = message;
        }

        //Debug.Log($"[DiceResultProcessor] {message}");
    }

    public void LogResults()
    {
        var sb = new StringBuilder();
        sb.Append("Результаты: [");

        for (int i = 0; i < _currentRewards.Count; i++)
        {
            sb.Append(_currentRewards[i].GetDisplayName());
            if (i < _currentRewards.Count - 1) sb.Append(", ");
        }
        sb.Append("]");

        Debug.Log(sb.ToString());
    }

    private void OnDestroy()
    {
        if (_playerData != null)
        {
            _playerData.OnDataChanged -= HandleDataChanged;
        }
    }
}