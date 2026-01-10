using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Rendering.STP;

[RequireComponent(typeof(DiceManager))]
public class DicePool : MonoBehaviour
{
    [System.Serializable]
    public class PoolConfig
    {
        public DiceType diceType;
        public DicePrefab diceTemplate;
        public int initialPoolSize = 10;
        public int maxPoolSize = 50;
        public bool autoPrewarm = true;
    }

    [Header("Настройки пула")]
    [SerializeField] private List<PoolConfig> _poolConfigs = new List<PoolConfig>();

    [Header("Состояние")]
    [SerializeField] private int _activeCount = 0;
    [SerializeField] private int _availableCount = 0;

    private Dictionary<DiceType, Queue<DicePrefab>> _availableDice = new Dictionary<DiceType, Queue<DicePrefab>>();
    private Dictionary<DiceType, List<DicePrefab>> _allDice = new Dictionary<DiceType, List<DicePrefab>>();
    private Dictionary<DiceType, Transform> _poolContainers = new Dictionary<DiceType, Transform>();
    private bool _isInitialized = false;

    public int ActiveCount => _activeCount;
    public int AvailableCount => _availableCount;
    public int TotalCount => _allDice.Count;

    private void Awake()
    {
        Initialize();
    }

    public void Initialize()
    {
        if (_isInitialized) return;

        // Создаем пулы для каждого типа
        foreach (var config in _poolConfigs)
        {
            if (config.diceTemplate == null)
            {
                Debug.LogError($"DicePool: Не установлен шаблон для типа {config.diceType}!");
                continue;
            }

            CreatePoolForType(config);
        }

        _isInitialized = true;
    }

    private void CreatePoolForType(PoolConfig config)
    {
        // Создаем контейнер для типа
        var container = new GameObject($"DicePool_{config.diceType}").transform;
        container.SetParent(transform);
        container.localPosition = Vector3.zero;
        _poolContainers[config.diceType] = container;

        // Инициализируем коллекции
        _availableDice[config.diceType] = new Queue<DicePrefab>();
        _allDice[config.diceType] = new List<DicePrefab>();

        // Предзагружаем кубики
        if (config.autoPrewarm)
        {
            for (int i = 0; i < config.initialPoolSize; i++)
            {
                CreateDice(config.diceType, config.diceTemplate);
            }
        }

        Debug.Log($"DicePool: Создан пул для {config.diceType} ({config.initialPoolSize} кубиков)");
    }

    private DicePrefab CreateDice(DiceType type, DicePrefab template)
    {
        var dice = Instantiate(template, _poolContainers[type]);
        dice.gameObject.SetActive(false);
        dice.name = $"{type}_Dice_{_allDice[type].Count:000}";

        // Инициализируем с типом и гранями
        FaceReward[] faces = null;

        dice.InitializeWithType(type, faces);

        _availableDice[type].Enqueue(dice);
        _allDice[type].Add(dice);

        return dice;
    }

    public DicePrefab GetDice(DiceType type)
    {
        if (!_isInitialized) Initialize();

        if (!_availableDice.ContainsKey(type))
        {
            Debug.LogError($"DicePool: Не найден тип кубика {type}");
            return null;
        }

        if (_availableDice[type].Count == 0)
        {
            // Ищем конфиг для создания нового кубика
            var config = _poolConfigs.Find(c => c.diceType == type);
            if (config != null && _allDice[type].Count < config.maxPoolSize)
            {
                CreateDice(type, config.diceTemplate);
            }
            else
            {
                Debug.LogWarning($"DicePool: Достигнут лимит пула для типа {type}");
                return null;
            }
        }

        var dice = _availableDice[type].Dequeue();
        dice.gameObject.SetActive(true);
        dice.ResetStates();
        dice.ResetPhysics();

        return dice;
    }

    // Получить несколько кубиков разных типов
    public List<DicePrefab> GetDiceSet(DiceType[] types)
    {
        List<DicePrefab> diceSet = new List<DicePrefab>();
        foreach (var type in types)
        {
            var dice = GetDice(type);
            if (dice != null)
            {
                diceSet.Add(dice);
            }
        }
        return diceSet;
    }

    public void ReturnDice(DicePrefab dice)
    {
        if (dice == null) return;

        dice.gameObject.SetActive(false);
        dice.transform.SetParent(_poolContainers[dice.DiceType]);
        dice.transform.localPosition = Vector3.zero;
        dice.ResetPhysics();

        var type = dice.DiceType;
        if (_availableDice.ContainsKey(type) && !_availableDice[type].Contains(dice))
        {
            _availableDice[type].Enqueue(dice);
        }
    }


    public void ReturnAll(List<DicePrefab> diceList)
    {
        foreach (var dice in diceList)
        {
            ReturnDice(dice);
        }
    }

    public void ClearPool()
    {
        foreach (var kvp in _allDice)
        {
            DiceType type = kvp.Key;
            List<DicePrefab> diceList = kvp.Value;

            Debug.Log($"Очищаем пул для типа {type}: {diceList.Count} кубиков");

            foreach (var dice in diceList)
            {
                if (dice != null)
                {
                    Destroy(dice.gameObject);
                }
            }
        }

        // Очищаем контейнеры
        foreach (var kvp in _poolContainers)
        {
            if (kvp.Value != null)
            {
                Destroy(kvp.Value.gameObject);
            }
        }

        // Сбрасываем все коллекции
        _availableDice.Clear();
        _allDice.Clear();
        _poolContainers.Clear();

        // Сбрасываем счетчики
        _isInitialized = false;
    }

    private void OnDestroy()
    {
        ClearPool();
    }

    public void LogPoolStatus()
    {
        Debug.Log($"DicePool статус: " +
                 $"Всего: {TotalCount}, " +
                 $"Активно: {ActiveCount}, " +
                 $"Доступно: {AvailableCount}");
    }
}