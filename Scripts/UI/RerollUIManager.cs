using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RerollUIManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DiceManager _diceManager;

    [Header("UI Elements")]
    [SerializeField] private Button _initialRollButton;
    [SerializeField] private Button _rerollButton;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private Button _nextPhaseButton;

    [Header("Text Displays")]
    [SerializeField] private TMP_Text _phaseTitle;
    [SerializeField] private TMP_Text _instructionsText;
    [SerializeField] private TMP_Text _statsText;

    private void Start()
    {
        InitializeUI();
    }

    private void InitializeUI()
    {
        if (_diceManager == null)
        {
            _diceManager = FindFirstObjectByType<DiceManager>();
        }

        UpdateUI();
    }

    private void Update()
    {
        UpdateUI();
    }

    private void UpdateUI()
    {
        if (_diceManager == null) return;

        if (_initialRollButton != null)
        {
            _initialRollButton.interactable = !_diceManager.RollSystem.IsRolling;
        }

        if (_rerollButton != null)
        {
            _rerollButton.interactable = _diceManager.SelectionSystem.RerollsRemaining > 0 && !_diceManager.RollSystem.IsRolling;
        }

        if (_confirmButton != null)
        {
            _confirmButton.interactable = !_diceManager.RollSystem.IsRolling;
        }

        if (_statsText != null)
        {
            _statsText.text = $"������� ���������: {_diceManager.SelectionSystem.RerollsRemaining}";
        }
    }
}