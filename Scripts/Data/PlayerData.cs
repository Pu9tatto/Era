using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[Serializable]
public partial class PlayerData
{
    [Header("Основные ресурсы")]
    [SerializeField] private int _food;
    [SerializeField] private int _wood;
    [SerializeField] private int _stone;
    [SerializeField] private int _chest;
    [SerializeField] private int _knowledge;

    [Header("Специальные ресурсы")]
    [SerializeField] private int _swords;
    [SerializeField] private int _shield;
    [SerializeField] private int _skulls;
    [SerializeField] private int _feather;
    [SerializeField] private int _hummers;


    [Header("Очки")]
    [SerializeField] private int _victoryPoints;

    [Header("Population")]
    [SerializeField] private List<DiceType> _workers = new List<DiceType> {DiceType.Farmer, DiceType.Farmer, DiceType.Farmer, DiceType.Warrior, DiceType.Cleric, DiceType.Townsman } ;

    public List<DiceType> Workers => _workers;

    private static PlayerData _instance;
    public static PlayerData Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new PlayerData();
                Debug.Log("Создан новый экземпляр PlayerData (синглтон)");
            }
            return _instance;
        }
    }

    public static void ResetInstance()
    {
        _instance = new PlayerData();
        Debug.Log("PlayerData сброшен до начальных значений");
    }

    public PlayerData(int startFood = 3, int startWood = 2, int startStone = 1)
    {
        _chest = 0;
        _wood = startWood;
        _stone = startStone;
        _food = startFood;
        _swords = 0;
        _skulls = 0;
        _victoryPoints = 0;
    }

    // События для обновления UI
    public event Action<ResourceType, int> OnResourceChanged;
    public event Action OnDataChanged;
    public int Chest
    {
        get => _chest;
        set
        {
            _chest = Mathf.Max(0, value);
            OnResourceChanged?.Invoke(ResourceType.Chest, _chest);
            OnDataChanged?.Invoke();
        }
    }
    public int Wood
    {
        get => _wood;
        set
        {
            _wood = Mathf.Max(0, value);
            OnResourceChanged?.Invoke(ResourceType.Wood, _wood);
            OnDataChanged?.Invoke();
        }
    }
    public int Stone
    {
        get => _stone;
        set
        {
            _stone = Mathf.Max(0, value);
            OnResourceChanged?.Invoke(ResourceType.Stone, _stone);
            OnDataChanged?.Invoke();
        }
    }
    public int Food
    {
        get => _food;
        set
        {
            _food = Mathf.Max(0, value);
            OnResourceChanged?.Invoke(ResourceType.Food, _food);
            OnDataChanged?.Invoke();
        }
    }
    public int Knowledge
    {
        get => _knowledge;
        set
        {
            _knowledge = Mathf.Max(0, value);
            OnResourceChanged?.Invoke(ResourceType.Knowledge, _knowledge);
            OnDataChanged?.Invoke();
        }
    }
    public int TotalWorkers => _workers.Count;
    public int Sword
    {
        get => _swords;
        set
        {
            _swords = Mathf.Max(0, value);
            OnResourceChanged?.Invoke(ResourceType.Sword, _swords);
            OnDataChanged?.Invoke();
        }
    }
    public int Shield
    {
        get => _shield;
        set
        {
            _shield = Mathf.Max(0, value);
            OnResourceChanged?.Invoke(ResourceType.Shield, _shield);
            OnDataChanged?.Invoke();
        }
    }
    public int Skull
    {
        get => _skulls;
        set
        {
            _skulls = Mathf.Max(0, value);
            OnResourceChanged?.Invoke(ResourceType.Skull, _skulls);
            OnDataChanged?.Invoke();
        }
    }
    public int Hummer
    {
        get => _hummers;
        set
        {
            _hummers = Mathf.Max(0, value);
            OnResourceChanged?.Invoke(ResourceType.Hummer, _hummers);
            OnDataChanged?.Invoke();
        }
    }
    public int Feather
    {
        get => _feather;
        set
        {
            _feather = Mathf.Max(0, value);
            OnResourceChanged?.Invoke(ResourceType.Feather, _feather);
            OnDataChanged?.Invoke();
        }
    }
    public int VictoryPoints
    {
        get => _victoryPoints;
        set
        {
            _victoryPoints = value;
            OnResourceChanged?.Invoke(ResourceType.VictoryPoints, _victoryPoints);
            OnDataChanged?.Invoke();
        }
    }
    public int FoodRequired => _workers.Count;

    public UpkeepResult ProcessUpkeepPhase()
    {
        int foodNeeded = FoodRequired;
        int foodAvailable = Food;
        int foodToSpend = Mathf.Min(foodNeeded, foodAvailable);
        int starvingWorkers = foodNeeded - foodToSpend;

        // Результат для отображения
        var result = new UpkeepResult
        {
            totalWorkers = _workers.Count,
            foodRequired = foodNeeded,
            foodAvailable = foodAvailable,
            foodSpent = foodToSpend,
            starvingWorkers = starvingWorkers,
            victoryPointsLost = starvingWorkers
        };

        // 1. Тратим еду
        Food -= foodToSpend;

        // 2. Начисляем штраф за голодных
        if (starvingWorkers > 0)
        {
            VictoryPoints -= starvingWorkers;
            Debug.Log($"Штраф: {starvingWorkers} голодных жителей → -{starvingWorkers} победных очков");
        }

        Debug.Log($"Фаза содержания завершена. Потрачено еды: {foodToSpend}, Голодных: {starvingWorkers}");

        return result;
    }

    public struct UpkeepResult
    {
        public int totalWorkers;
        public int foodRequired;
        public int foodAvailable;
        public int foodSpent;
        public int starvingWorkers;
        public int victoryPointsLost;

        public override string ToString()
        {
            return $"Жителей: {totalWorkers}, Нужно еды: {foodRequired}, Еды доступно: {foodAvailable}, " +
                   $"Потрачено: {foodSpent}, Голодных: {starvingWorkers}, Потеряно очков: {victoryPointsLost}";
        }
    }

    public void AddResource(ResourceType type, int amount = 1)
    {
        switch (type)
        {
            case ResourceType.Chest: Chest += amount; break;
            case ResourceType.Wood: Wood += amount; break;
            case ResourceType.Stone: Stone += amount; break;
            case ResourceType.Food: Food += amount; break;
            case ResourceType.Sword: Sword += amount; break;
            case ResourceType.Shield: Shield += amount; break;
            case ResourceType.Feather: Feather += amount; break;
            case ResourceType.Skull: Skull += amount; break;
            case ResourceType.Knowledge: Knowledge += amount; break;
            case ResourceType.Hummer: Hummer += amount; break;
            default:
                Debug.LogWarning($"Неизвестный тип ресурса: {type}");
                break;
        }
    }

    // Метод для изменения количества жителей
    public void AddWorker(DiceType workerType)
    {
        _workers.Add(workerType);
        OnResourceChanged?.Invoke(ResourceType.Workers, _workers.Count);
        OnDataChanged?.Invoke();
    }

    public void RemoveWorker(DiceType workerType)
    {
        _workers.Remove(workerType);
        OnResourceChanged?.Invoke(ResourceType.Workers, _workers.Count);
        OnDataChanged?.Invoke();
    }

    // Сброс ресурсов раунда (мечи и черепа сбрасываются каждый раунд)
    public void ResetRoundTrackers()
    {
        Debug.Log("Сброс трекеров раунда...");
        int oldSwords = Sword;
        int oldSkulls = Skull;
        int oldShields = Shield;
        int oldFeathers = Feather;
        int oldHummers = Hummer;

        Sword = 0;
        Skull = 0;
        Shield = 0;
        Feather = 0;
        Hummer = 0;

        Debug.Log($"Сброшено: Мечи, Щиты, Черепа, Перья, Молотки");
    }

    public int SafeSubtractResource(ResourceType resourceType, int amount)
    {
        int currentValue = GetResourceValue(resourceType);
        int newValue = Mathf.Max(0, currentValue - amount);
        int actualLoss = currentValue - newValue;

        SetResourceValue(resourceType, newValue);

        return actualLoss;
    }

    // Вспомогательные методы
    private int GetResourceValue(ResourceType resourceType)
    {
        return resourceType switch
        {
            ResourceType.Food => Food,
            ResourceType.Wood => Wood,
            ResourceType.Stone => Stone,
            ResourceType.Chest => Chest,
            ResourceType.Knowledge => Knowledge,
            ResourceType.Sword => Sword,
            ResourceType.Shield => Shield,
            ResourceType.Feather => Feather,
            ResourceType.Skull => Skull,
            ResourceType.Hummer => Hummer,
            ResourceType.VictoryPoints => VictoryPoints,
            _ => 0
        };
    }

    private void SetResourceValue(ResourceType resourceType, int value)
    {
        switch (resourceType)
        {
            case ResourceType.Food: Food = value; break;
            case ResourceType.Wood: Wood = value; break;
            case ResourceType.Stone: Stone = value; break;
            case ResourceType.Chest: Chest = value; break;
            case ResourceType.Knowledge: Knowledge = value; break;                  
            case ResourceType.Sword: Sword = value; break;
            case ResourceType.Shield: Shield = value; break;
            case ResourceType.Feather: Feather = value; break;
            case ResourceType.Skull: Skull = value; break;
            case ResourceType.Hummer: Hummer = value; break;
            case ResourceType.VictoryPoints: VictoryPoints = value; break;
        }
    }

    // Проверка, достаточно ли ресурсов
    public bool HasEnoughResources(int chestCost = 0, int woodCost = 0, int stoneCost = 0)
    {
        return _chest >= chestCost && _wood >= woodCost && _stone >= stoneCost;
    }

    // Потратить ресурсы
    public bool SpendResources(int chestCost = 0, int woodCost = 0, int stoneCost = 0)
    {
        if (!HasEnoughResources(chestCost, woodCost, stoneCost))
            return false;

        Chest -= chestCost;
        Wood -= woodCost;
        Stone -= stoneCost;

        Debug.Log($"Потрачено: Сундуки={chestCost}, Дерево={woodCost}, Камень={stoneCost}");
        return true;
    }

    public string GetResourcesString()
    {
        return $"Еда: {Food} | Дерево: {Wood} | Камень: {Stone} | Сундук: {Chest}\n" +
               $"Знание: {Knowledge} | Мечи: {Sword} | Щиты: {Shield} | Перья: {Feather}\n" +
               $"Черепа: {Skull} | Очки: {VictoryPoints}";
    }
}