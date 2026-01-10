using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DiceRollSettings
{
    public int diceCount = 5;
    public float throwForce = 10f;
    public float torqueForce = 5f;
    public float spawnHeight = 2f;
    public Vector2 spawnAreaSize = new Vector2(3f, 2f);
    public float delayBetweenThrows = 0.15f;
    public float stopCheckDelay = 0.5f;
    public float stopTimeout = 10f;
}

public class DiceRollSystem : MonoBehaviour
{

    [Header("Настройки")]
    [SerializeField] private DiceRollSettings _settings = new DiceRollSettings();

    [Header("Референсы")]
    [SerializeField] private Transform _diceSpawnCenter;
    [SerializeField] private DicePool _dicePool;

    private List<DicePrefab> _activeDice = new List<DicePrefab>();
    private Coroutine _rollCoroutine;
    private bool _isFirstFrowed = false;
    private bool _isRolling = false;
    private PlayerData _playerData;
    private List<DiceType> _dices;

    // События
    public event System.Action<List<DicePrefab>> OnRollStarted;
    public event System.Action<List<DicePrefab>> OnRollComplete;
    public event System.Action<float> OnRollProgress; // 0-1

    public bool IsFirstThrowed => _isFirstFrowed;
    public bool IsRolling => _isRolling;
    public IReadOnlyList<DicePrefab> ActiveDice => _activeDice;
    public DiceRollSettings Settings => _settings;

    private void Awake()
    {
        ValidateReferences();
    }

    private void ValidateReferences()
    {
        if (_dicePool == null)
        {
            _dicePool = GetComponent<DicePool>();
        }

        if (_diceSpawnCenter == null)
        {
            var spawnObj = new GameObject("DiceSpawnCenter");
            _diceSpawnCenter = spawnObj.transform;
            _diceSpawnCenter.position = new Vector3(0, 2, 0);
        }
    }

    public void Initialize(DicePool pool = null, Transform spawnCenter = null)
    {
        if (pool != null) _dicePool = pool;
        if (spawnCenter != null) _diceSpawnCenter = spawnCenter;
        _playerData = PlayerData.Instance;
        _dices = _playerData.Workers;

        ValidateReferences();
    }

    public void Reset()
    {
        _isFirstFrowed = true;
    }

    public Coroutine PerformRoll(int diceCount = -1)
    {
        if (_isRolling) return null;

        if (diceCount > 0)
        {
            _settings.diceCount = Mathf.Clamp(diceCount, 1, 20);
        }

        ReturnAllDiceToPool();

        _rollCoroutine = StartCoroutine(RollRoutine());
        return _rollCoroutine;
    }

    public Coroutine PerformReroll(List<DicePrefab> diceToReroll, RerollSettings rerollSettings)
    {
        if (_isRolling || diceToReroll == null || diceToReroll.Count == 0) return null;

        _rollCoroutine = StartCoroutine(RerollRoutine(diceToReroll, rerollSettings));
        return _rollCoroutine;
    }

    private IEnumerator RollRoutine()
    {
        _isFirstFrowed = false;
        _isRolling = true;
        _activeDice.Clear();

        OnRollStarted?.Invoke(_activeDice);

        yield return SpawnAndThrowDice();

        yield return new WaitForSeconds(_settings.stopCheckDelay);
        yield return WaitForDiceToStop();

        _isRolling = false;
        OnRollComplete?.Invoke(_activeDice);
    }

    private IEnumerator RerollRoutine(List<DicePrefab> diceToReroll, RerollSettings rerollSettings)
    {
        _isRolling = true;

        OnRollStarted?.Invoke(diceToReroll);

        yield return RerollSelectedDice(diceToReroll, rerollSettings);

        yield return new WaitForSeconds(_settings.stopCheckDelay);

        yield return WaitForDiceToStop();

        _isRolling = false;
        OnRollComplete?.Invoke(_activeDice);
    }

    private IEnumerator SpawnAndThrowDice()
    {
        int spawnPosition = 0;

        foreach(var dice in _dices)
        {

            Vector3 spawnPos = CalculateSpawnPosition(spawnPosition);

            var diceTemplate = _dicePool.GetDice(dice);
            if (diceTemplate == null)
            {
                Debug.LogError("DiceRollSystem: Не удалось получить кубик из пула");
                continue;
            }

            diceTemplate.transform.position = spawnPos;
            diceTemplate.transform.rotation = Random.rotation;
            diceTemplate.gameObject.SetActive(true);
            diceTemplate.Initialize();

            _activeDice.Add(diceTemplate);

            ApplyThrowForces(diceTemplate);

            OnRollProgress?.Invoke((float)(spawnPosition + 1) / _settings.diceCount);
            spawnPosition++;

            yield return new WaitForSeconds(_settings.delayBetweenThrows);            
        }
    }

