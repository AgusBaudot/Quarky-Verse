using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[Serializable]
public class SoundEntry
{
    [Tooltip("Nombre clave para llamarlo desde eventos o triggers")]
    public string id;
    [Tooltip("Podés poner 1 o varios clips; si hay varios elige uno al azar")]
    public AudioClip[] clips;
    [Range(0f, 1f)] public float volume = 1f;
    [Range(0.5f, 1.5f)] public float pitch = 1f;
    [Range(0f, 0.35f), Tooltip("Variación aleatoria de tono para que no suene repetitivo")]
    public float pitchVariation = 0.05f;
    [Range(0f, 1f), Tooltip("0 = 2D (UI/Global), 1 = 3D (Posicional en el mundo)")]
    public float spatialBlend = 0f;
    public AudioMixerGroup mixerGroup;
}

public class GameAudioManager : MonoBehaviour
{
    public static GameAudioManager Instance { get; private set; }

    [Header("Referencias de Juego (Detección Automática)")]
    [SerializeField] private OdysseyPlayerController _quarkyController;
    [SerializeField] private OdysseyPlayerController _shrodriController;
    [SerializeField] private CharacterSwapManager _characterSwapManager;

    [Header("Música de Fondo (Opcional)")]
    [SerializeField] private AudioClip _backgroundMusic;
    [Range(0f, 1f)] [SerializeField] private float _musicVolume = 0.4f;
    [SerializeField] private AudioMixerGroup _musicMixerGroup;

    [Header("UI Automática (Sin búsqueda en escena)")]
    [SerializeField, Tooltip("Arrastrá acá tu PauseCanvas o el Canvas del MainMenu")]
    private GameObject[] _uiRoots;
    [SerializeField] private string _uiHoverSoundId = "UI_Hover";
    [SerializeField] private string _uiClickSoundId = "UI_Click";

    [Header("Pool de Canales SFX")]
    [SerializeField] private int _sfxPoolSize = 14;

    [Header("Librería de Sonidos")]
    [SerializeField] private List<SoundEntry> _sounds = new List<SoundEntry>
    {
        new SoundEntry { id = "Quarky_Jump" },
        new SoundEntry { id = "Quarky_Land" },
        new SoundEntry { id = "Shrodri_Jump" },
        new SoundEntry { id = "Shrodri_Land" },
        new SoundEntry { id = "Swap_To_Shrodri" },
        new SoundEntry { id = "Swap_To_Quarky" },
        new SoundEntry { id = "Star_Collected" },
        new SoundEntry { id = "Checkpoint_Activated" },
        new SoundEntry { id = "Player_Respawn" },
        new SoundEntry { id = "Player_Damage" },
        new SoundEntry { id = "Player_Death" },
        new SoundEntry { id = "Enemy_Alert" },
        new SoundEntry { id = "Enemy_Hurt" },
        new SoundEntry { id = "Character_Chatter", pitchVariation = 0.18f },
        new SoundEntry { id = "UI_Hover", volume = 0.3f, pitch = 1.25f, pitchVariation = 0.06f },
        new SoundEntry { id = "UI_Click" },
        new SoundEntry { id = "Pause_Open" },
        new SoundEntry { id = "Pause_Close" }
    };

