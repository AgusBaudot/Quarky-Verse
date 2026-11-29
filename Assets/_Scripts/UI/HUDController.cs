using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDController : MonoBehaviour
{
    [Header("Health Medallion")]
    [SerializeField] private Image[] _heartIcons;
    [SerializeField] private Color _activeHeartColor = Color.white;
    [SerializeField] private Color _emptyHeartColor = Color.black;
    [SerializeField] private TextMeshProUGUI _healthText;

    [Header("Planck Bar")]
    [SerializeField] private Slider _planckSlider;
    [SerializeField] private Image _planckFillImage;

    [Header("Stars Counter")]
    [SerializeField] private Image[] _miniStarIcons;
    [SerializeField] private Color _collectedStarColor = Color.white;
    [SerializeField] private Color _uncollectedStarColor = new Color(0.15f, 0.15f, 0.15f, 0.85f);

    [Header("Quantum Devices")]
    [SerializeField] private Image _gogglesTimerRing;
    [SerializeField] private Image _braceletAura;
    [SerializeField] private Image _braceletIcon;
    [SerializeField] private Color _quarkyColor = new Color(1f, 0.5f, 0f);
    [SerializeField] private Color _shrodriColor = Color.cyan;

    [Header("Goggles Overlay")] [SerializeField]
    private GameObject _visorOverlay;
    [SerializeField] private Image _crosshairImage;
    [SerializeField] private Color _neutralColor = Color.white;
    [SerializeField] private Color _minorColor = Color.cyan;
    [SerializeField] private Color _majorColor = Color.red;

    private int _lastDisplayedStars = -1;

    private void OnEnable()
    {
        PlayerHealth.OnHealthChanged += UpdateHealthVisuals;
        StarCollectible.OnStarCollected += UpdateStarsVisuals;
        CharacterSwapManager.OnControlModeChanged += UpdateBraceletState;
        CollapseGlassesController.OnGlassesToggled += ToggleGogglesOverlay;
        CollapseGlassesController.OnTimerUpdated += UpdateGogglesTimer;
        CollapseGlassesController.OnTargetHovered += UpdateCrosshair;
    }

    private void Start()
    {
        SyncInitialUIState();
    }

    private void OnDisable()
    {
        PlayerHealth.OnHealthChanged -= UpdateHealthVisuals;
        StarCollectible.OnStarCollected -= UpdateStarsVisuals;
        CharacterSwapManager.OnControlModeChanged -= UpdateBraceletState;
        CollapseGlassesController.OnGlassesToggled -= ToggleGogglesOverlay;
        CollapseGlassesController.OnTimerUpdated -= UpdateGogglesTimer;
        CollapseGlassesController.OnTargetHovered -= UpdateCrosshair;
    }

    private void Update()
    {
        // Respaldo: asegura que el contador visual siempre coincida con las estrellas recogidas
        if (StarCollectible.TotalStarsCollected != _lastDisplayedStars)
        {
            UpdateStarsVisuals(StarCollectible.TotalStarsCollected);
        }
    }

    private void SyncInitialUIState()
    {
        if (PlayerHealth.Instance != null)
            UpdateHealthVisuals(PlayerHealth.Instance.CurrentHealth, PlayerHealth.Instance.MaxHealth);

        UpdateStarsVisuals(StarCollectible.TotalStarsCollected);

        // Respeta el arte original del degradado de la barra de Planck sin teñirlo
        if (_planckFillImage != null)
            _planckFillImage.color = Color.white;

        CharacterSwapManager swapManager = FindObjectOfType<CharacterSwapManager>();
        if (swapManager != null)
            UpdateBraceletState(swapManager.CurrentMode);

        ToggleGogglesOverlay(false);
        UpdateCrosshair(null);
    }

    private void UpdateHealthVisuals(int current, int max)
    {
        if (_healthText != null)
            _healthText.text = $"{current} / {max} HP";

        if (_heartIcons == null || _heartIcons.Length == 0) return;

        float healthPerHeart = (float)max / _heartIcons.Length;
        for (int i = 0; i < _heartIcons.Length; i++)
        {
            if (_heartIcons[i] == null) continue;
            bool hasHeart = current > (i * healthPerHeart);
            _heartIcons[i].enabled = true;
            _heartIcons[i].color = hasHeart ? _activeHeartColor : _emptyHeartColor;
        }
    }

    private void UpdateStarsVisuals(int totalCollected)
    {
        _lastDisplayedStars = totalCollected;

        if (_miniStarIcons == null || _miniStarIcons.Length == 0) return;

        for (int i = 0; i < _miniStarIcons.Length; i++)
        {
            if (_miniStarIcons[i] == null) continue;
            bool isCollected = i < totalCollected;
            _miniStarIcons[i].enabled = true;
            _miniStarIcons[i].color = isCollected ? _collectedStarColor : _uncollectedStarColor;
        }
    }

    private void UpdateBraceletState(ControlMode mode)
    {
        bool isShrodri = mode == ControlMode.Shrodri;
        Color activeColor = isShrodri ? _shrodriColor : _quarkyColor;

        if (_braceletAura != null)
            _braceletAura.color = activeColor;
    }

    private void ToggleGogglesOverlay(bool isActive)
    {
        if (_visorOverlay != null)
            _visorOverlay.SetActive(isActive);

        if (!isActive && _gogglesTimerRing != null)
            _gogglesTimerRing.fillAmount = 1f;
    }

    private void UpdateGogglesTimer(float percentage)
    {
        if (_gogglesTimerRing != null)
            _gogglesTimerRing.fillAmount = Mathf.Clamp01(percentage);
    }

    private void UpdateCrosshair(QuantumObjectRole? role)
    {
        if (_crosshairImage == null) return;

        if (role == null || role == QuantumObjectRole.Decorative)
        {
            _crosshairImage.color = _neutralColor;
            return;
        }

        _crosshairImage.color = role == QuantumObjectRole.PuzzleObject ? _minorColor : _majorColor;
    }
}