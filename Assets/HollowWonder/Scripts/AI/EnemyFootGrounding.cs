using UnityEngine;

/// <summary>
/// Keeps an enemy's soles from sinking through the floor when it plays walk or run clips made for another body.
/// Purely visual: it raises the model by however far the lowest foot is below the floor. Collider and AI are untouched.
/// </summary>
[DefaultExecutionOrder(100)] // after RabbitHopMotion
public class EnemyFootGrounding : MonoBehaviour
{
    public CharacterController body;
    [Tooltip("Points on the outside of the feet: each is a position in the space of the bone with the same index.")]
    public Transform[] bones;
    public Vector3[] points;

    Vector3 rest;

    void Awake() { rest = transform.localPosition; }

    void LateUpdate()
    {
        transform.localPosition = rest;
        float floor = body.transform.position.y - body.skinWidth, lift = 0f;
        for (int i = 0; i < bones.Length; i++) lift = Mathf.Max(lift, floor - bones[i].TransformPoint(points[i]).y);
        transform.position += Vector3.up * lift;
    }
}