    private Dictionary<string, SoundEntry> _soundMap;
    private List<AudioSource> _sfxPool;
    private AudioSource _musicSource;
    private int _poolIndex;
    private Coroutine _chatterRoutine;
    private float _lastUIClickTime = -10f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        BuildSoundDictionary();
        InitializeAudioPool();
        InitializeMusic();
        BindAssignedUIButtons();
    }

    private void OnEnable()
    {
        if (_quarkyController != null)
        {
            _quarkyController.OnJump += HandleQuarkyJump;
            _quarkyController.OnLand += HandleQuarkyLand;
        }

        if (_shrodriController != null)
        {
            _shrodriController.OnJump += HandleShrodriJump;
            _shrodriController.OnLand += HandleShrodriLand;
        }

        CharacterSwapManager.OnControlModeChanged += HandleControlModeChanged;
        StarCollectible.OnStarCollected += HandleStarCollected;
    }

    private void OnDisable()
    {
        if (_quarkyController != null)
        {
            _quarkyController.OnJump -= HandleQuarkyJump;
            _quarkyController.OnLand -= HandleQuarkyLand;
        }

        if (_shrodriController != null)
        {
            _shrodriController.OnJump -= HandleShrodriJump;
            _shrodriController.OnLand -= HandleShrodriLand;
        }

        CharacterSwapManager.OnControlModeChanged -= HandleControlModeChanged;
        StarCollectible.OnStarCollected -= HandleStarCollected;
    }

    private void BuildSoundDictionary()
    {
        _soundMap = new Dictionary<string, SoundEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (SoundEntry entry in _sounds)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.id)) continue;
            _soundMap[entry.id.Trim()] = entry;
        }

        if (_soundMap.TryGetValue(_uiClickSoundId, out SoundEntry clickEntry) &&
            clickEntry.clips != null && clickEntry.clips.Length > 0)
        {
            if (!_soundMap.TryGetValue(_uiHoverSoundId, out SoundEntry hoverEntry))
            {
                _soundMap[_uiHoverSoundId] = new SoundEntry
                {
                    id = _uiHoverSoundId,
                    clips = clickEntry.clips,
                    volume = 0.3f,
                    pitch = 1.25f,
                    pitchVariation = 0.06f,
                    mixerGroup = clickEntry.mixerGroup
                };
            }
            else if (hoverEntry.clips == null || hoverEntry.clips.Length == 0)
            {
                hoverEntry.clips = clickEntry.clips;
            }
        }
    }

    private void BindAssignedUIButtons()
    {
        if (_uiRoots == null) return;

        for (int i = 0; i < _uiRoots.Length; i++)
        {
            if (_uiRoots[i] == null) continue;

            Button[] buttons = _uiRoots[i].GetComponentsInChildren<Button>(true);
            for (int b = 0; b < buttons.Length; b++)
            {
                Button btn = buttons[b];
                if (btn == null) continue;

                AutoUIButtonSound hook = btn.GetComponent<AutoUIButtonSound>();
                if (hook == null)
                {
                    hook = btn.gameObject.AddComponent<AutoUIButtonSound>();
                }
                hook.Initialize(this, btn, _uiHoverSoundId, _uiClickSoundId);
            }
        }
    }

    private void InitializeAudioPool()
    {
        _sfxPool = new List<AudioSource>(_sfxPoolSize);
        for (int i = 0; i < _sfxPoolSize; i++)
        {
            GameObject child = new GameObject($"SFX_Channel_{i}");
            child.transform.SetParent(transform);
            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            _sfxPool.Add(source);
        }
    }

    private void InitializeMusic()
    {
        if (_backgroundMusic == null) return;

        GameObject musicObj = new GameObject("Music_Channel");
        musicObj.transform.SetParent(transform);
        _musicSource = musicObj.AddComponent<AudioSource>();
        _musicSource.clip = _backgroundMusic;
        _musicSource.volume = _musicVolume;
        _musicSource.loop = true;
        _musicSource.spatialBlend = 0f;
        _musicSource.outputAudioMixerGroup = _musicMixerGroup;
        _musicSource.Play();
    }

    public void PlaySound(string soundId)
    {
        if (string.Equals(soundId, _uiClickSoundId, StringComparison.OrdinalIgnoreCase))
        {
            if (Time.unscaledTime < _lastUIClickTime + 0.05f) return;
            _lastUIClickTime = Time.unscaledTime;
        }

        PlayInternal(soundId, Vector3.zero, useWorldPosition: false, pitchMultiplier: 1f);
    }

    public void PlaySoundAtPosition(string soundId, Vector3 worldPosition)
    {
        PlayInternal(soundId, worldPosition, useWorldPosition: true, pitchMultiplier: 1f);
    }

    public void PlayChatter(int syllables = 5, float basePitch = 1.0f)
    {
        if (_chatterRoutine != null)
            StopCoroutine(_chatterRoutine);

        _chatterRoutine = StartCoroutine(ChatterBurstRoutine(Mathf.Clamp(syllables, 1, 20), basePitch));
    }

    private IEnumerator ChatterBurstRoutine(int syllables, float basePitch)
    {
        for (int i = 0; i < syllables; i++)
        {
            float pitchStep = basePitch * UnityEngine.Random.Range(0.86f, 1.22f);
            PlayInternal("Character_Chatter", Vector3.zero, false, pitchStep);
            yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(0.065f, 0.11f));
        }
        _chatterRoutine = null;
    }

    private void PlayInternal(string soundId, Vector3 worldPosition, bool useWorldPosition, float pitchMultiplier)
    {
        if (string.IsNullOrWhiteSpace(soundId) || _soundMap == null) return;

        if (!_soundMap.TryGetValue(soundId.Trim(), out SoundEntry entry))
        {
            Debug.LogWarning($"[GameAudioManager] No existe el sonido con ID '{soundId}'.", this);
            return;
        }

        if (entry.clips == null || entry.clips.Length == 0) return;

        AudioClip selectedClip = entry.clips[UnityEngine.Random.Range(0, entry.clips.Length)];
        if (selectedClip == null) return;

        AudioSource source = GetNextAvailableSource();
        source.outputAudioMixerGroup = entry.mixerGroup;

        if (useWorldPosition)
        {
            source.transform.position = worldPosition;
            source.spatialBlend = entry.spatialBlend > 0f ? entry.spatialBlend : 1f;
        }
        else
        {
            source.transform.localPosition = Vector3.zero;
            source.spatialBlend = 0f;
        }

        float randomOffset = UnityEngine.Random.Range(-entry.pitchVariation, entry.pitchVariation);
        source.pitch = Mathf.Clamp((entry.pitch + randomOffset) * pitchMultiplier, 0.25f, 3f);
        source.PlayOneShot(selectedClip, entry.volume);
    }

    private AudioSource GetNextAvailableSource()
    {
        for (int i = 0; i < _sfxPool.Count; i++)
        {
            int idx = (_poolIndex + i) % _sfxPool.Count;
            if (!_sfxPool[idx].isPlaying)
            {
                _poolIndex = (idx + 1) % _sfxPool.Count;
                return _sfxPool[idx];
            }
        }

        AudioSource fallback = _sfxPool[_poolIndex];
        _poolIndex = (_poolIndex + 1) % _sfxPool.Count;
        return fallback;
    }

    private void HandleQuarkyJump()
    {
        if (_quarkyController != null)
            PlaySoundAtPosition("Quarky_Jump", _quarkyController.transform.position);
    }

    private void HandleQuarkyLand()
    {
        if (_quarkyController != null)
            PlaySoundAtPosition("Quarky_Land", _quarkyController.transform.position);
    }

    private void HandleShrodriJump()
    {
        if (_shrodriController != null)
            PlaySoundAtPosition("Shrodri_Jump", _shrodriController.transform.position);
    }

    private void HandleShrodriLand()
    {
        if (_shrodriController != null)
            PlaySoundAtPosition("Shrodri_Land", _shrodriController.transform.position);
    }

    private void HandleControlModeChanged(ControlMode newMode)
    {
        PlaySound(newMode == ControlMode.Shrodri ? "Swap_To_Shrodri" : "Swap_To_Quarky");
    }

    private void HandleStarCollected(int totalStars)
    {
        PlaySound("Star_Collected");
    }
}

public class AutoUIButtonSound : MonoBehaviour, IPointerEnterHandler
{
    private GameAudioManager _manager;
    private Button _button;
    private string _hoverId;
    private string _clickId;
    private bool _isBound;
    private float _lastHoverTime = -10f;

    public void Initialize(GameAudioManager manager, Button button, string hoverId, string clickId)
    {
        _manager = manager;
        _button = button;
        _hoverId = hoverId;
        _clickId = clickId;

        if (!_isBound && _button != null)
        {
            _isBound = true;
            _button.onClick.AddListener(HandleClick);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_button != null && !_button.IsInteractable()) return;
        if (Time.unscaledTime < _lastHoverTime + 0.08f) return;
        if (_manager == null) return;

        _lastHoverTime = Time.unscaledTime;
        _manager.PlaySound(_hoverId);
    }

    private void HandleClick()
    {
        if (_manager != null)
            _manager.PlaySound(_clickId);
    }
}