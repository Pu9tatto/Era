using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class RerollSettings
{
    public int maxRerolls = 2;
    public float rerollForce = 8f;
    public float rerollTorque = 4f;
}

public class DiceSelectionSystem : MonoBehaviour
{
    [Header("Настройки")]
    [SerializeField] private RerollSettings _settings = new RerollSettings();
    [SerializeField] private bool _autoLockSkulls = true;
    [SerializeField] private DiceRollSystem _rollSystem;

    [Header("Визуальная обратная связь")]
    [SerializeField] private Material _lockedMaterial;
    [SerializeField] private Material _selectedMaterial;

    private List<DicePrefab> _availableDice = new List<DicePrefab>();
    private List<DicePrefab> _selectedDice = new List<DicePrefab>();
    private int _rerollsRemaining;
    private bool _isFinalized = false;

    // События
    public event System.Action<DicePrefab> OnDiceSelected;
    public event System.Action<DicePrefab> OnDiceDeselected;
    public event System.Action<int> OnRerollsChanged;
    public event System.Action<bool> OnFinalizedChanged;

    // Свойства
    public int RerollsRemaining
    {
        get => _rerollsRemaining;
        set
        {
            if (_rerollsRemaining != value)
            {
                _rerollsRemaining = value;
                OnRerollsChanged?.Invoke(_rerollsRemaining);
            }
        }
    }

    public bool IsFinalized
    {
        get => _isFinalized;
        set
        {
            if (_isFinalized != value)
            {
                _isFinalized = value;
                OnFinalizedChanged?.Invoke(_isFinalized);
            }
        }
    }

    public bool CanSelect => RerollsRemaining > 0 && !IsFinalized;
    public IReadOnlyList<DicePrefab> SelectedDice => _selectedDice;
    public RerollSettings Settings => _settings;

    private void Awake()
    {
        ResetRerolls();

        if (_rollSystem != null)
        {
            _rollSystem.OnRollComplete += SetAvailableDice;
            _rollSystem.OnRollStarted += OnClearSelection;
        }
    }

    public void OnClearSelection(List<DicePrefab> selectedDice)
    {
        ClearSelection();
    }

    public void SetAvailableDice(List<DicePrefab> dice)
    {
        _availableDice = new List<DicePrefab>(dice);

        if (_autoLockSkulls)
        {
            LockSkullDice();
        }
    }

    public bool TrySelectDice(DicePrefab dice)
    {
        if (!CanSelectDice(dice))
        {
            return false;
        }

        if (_selectedDice.Contains(dice))
        {
            DeselectDice(dice);
            return true;
        }
        else
        {
            SelectDice(dice);
            return true;
        }
    }

    public void SelectDice(DicePrefab dice)
    {
        if (!CanSelectDice(dice)) return;

        _selectedDice.Add(dice);
        dice.IsSelectedForReroll = true;
        OnDiceSelected?.Invoke(dice);
    }

    public void DeselectDice(DicePrefab dice)
    {
        if (dice == null) return;

        _selectedDice.Remove(dice);
        dice.IsSelectedForReroll = false;
        OnDiceDeselected?.Invoke(dice);
    }

    public void ClearSelection()
    {
        foreach (var dice in _selectedDice)
        {
            if (dice != null)
            {
                dice.IsSelectedForReroll = false;
            }
        }

        _selectedDice.Clear();
    }

    public List<DicePrefab> GetDiceForReroll()
    {
        return new List<DicePrefab>(_selectedDice);
    }

    public void ConsumeReroll()
    {
        if (RerollsRemaining > 0)
        {
            RerollsRemaining--;
        }
    }

    private bool CanSelectDice(DicePrefab dice)
    {
        if (dice == null)
        {
            Debug.Log($"<color=red>[SELECT BLOCKED]</color> Dice is null");
            return false;
        }

        if (IsFinalized)
        {
            Debug.Log($"<color=red>[SELECT BLOCKED]</color> Selection is finalized for dice: {dice.name}");
            return false;
        }

        if (RerollsRemaining <= 0)
        {
            Debug.Log($"<color=red>[SELECT BLOCKED]</color> No rerolls remaining for dice: {dice.name}");
            return false;
        }

        if (dice.IsLocked)
        {
            Debug.Log($"<color=red>[SELECT BLOCKED]</color> Dice {dice.name} is locked");
            return false;
        }

        if (!_availableDice.Contains(dice))
        {
            Debug.Log($"<color=red>[SELECT BLOCKED]</color> Dice {dice.name} is not in available dice list. " +
                      $"Available count: {_availableDice.Count}");
            return false;
        }

        Debug.Log($"<color=green>[SELECT ALLOWED]</color> Dice {dice.name} can be selected " +
                  $"Rerolls: {RerollsRemaining})");
        return true;
    }

    private void LockSkullDice()
    {
        int lockedCount = 0;

        foreach (var dice in _availableDice)
        {
            if (dice == null) continue;

            dice.LockIfContainsSkull();
            if (dice.IsLocked)
            {
                lockedCount++;
                DeselectDice(dice);
            }
        }

        Debug.Log($"Заблокировано {lockedCount} кубиков с черепами");
    }

    public void ResetRerolls()
    {
        RerollsRemaining = _settings.maxRerolls;
        IsFinalized = false;
        ClearSelection();
    }

    public void ResetAllDiceStates()
    {
        foreach (var dice in _availableDice)
        {
            if (dice != null)
            {
                dice.ResetStates();
            }
        }

        ClearSelection();
    }

    public void FinalizeSelection()
    {
        IsFinalized = true;
        ClearSelection();
    }

    public void HandleRaycastHit(RaycastHit hit)
    {
        var dice = hit.collider.GetComponent<DicePrefab>();
        if (dice != null)
        {
            TrySelectDice(dice);
        }
    }

    public void HandleInputPosition(Vector2 screenPosition)
    {
        Ray ray = Camera.main.ScreenPointToRay(screenPosition);
        if (Physics.Raycast(ray, out var hit, 100f))
        {
            HandleRaycastHit(hit);
        }
    }

    private void OnDestroy()
    {
        _rollSystem.OnRollStarted -= SetAvailableDice;
        _rollSystem.OnRollStarted -= OnClearSelection;
    }
}