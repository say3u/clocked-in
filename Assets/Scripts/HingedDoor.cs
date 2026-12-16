using System.Collections;
using UnityEngine;

// The door leaf's origin should be at its hinge. Opens around the world's vertical axis.
public class HingedDoor : MonoBehaviour
{
    [SerializeField] float openAngle = 90f;
    [SerializeField, Min(.1f)] float openingSeconds = .9f;

    public bool IsOpen { get; private set; }
    public bool IsOpening { get; private set; }

    Quaternion closedRotation;
    Vector3 hingeAxis;

    void Awake()
    {
        closedRotation = transform.localRotation;
        hingeAxis = transform.parent != null
            ? transform.parent.InverseTransformDirection(Vector3.up)
            : Vector3.up;
    }

    public void Open()
    {
        if (IsOpen || IsOpening) return;
        StartCoroutine(SwingOpen());
    }

    IEnumerator SwingOpen()
    {
        IsOpening = true;
        GameAudio.DoorOpen(transform.position);
        Quaternion target = Quaternion.AngleAxis(openAngle, hingeAxis) * closedRotation;
        float duration = Mathf.Max(.1f, openingSeconds);
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            transform.localRotation = Quaternion.Slerp(closedRotation, target,
                Mathf.SmoothStep(0, 1, elapsed / duration));
            yield return null;
        }

        transform.localRotation = target;
        IsOpening = false;
        IsOpen = true;
    }
}