    private IEnumerator RerollSelectedDice(List<DicePrefab> diceToReroll, RerollSettings rerollSettings)
    {
        foreach (var dice in diceToReroll)
        {
            if (dice == null || dice.IsLocked) continue;

            dice.transform.position += Vector3.up * 0.5f;
            dice.transform.rotation = Random.rotation;

            ApplyRerollForces(dice, rerollSettings);

            yield return new WaitForSeconds(0.1f);
        }
    }

    private void ApplyThrowForces(DicePrefab dice)
    {
        Vector3 force = new Vector3(
            Random.Range(-1f, 1f),
            Random.Range(0.3f, 0.7f),
            Random.Range(-1f, 1f)
        ).normalized * _settings.throwForce;

        Vector3 torque = new Vector3(
            Random.Range(-1f, 1f),
            Random.Range(-1f, 1f),
            Random.Range(-1f, 1f)
        ).normalized * _settings.torqueForce;

        dice.ApplyForce(force, torque);
    }

    private void ApplyRerollForces(DicePrefab dice, RerollSettings settings)
    {
        Vector3 force = new Vector3(
            Random.Range(-0.5f, 0.5f),
            Random.Range(0.5f, 1f),
            Random.Range(-0.5f, 0.5f)
        ).normalized * settings.rerollForce;

        Vector3 torque = new Vector3(
            Random.Range(-1f, 1f),
            Random.Range(-1f, 1f),
            Random.Range(-1f, 1f)
        ).normalized * settings.rerollTorque;

        dice.ApplyForce(force, torque);
    }

    private Vector3 CalculateSpawnPosition(int index)
    {
        Vector3 center = _diceSpawnCenter.position;

        int gridSize = Mathf.CeilToInt(Mathf.Sqrt(_settings.diceCount));
        int x = index % gridSize;
        int z = index / gridSize;

        float spacing = 0.5f;
        float offsetX = (x - (gridSize - 1) * 0.5f) * spacing;
        float offsetZ = (z - (gridSize - 1) * 0.5f) * spacing;

        return center + new Vector3(
            offsetX + Random.Range(-0.1f, 0.1f),
            _settings.spawnHeight + Random.Range(0f, 0.5f),
            offsetZ + Random.Range(-0.1f, 0.1f)
        );
    }

    private IEnumerator WaitForDiceToStop()
    {
        bool allStopped = false;
        float startTime = Time.time;

        while (!allStopped && Time.time - startTime < _settings.stopTimeout)
        {
            allStopped = true;

            foreach (var dice in _activeDice)
            {
                if (dice == null || !dice.gameObject.activeInHierarchy)
                    continue;

                if (!dice.IsStopped)
                {
                    allStopped = false;
                    break;
                }
            }

            if (!allStopped)
            {
                OnRollProgress?.Invoke(Mathf.Clamp01((Time.time - startTime) / _settings.stopTimeout));
                yield return null;
            }
        }

        if (!allStopped)
        {
            Debug.LogWarning("DiceRollSystem: Таймаут ожидания остановки кубиков");
        }
    }

    public void ReturnAllDiceToPool()
    {
        foreach (var dice in _activeDice)
        {
            if (dice != null)
            {
                dice.ResetPhysics();
                _dicePool.ReturnDice(dice);
            }
        }

        _activeDice.Clear();
    }

    public void StopRoll()
    {
        if (_rollCoroutine != null)
        {
            StopCoroutine(_rollCoroutine);
            _rollCoroutine = null;
        }

        _isRolling = false;
    }

    public void SetDiceCount(int count)
    {
        if (_isRolling)
        {
            Debug.LogWarning("Нельзя менять количество кубиков во время броска");
            return;
        }

        _settings.diceCount = Mathf.Clamp(count, 1, 20);
    }

    private void OnDestroy()
    {
        StopRoll();
        ReturnAllDiceToPool();
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (_diceSpawnCenter != null)
        {
            Gizmos.color = new Color(0, 1, 0, 0.3f);
            Gizmos.DrawCube(
                _diceSpawnCenter.position,
                new Vector3(_settings.spawnAreaSize.x, 0.1f, _settings.spawnAreaSize.y)
            );

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(_diceSpawnCenter.position, 0.5f);
        }
    }
#endif
}