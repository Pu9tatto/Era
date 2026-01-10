using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DiceUIManager : MonoBehaviour
{
    [Header("Основные UI элементы")]
    [SerializeField] private Button _rollButton;
    [SerializeField] private Button _rerollButton;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private TMP_Text _rerollsRemainingText;
    [SerializeField] private TMP_Text _rerollHintText;
    [SerializeField] private TMP_Text _statusText;
    [SerializeField] private TMP_Text _resultText;

    [Header("Настройки")]
    [SerializeField] private string _initialHint = "Выполните начальный бросок";
    [SerializeField] private string _selectionHint = "Выберите кубики для переброса";
    [SerializeField] private string _noRerollsHint = "Попытки переброса закончились";
    [SerializeField] private string _finalizedHint = "Бросок завершен";

    private DiceRollSystem _rollSystem;
    private DiceSelectionSystem _selectionSystem;
    private DiceResultProcessor _resultProcessor;

    public void Initialize(
        DiceRollSystem rollSystem,
        DiceSelectionSystem selectionSystem,
        DiceResultProcessor resultProcessor)
    {
        _rollSystem = rollSystem;
        _selectionSystem = selectionSystem;
        _resultProcessor = resultProcessor;

        SetupEventListeners();
        UpdateUI();
    }

    private void SetupEventListeners()
    {
        if (_rollButton != null)
        {
            _rollButton.onClick.RemoveAllListeners();
            _rollButton.onClick.AddListener(OnRollButtonClicked);
        }

        if (_rerollButton != null)
        {
            _rerollButton.onClick.RemoveAllListeners();
            _rerollButton.onClick.AddListener(OnRerollButtonClicked);
        }

        if (_confirmButton != null)
        {
            _confirmButton.onClick.RemoveAllListeners();
            _confirmButton.onClick.AddListener(OnConfirmButtonClicked);
        }

        if (_selectionSystem != null)
        {
            _selectionSystem.OnRerollsChanged += OnRerollsChanged;
            _selectionSystem.OnFinalizedChanged += OnFinalizedChanged;
        }

        if (_rollSystem != null)
        {
            _rollSystem.OnRollStarted += OnRollStarted;
            _rollSystem.OnRollComplete += OnRollComplete;
        }
    }

    private void OnRollButtonClicked()
    {
        if (_rollSystem != null && !_rollSystem.IsRolling)
        {
            _rollSystem.PerformRoll();
        }
    }

    private void OnRerollButtonClicked()
    {
        if (_selectionSystem != null &&
            _selectionSystem.CanSelect &&
            _selectionSystem.SelectedDice.Count > 0 &&
            _rollSystem != null && !_rollSystem.IsRolling)
        {
            _selectionSystem.ConsumeReroll();
            _rollSystem.PerformReroll(
                _selectionSystem.GetDiceForReroll(),
                _selectionSystem.Settings
            );
        }
    }

    private void OnConfirmButtonClicked()
    {
        if (_selectionSystem != null && !_selectionSystem.IsFinalized)
        {
            _selectionSystem.FinalizeSelection();

            if (_resultProcessor != null && _rollSystem != null)
            {
                _resultProcessor.ProcessFinalResults(new List<DicePrefab>(_rollSystem.ActiveDice));
            }
        }
        
    }

    private void OnRerollsChanged(int remaining)
    {
        UpdateUI();
    }

    private void OnFinalizedChanged(bool isFinalized)
    {
        UpdateUI();
    }

    private void OnRollStarted(List<DicePrefab> dice)
    {
        UpdateUI();
    }

    private void OnRollComplete(List<DicePrefab> dice)
    {
        UpdateUI();
    }

    public void UpdateUI()
    {
        UpdateRerollUI();
        UpdateButtons();
        UpdateHint();
    }

    private void UpdateRerollUI()
    {
        if (_rerollsRemainingText != null && _selectionSystem != null)
        {
            _rerollsRemainingText.text =
                $"Перебросы: {_selectionSystem.RerollsRemaining}/{_selectionSystem.Settings.maxRerolls}";
        }
    }

    private void UpdateButtons()
    {
        bool isRolling = _rollSystem != null && _rollSystem.IsRolling;
        bool canSelect = _selectionSystem != null && _selectionSystem.CanSelect;
        bool hasSelection = _selectionSystem != null && _selectionSystem.SelectedDice.Count > 0;
        bool isFinalized = _selectionSystem != null && _selectionSystem.IsFinalized;

        if (_rollButton != null)
        {
            _rollButton.interactable = !isRolling && !isFinalized;
        }

        if (_rerollButton != null)
        {
            _rerollButton.interactable = !isRolling && canSelect && hasSelection;
        }

        if (_confirmButton != null)
        {
            _confirmButton.interactable = !isRolling && !isFinalized && canSelect;
        }
    }

    private void UpdateHint()
    {
        if (_rerollHintText == null) return;

        if (_rollSystem != null && _rollSystem.IsRolling)
        {
            _rerollHintText.text = "Идет бросок...";
        }
        else if (_selectionSystem == null)
        {
            _rerollHintText.text = _initialHint;
        }
        else if (_selectionSystem.IsFinalized)
        {
            _rerollHintText.text = _finalizedHint;
        }
        else if (_selectionSystem.RerollsRemaining <= 0)
        {
            _rerollHintText.text = _noRerollsHint;
        }
        else
        {
            _rerollHintText.text = _selectionHint;
            if (_selectionSystem.SelectedDice.Count > 0)
            {
                _rerollHintText.text += $" (выбрано: {_selectionSystem.SelectedDice.Count})";
            }
        }
    }

    public void UpdateStatus(string message)
    {
        if (_statusText != null)
        {
            _statusText.text = message;
        }
    }

    public void UpdateResults(string results)
    {
        if (_resultText != null)
        {
            _resultText.text = results;
        }
    }

    private void OnDestroy()
    {
        if (_selectionSystem != null)
        {
            _selectionSystem.OnRerollsChanged -= OnRerollsChanged;
            _selectionSystem.OnFinalizedChanged -= OnFinalizedChanged;
        }

        if (_rollSystem != null)
        {
            _rollSystem.OnRollStarted -= OnRollStarted;
            _rollSystem.OnRollComplete -= OnRollComplete;
        }
    }
}