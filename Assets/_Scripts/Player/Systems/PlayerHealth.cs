using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance { get; private set; }
    public static event Action<int, int> OnHealthChanged;

    [Header("Health")]
    [SerializeField] private int _maxHealth = 100;

    private int _currentHealth;
    private bool _isInvulnerable;
    private bool _isDead;

    [Header("Invulnerability")]
    [SerializeField] private float _invulnerabilityDuration = 1.5f;
    [SerializeField] private float _blinkInterval = 0.1f;

    [Header("Knockback")]
    [SerializeField] private float _knockbackForce = 8f;
    [SerializeField] private float _knockbackDuration = 0.2f;

    [Header("Visual")]
    [SerializeField, Tooltip("Opcional: si se deja vacío, parpadea automáticamente el modelo del personaje activo (Quarky o Shrodri)")]
    private GameObject _visualModel;

    [Header("Respawn")]
    [SerializeField] private CheckpointManager _checkpointManager;
    [SerializeField] private float _respawnDelay = 0.5f;

    private Coroutine _invulnerabilityCoroutine;
    private Coroutine _knockbackCoroutine;
    private Coroutine _respawnCoroutine;

    private OdysseyPlayerController _playerController;
    private CharacterSwapManager _characterSwapManager;
    private readonly List<Renderer> _blinkedRenderers = new();

    public int CurrentHealth => _currentHealth;
    public int MaxHealth => _maxHealth;
    public bool IsInvulnerable => _isInvulnerable;
    public bool IsDead => _isDead;

    private void Awake()
    {
        _playerController = GetComponent<OdysseyPlayerController>();
        if (_checkpointManager == null) _checkpointManager = FindObjectOfType<CheckpointManager>();
        _characterSwapManager = FindObjectOfType<CharacterSwapManager>();
        Instance = this;
        _currentHealth = _maxHealth;
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
    }

    public void TakeDamage(int damage)
    {
        TakeDamage(damage, transform.position - transform.forward);
    }

    public void TakeDamage(int damage, Vector3 sourcePosition)
    {
        if (_isDead || _isInvulnerable) return;

        _currentHealth -= damage;
        _currentHealth = Mathf.Max(_currentHealth, 0);
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
        Debug.Log($"Player recibió {damage} de daño. HP: {_currentHealth}/{_maxHealth}");

        if (_currentHealth <= 0)
        {
            Die();
            return;
        }

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlaySound("Player_Damage");

        ApplyKnockback(sourcePosition);

        if (_invulnerabilityCoroutine != null)
        {
            StopCoroutine(_invulnerabilityCoroutine);
            RestoreAllBlinkedRenderers();
        }

        _invulnerabilityCoroutine = StartCoroutine(InvulnerabilityRoutine());
    }

    private void ApplyKnockback(Vector3 sourcePosition)
    {
        CharacterController activeController = GetActiveCharacterController();
        if (activeController == null) return;

        Vector3 direction = activeController.transform.position - sourcePosition;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            direction = -activeController.transform.forward;

        direction.Normalize();

        if (_knockbackCoroutine != null) StopCoroutine(_knockbackCoroutine);
        _knockbackCoroutine = StartCoroutine(KnockbackRoutine(activeController, direction));
    }

    private IEnumerator KnockbackRoutine(CharacterController controller, Vector3 direction)
    {
        float elapsedTime = 0f;

        while (elapsedTime < _knockbackDuration)
        {
            if (controller == null || !controller.enabled || !controller.gameObject.activeInHierarchy) break;

            float t = elapsedTime / _knockbackDuration;
            float currentSpeed = Mathf.Lerp(_knockbackForce, 0f, t);

            controller.Move(direction * currentSpeed * Time.deltaTime);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        _knockbackCoroutine = null;
    }

    private IEnumerator InvulnerabilityRoutine()
    {
        _isInvulnerable = true;
        float elapsedTime = 0f;
        bool visible = true;

        while (elapsedTime < _invulnerabilityDuration)
        {
            visible = !visible;
            SetVisualVisible(visible);

            yield return new WaitForSeconds(_blinkInterval);
            elapsedTime += _blinkInterval;
        }

        RestoreAllBlinkedRenderers();
        _isInvulnerable = false;
        _invulnerabilityCoroutine = null;
    }

    private void SetVisualVisible(bool visible)
    {
        if (visible)
        {
            RestoreAllBlinkedRenderers();
            return;
        }

        Transform targetRoot = _visualModel != null ? _visualModel.transform : GetActiveVisualRoot();
        if (targetRoot == null) return;

        foreach (Renderer r in targetRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (r != null && r.enabled)
            {
                r.enabled = false;
                if (!_blinkedRenderers.Contains(r))
                    _blinkedRenderers.Add(r);
            }
        }
    }

    private void RestoreAllBlinkedRenderers()
    {
        for (int i = 0; i < _blinkedRenderers.Count; i++)
        {
            if (_blinkedRenderers[i] != null)
                _blinkedRenderers[i].enabled = true;
        }

        _blinkedRenderers.Clear();
    }

    private Transform GetActiveVisualRoot()
    {
        CharacterController activeController = GetActiveCharacterController();
        return activeController != null ? activeController.transform : transform;
    }

    private CharacterController GetActiveCharacterController()
    {
        OdysseyPlayerController[] players = FindObjectsOfType<OdysseyPlayerController>();
        foreach (OdysseyPlayerController player in players)
        {
            if (player.enabled && player.gameObject.activeInHierarchy && player.Controller != null && player.Controller.enabled)
                return player.Controller;
        }

        if (_playerController != null && _playerController.Controller != null)
            return _playerController.Controller;

        return GetComponent<CharacterController>();
    }

    private void Die()
    {
        if (_isDead) return;
        _isDead = true;

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlaySound("Player_Death");

        SetPlayerControlsLocked(true);
        _isInvulnerable = false;

        if (_invulnerabilityCoroutine != null)
        {
            StopCoroutine(_invulnerabilityCoroutine);
            _invulnerabilityCoroutine = null;
        }

        if (_knockbackCoroutine != null)
        {
            StopCoroutine(_knockbackCoroutine);
            _knockbackCoroutine = null;
        }

        SetVisualVisible(false);

        if (_playerController != null) _playerController.enabled = false;

        Debug.Log("Player ha muerto.");
        if (_respawnCoroutine != null) StopCoroutine(_respawnCoroutine);
        _respawnCoroutine = StartCoroutine(RespawnAfterDelay());
    }

    private IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(_respawnDelay);

        if (_checkpointManager == null)
            _checkpointManager = FindObjectOfType<CheckpointManager>();

        if (_checkpointManager != null)
        {
            _checkpointManager.RespawnPlayer();
        }
        else
        {
            Debug.LogError("PlayerHealth: no se encontró CheckpointManager. Restaurando salud para evitar bloqueo.");
            ResetHealth();
        }

        _respawnCoroutine = null;
    }

    public void Heal(int amount)
    {
        if (_isDead) return;
        _currentHealth = Mathf.Min(_currentHealth + amount, _maxHealth);
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
    }

    public void ResetHealth()
    {
        _currentHealth = _maxHealth;
        _isDead = false;
        _isInvulnerable = false;
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);

        if (_invulnerabilityCoroutine != null)
        {
            StopCoroutine(_invulnerabilityCoroutine);
            _invulnerabilityCoroutine = null;
        }

        if (_knockbackCoroutine != null)
        {
            StopCoroutine(_knockbackCoroutine);
            _knockbackCoroutine = null;
        }

        RestoreAllBlinkedRenderers();

        if (_playerController != null)
        {
            _playerController.ResetMovementState();
            _playerController.enabled = true;
        }

        SetPlayerControlsLocked(false);
    }

    private void SetPlayerControlsLocked(bool locked)
    {
        if (_characterSwapManager != null) _characterSwapManager.SetControlsLocked(locked);
        else if (_playerController != null) _playerController.SetControlsLocked(locked);
    }
}