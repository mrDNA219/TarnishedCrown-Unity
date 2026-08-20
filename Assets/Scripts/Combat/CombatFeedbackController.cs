using System.Collections;
using UnityEngine;

public class CombatFeedbackController : MonoBehaviour
{
    [Header("References")]
    public CombatManager combatManager;
    public UnitRenderer unitRenderer;
    public MapGrid grid;
    public CameraController cameraController;

    [Header("Damage Numbers")]
    public GameObject damageNumberPrefab;
    public Vector3 damageNumberOffset = new Vector3(0f, 0.5f, 0f);

    [Header("Hit Reaction")]
    public float hitPunchDuration = 0.12f;
    [Range(0.1f, 1f)] public float hitPunchScale = 0.8f;

    [Header("Camera Shake")]
    public float hitShakeIntensity = 0.08f;
    public float hitShakeDuration = 0.1f;
    public float deathShakeIntensity = 0.18f;
    public float deathShakeDuration = 0.22f;

    [Header("Death VFX")]
    public GameObject deathBurstPrefab;

    [Header("Audio (optional)")]
    public AudioSource audioSource;
    public AudioClip[] hitSounds;
    public AudioClip[] deathSounds;

    void OnEnable() => combatManager.OnCombatResolved += HandleCombatResolved;
    void OnDisable() => combatManager.OnCombatResolved -= HandleCombatResolved;

    void HandleCombatResolved(CombatResult result)
    {
        Vector3 pos = grid.TileWorldPos(result.DefenderPosition);

        if (result.IsHeal)
        {
            SpawnDamageNumber(pos + damageNumberOffset, result.DamageDealt, false, true);
            return;
        }

        SpawnDamageNumber(pos + damageNumberOffset, result.DamageDealt, result.IsCrit, false);

        if (result.DefenderDied)
        {
            cameraController?.Shake(deathShakeIntensity, deathShakeDuration);
            SpawnDeathBurst(pos);
            PlayRandom(deathSounds);
        }
        else
        {
            cameraController?.Shake(hitShakeIntensity, hitShakeDuration);
            GameObject defenderGO = unitRenderer.GetUnitGameObject(result.Defender);
            if (defenderGO != null)
                StartCoroutine(HitPunch(defenderGO.transform));
            PlayRandom(hitSounds);
        }
    }

    void SpawnDamageNumber(Vector3 pos, int amount, bool isCrit, bool isHeal)
    {
        if (damageNumberPrefab == null) return;
        GameObject go = Instantiate(damageNumberPrefab, pos, Quaternion.identity);
        if (go.TryGetComponent(out DamageNumberUI popup))
            popup.Play(amount, isCrit, isHeal);
    }

    void SpawnDeathBurst(Vector3 pos)
    {
        if (deathBurstPrefab != null)
            Instantiate(deathBurstPrefab, pos, Quaternion.identity);
    }

    void PlayRandom(AudioClip[] clips)
    {
        if (audioSource == null || clips == null || clips.Length == 0) return;
        audioSource.PlayOneShot(clips[Random.Range(0, clips.Length)]);
    }

    IEnumerator HitPunch(Transform target)
    {
        Vector3 baseScale = target.localScale;
        Vector3 squashed = new Vector3(
            baseScale.x * (2f - hitPunchScale),
            baseScale.y * hitPunchScale,
            baseScale.z * (2f - hitPunchScale));

        float elapsed = 0f;
        while (elapsed < hitPunchDuration && target != null)
        {
            elapsed += Time.deltaTime;
            target.localScale = Vector3.Lerp(squashed, baseScale, elapsed / hitPunchDuration);
            yield return null;
        }
        if (target != null)
            target.localScale = baseScale;
    }
}
