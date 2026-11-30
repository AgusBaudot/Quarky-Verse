using UnityEngine;

public class AudioCueTrigger : MonoBehaviour
{
    [Header("Sonido a reproducir")]
    [SerializeField] private string _soundId = "UI_Click";
    [SerializeField, Tooltip("Si está activo, suena en la posición 3D de este objeto")]
    private bool _playIn3DSpace = false;

    [Header("Disparadores Automáticos")]
    [SerializeField] private bool _playOnEnable = false;
    [SerializeField] private bool _playOnTriggerEnter = false;
    [SerializeField] private bool _playOnCollisionEnter = false;
    [SerializeField] private string _requiredTag = "Player";
    [SerializeField] private float _cooldown = 0.1f;

    private float _lastPlayTime = -100f;

    private void OnEnable()
    {
        if (_playOnEnable)
            TriggerSound();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!_playOnTriggerEnter) return;
        if (!HasValidTag(other.transform)) return;

        TriggerSound();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!_playOnCollisionEnter) return;
        if (!HasValidTag(collision.transform)) return;

        TriggerSound();
    }

    public void TriggerSound()
    {
        if (Time.unscaledTime < _lastPlayTime + _cooldown) return;
        if (GameAudioManager.Instance == null) return;

        _lastPlayTime = Time.unscaledTime;

        if (_playIn3DSpace)
            GameAudioManager.Instance.PlaySoundAtPosition(_soundId, transform.position);
        else
            GameAudioManager.Instance.PlaySound(_soundId);
    }

    public void TriggerCustomSound(string customSoundId)
    {
        if (GameAudioManager.Instance == null) return;

        if (_playIn3DSpace)
            GameAudioManager.Instance.PlaySoundAtPosition(customSoundId, transform.position);
        else
            GameAudioManager.Instance.PlaySound(customSoundId);
    }

    private bool HasValidTag(Transform target)
    {
        if (string.IsNullOrEmpty(_requiredTag)) return true;
        return target.CompareTag(_requiredTag) || (target.root != null && target.root.CompareTag(_requiredTag));
    }
}