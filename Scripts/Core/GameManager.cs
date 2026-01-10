// GameManager.cs
using UnityEngine;

public class GameManager : MonoBehaviour
{
    private static GameManager _instance;
    public static GameManager Instance => _instance;

    [SerializeField] private PlayerData _playerData;
    public PlayerData PlayerData => _playerData;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        if (_playerData == null)
        {
            _playerData = new PlayerData();
            Debug.Log("GameManager: Создан новый PlayerData");
        }
    }

    // Методы для доступа к данным
    public int GetSkulls() => _playerData.Skull;
    public void AddSkull() => _playerData.Skull++;

    [ContextMenu("Показать состояние PlayerData")]
    public void DebugPlayerData()
    {
        if (_playerData != null)
        {
            Debug.Log($"PlayerData состояние: {_playerData}");
        }
    }
}