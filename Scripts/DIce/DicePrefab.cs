using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class DicePrefab : MonoBehaviour, IDice
{
    [Serializable]
    public class FaceInfo
    {
        public FaceReward reward;
        public DiceFace faceComponent;
        public Sprite faceSprite;
        [NonSerialized] public float lastHeight;
    }

    [Header("Конфигурация граней")]
    [SerializeField] private List<FaceInfo> _faces = new List<FaceInfo>();

    [SerializeField] private DiceType _diceType = DiceType.Farmer;

    [Header("Настройки")]
    [SerializeField] private Material _diceMaterial;
    [SerializeField] private Color _diceColor = Color.white;
    [SerializeField] private float _faceOffset = 0.005f;
    [SerializeField] private float _stoppedThreshold = 0.01f;

    [Header("Reroll States")]
    [SerializeField] private bool _isLocked = false;
    [SerializeField] private bool _isSelectedForReroll = false;

    [Header("Visual Feedback")]
    [SerializeField] private Material _lockedMaterial;
    [SerializeField] private Material _selectedMaterial;
    [SerializeField] private Material _defaultMaterial;
    [SerializeField] private GameObject _selectionIndicator;
    [SerializeField] private GameObject _lockIndicator;

    public IReadOnlyList<FaceInfo> Faces => _faces;
    public DiceType DiceType => _diceType;
    public bool IsStopped => CheckIfStopped();
    public FaceReward CurrentTopFaceReward => GetTopFaceReward();

    private Rigidbody _rigidbody;
    private MeshRenderer _diceRenderer;
    private bool _isInitialized = false;
    private Vector3[] _localFaceDirections = new Vector3[6];

    public event Action<bool> OnLockStateChanged;
    public event Action<bool> OnSelectionStateChanged;

    public bool IsLocked
    {
        get => _isLocked;
        set
        {
            if (_isLocked == value) return;
            _isLocked = value;
            UpdateVisualState();
            OnLockStateChanged?.Invoke(_isLocked);
        }
    }

    public bool IsSelectedForReroll
    {
        get => _isSelectedForReroll;
        set
        {
            if (_isSelectedForReroll == value) return;
            _isSelectedForReroll = value;
            UpdateVisualState();
            OnSelectionStateChanged?.Invoke(_isSelectedForReroll);
        }
    }

    private void Awake()
    {
        Initialize();
    }

    public void Initialize()
    {
        if (_isInitialized) return;

        ValidateComponents();
        SetupFaces();
        CacheLocalDirections();

        _isInitialized = true;
    }

    public void ResetStates()
    {
        _isLocked = false;
        _isSelectedForReroll = false;
        UpdateVisualState();
    }

    public void LockIfContainsSkull()
    {
        var reward = GetTopFaceReward();
        if (reward.Contains(ResourceType.Skull))
        {
            IsLocked = true;
        }
    }

    public void InitializeWithType(DiceType type, FaceReward[] faceRewards = null)
    {
        _diceType = type;

        // Инициализируем грани если предоставлены награды
        if (faceRewards != null && faceRewards.Length == _faces.Count)
        {
            InitializeFaces(faceRewards);
        }

        _isInitialized = true;
    }

    // ДОБАВЛЕНО: для инициализации граней с наградами
    public void InitializeFaces(FaceReward[] faceRewards)
    {
        if (faceRewards == null || faceRewards.Length != _faces.Count)
        {
            Debug.LogError($"DicePrefab {name}: Неверное количество наград для граней. Ожидалось {_faces.Count}, получено {faceRewards?.Length ?? 0}");
            return;
        }

        for (int i = 0; i < _faces.Count; i++)
        {
            if (_faces[i].faceComponent != null)
            {
                _faces[i].reward = faceRewards[i];
            }
        }
    }

    public void SelectForReroll()
    {
        if (_isLocked) return;
        IsSelectedForReroll = !IsSelectedForReroll;
    }

    public FaceReward GetTopFaceReward()
    {
        if (!_isInitialized || _faces == null || _faces.Count == 0)
        {
            Debug.LogError($"DicePrefab {name}: Не инициализирован или не имеет граней");
            return FaceReward.Empty;
        }

        UpdateFaceHeights();

        int topFaceIndex = 0;
        float maxHeight = _faces[0].lastHeight;

        for (int i = 1; i < _faces.Count; i++)
        {
            if (_faces[i].lastHeight > maxHeight)
            {
                maxHeight = _faces[i].lastHeight;
                topFaceIndex = i;
            }
        }

        return _faces[topFaceIndex].reward ?? FaceReward.Empty;
    }

    public void ApplyForce(Vector3 force, Vector3 torque)
    {
        if (_rigidbody == null) return;

        _rigidbody.AddForce(force, ForceMode.Impulse);
        _rigidbody.AddTorque(torque, ForceMode.Impulse);
    }

    public void ResetPhysics()
    {
        if (_rigidbody != null)
        {
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
            _rigidbody.Sleep();
        }
    }

    public void ResetPosition()
    {
        transform.rotation = Quaternion.identity;
    }

    public void SetActive(bool active)
    {
        gameObject.SetActive(active);
    }

    private void ValidateComponents()
    {
        _rigidbody = GetComponent<Rigidbody>();
        if (_rigidbody == null)
        {
            _rigidbody = gameObject.AddComponent<Rigidbody>();
        }

        ConfigureRigidbody();

        // Collider
        if (GetComponent<Collider>() == null)
        {
            var collider = gameObject.AddComponent<BoxCollider>();
            collider.size = Vector3.one * 0.95f;
        }

        // Renderer
        _diceRenderer = GetComponent<MeshRenderer>();
        if (_diceRenderer != null && _diceMaterial != null)
        {
            _diceRenderer.sharedMaterial = _diceMaterial;
            _defaultMaterial = _diceMaterial;
        }
    }

    private void ConfigureRigidbody()
    {
        _rigidbody.mass = 1f;
        _rigidbody.linearDamping = 0.5f;
        _rigidbody.angularDamping = 0.05f;
        _rigidbody.sleepThreshold = 0.001f;
        _rigidbody.maxAngularVelocity = 7f;
        _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        _rigidbody.useGravity = true;
    }

    private void SetupFaces()
    {
        if (_faces == null || _faces.Count == 0)
        {
            Debug.LogError($"DicePrefab {name}: Не настроены грани кубика!");
            return;
        }

        foreach (var faceInfo in _faces)
        {
            if (faceInfo.faceComponent == null)
            {
                Debug.LogWarning($"DicePrefab: FaceComponent отсутствует для символа {faceInfo.reward}");
                continue;
            }

            SetupFaceVisuals(faceInfo);
        }
    }

    private void SetupFaceVisuals(FaceInfo faceInfo)
    {
        var faceTransform = faceInfo.faceComponent.transform;

        // Корректируем позицию
        faceTransform.localPosition = faceTransform.localPosition.normalized * (0.5f + _faceOffset);

        // Настраиваем визуализацию
        if (faceInfo.faceSprite != null)
        {
            SetupSpriteFace(faceInfo);
        }
    }

    private void SetupSpriteFace(FaceInfo faceInfo)
    {
        var spriteObj = new GameObject("FaceSprite");
        spriteObj.transform.SetParent(faceInfo.faceComponent.transform, false);
        spriteObj.transform.localPosition = Vector3.zero;
        spriteObj.transform.localRotation = Quaternion.identity;
        spriteObj.transform.localScale = Vector3.one * 0.8f;

        var spriteRenderer = spriteObj.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = faceInfo.faceSprite;
        spriteRenderer.sortingOrder = 100;
    }

    private void CacheLocalDirections()
    {
        for (int i = 0; i < _faces.Count && i < 6; i++)
        {
            if (_faces[i].faceComponent != null)
            {
                _localFaceDirections[i] = _faces[i].faceComponent.transform.localPosition.normalized;
            }
        }
    }

    private void UpdateVisualState()
    {
        if (_diceRenderer == null) return;

        // Выбор материала
        Material targetMaterial = _defaultMaterial;
        if (_isLocked && _lockedMaterial != null)
        {
            targetMaterial = _lockedMaterial;
        }
        else if (_isSelectedForReroll && _selectedMaterial != null)
        {
            targetMaterial = _selectedMaterial;
        }

        if (_diceRenderer.material != targetMaterial)
        {
            _diceRenderer.material = targetMaterial;
        }

        // Показать/скрыть индикаторы
        if (_selectionIndicator != null)
        {
            _selectionIndicator.SetActive(_isSelectedForReroll);
        }

        if (_lockIndicator != null)
        {
            _lockIndicator.SetActive(_isLocked);
        }
    }

    private bool CheckIfStopped()
    {
        if (_rigidbody == null || !_rigidbody.gameObject.activeInHierarchy)
            return true;

        if (_rigidbody.IsSleeping())
            return true;

        return _rigidbody.linearVelocity.sqrMagnitude < _stoppedThreshold * _stoppedThreshold &&
               _rigidbody.angularVelocity.sqrMagnitude < _stoppedThreshold * _stoppedThreshold;
    }

    private void UpdateFaceHeights()
    {
        for (int i = 0; i < _faces.Count; i++)
        {
            if (_faces[i].faceComponent != null)
            {
                // Конвертируем локальную позицию в мировую
                Vector3 worldPosition = transform.TransformPoint(_localFaceDirections[i] * 0.5f);
                _faces[i].lastHeight = worldPosition.y;
            }
        }
    }
}