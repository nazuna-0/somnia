using UnityEngine;

/// <summary>
/// Lightweight procedural locomotion accent for the white rabbit prototype: a small hop bob and
/// forward lean scaled by the EnemyAI's actual speed. The enemy's walk/run clips are not present in
/// the supplied source asset (only a single embedded clip), so this keeps patrol/chase visibly
/// different without importing external animation. Purely visual: no collider or FSM changes.
/// </summary>
public class RabbitHopMotion : MonoBehaviour
{
    public EnemyAI ai;
    public float hopHeight = 0.075f;
    public float hopCadence = 5.5f;
    public float chaseHopBoost = 1.5f;
    public float maxLeanDegrees = 5.5f;
    public float smoothSpeed = 10f;

    Vector3 restLocalPosition;
    Quaternion restLocalRotation;
    float phase;
    float currentHop;
    float currentLean;
    bool cached;

    void Awake()
    {
        CacheRest();
    }

    void CacheRest()
    {
        if (cached) return;
        restLocalPosition = transform.localPosition;
        restLocalRotation = transform.localRotation;
        cached = true;
    }

    void LateUpdate()
    {
        CacheRest();
        if (ai == null) ai = GetComponentInParent<EnemyAI>();

        float speed = ai != null ? ai.CurrentSpeed : 0f;
        bool moving = speed > 0.08f;
        float dt = Time.deltaTime;

        float targetHop = 0f;
        float targetLean = 0f;
        if (moving)
        {
            float boost = ai != null && ai.CurrentState == EnemyAI.State.Chase ? chaseHopBoost : 1f;
            phase += dt * hopCadence * boost;
            float amount = Mathf.Clamp01(speed / 1.6f);
            targetHop = Mathf.Abs(Mathf.Sin(phase)) * hopHeight * amount;
            targetLean = maxLeanDegrees * Mathf.Clamp01(speed / 3.2f);
        }
        else
        {
            phase = 0f;
        }

        float k = 1f - Mathf.Exp(-smoothSpeed * dt);
        currentHop = Mathf.Lerp(currentHop, targetHop, k);
        currentLean = Mathf.Lerp(currentLean, targetLean, k);

        transform.localPosition = restLocalPosition + new Vector3(0f, currentHop, 0f);
        transform.localRotation = restLocalRotation * Quaternion.Euler(currentLean, 0f, 0f);
    }
}
