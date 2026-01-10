using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class UpkeepUIManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject _upkeepPanel;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _reportText;
    [SerializeField] private Image _backgroundPanel;
    [SerializeField] private Button _continueButton;

    [Header("Animation")]
    [SerializeField] private float _fadeInDuration = 0.5f;
    [SerializeField] private float _fadeOutDuration = 0.3f;
    [SerializeField] private AnimationCurve _fadeCurve;

    [Header("Colors")]
    [SerializeField] private Color _normalColor = new Color(0.1f, 0.1f, 0.1f, 0.9f);
    [SerializeField] private Color _warningColor = new Color(0.8f, 0.2f, 0.1f, 0.9f);

    private CanvasGroup _canvasGroup;

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (_upkeepPanel != null)
        {
            _canvasGroup = _upkeepPanel.GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
            {
                _canvasGroup = _upkeepPanel.AddComponent<CanvasGroup>();
            }

            _upkeepPanel.SetActive(false);
        }

        if (_continueButton != null)
        {
            _continueButton.onClick.AddListener(HideUpkeepResults);
        }
    }

    public void ShowUpkeepResults(PlayerData.UpkeepResult result)
    {
        if (_upkeepPanel == null) return;

        StopAllCoroutines();
        StartCoroutine(ShowResultsCoroutine(result));
    }

    private IEnumerator ShowResultsCoroutine(PlayerData.UpkeepResult result)
    {
        // Подготавливаем текст отчета
        string report = GenerateReportText(result);

        // Устанавливаем текст
        if (_titleText != null)
        {
            _titleText.text = "ФАЗА СОДЕРЖАНИЯ";
        }

        if (_reportText != null)
        {
            _reportText.text = report;
        }

        // Настраиваем цвет фона в зависимости от результата
        if (_backgroundPanel != null)
        {
            _backgroundPanel.color = result.starvingWorkers > 0 ? _warningColor : _normalColor;
        }

        // Показываем панель
        _upkeepPanel.SetActive(true);

        // Анимация появления
        if (_canvasGroup != null)
        {
            yield return StartCoroutine(FadeCanvasGroup(_canvasGroup, 0f, 1f, _fadeInDuration));
        }

        // Если есть кнопка продолжения, показываем ее
        if (_continueButton != null)
        {
            _continueButton.gameObject.SetActive(true);
        }
    }

    private string GenerateReportText(PlayerData.UpkeepResult result)
    {
        string report = $"<size=120%>Жителей: {result.totalWorkers}</size>\n";
        report += $"<size=120%>Нужно еды: {result.foodRequired}</size>\n";
        report += $"<size=120%>Вашей еды: {result.foodAvailable}</size>\n";
        report += "<size=120%>---</size>\n";

        if (result.foodSpent > 0)
        {
            report += $"<color=#4CAF50>Потрачено еды: {result.foodSpent}</color>\n";
        }

        if (result.starvingWorkers > 0)
        {
            report += $"<color=#F44336>Голодных жителей: {result.starvingWorkers}</color>\n";
            report += $"<color=#F44336>Потеряно победных очков: {result.victoryPointsLost}</color>\n";
        }
        else
        {
            report += "<color=#4CAF50>Все жители накормлены!</color>\n";
        }

        return report;
    }

    public void HideUpkeepResults()
    {
        if (_upkeepPanel == null || !_upkeepPanel.activeSelf) return;

        StopAllCoroutines();
        StartCoroutine(HideResultsCoroutine());
    }

    private IEnumerator HideResultsCoroutine()
    {
        // Анимация исчезновения
        if (_canvasGroup != null)
        {
            yield return StartCoroutine(FadeCanvasGroup(_canvasGroup, 1f, 0f, _fadeOutDuration));
        }

        _upkeepPanel.SetActive(false);

        // Уведомляем PhaseManager о завершении
        var phaseManager = FindFirstObjectByType<PhaseManager>();
        if (phaseManager != null)
        {
            phaseManager.NextPhase();
        }
    }

    private IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            group.alpha = Mathf.Lerp(from, to, _fadeCurve.Evaluate(t));
            yield return null;
        }

        group.alpha = to;
    }

    // Автоматическое скрытие через время
    public void AutoHideAfterDelay(float delay)
    {
        StartCoroutine(AutoHideCoroutine(delay));
    }

    private IEnumerator AutoHideCoroutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        HideUpkeepResults();
    }

    private void OnDestroy()
    {
        if (_continueButton != null)
        {
            _continueButton.onClick.RemoveListener(HideUpkeepResults);
        }
    }
}