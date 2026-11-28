using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class LeverDoorTrigger : MonoBehaviour
{
    [Header("Lever")]
    public HingeJoint leverHinge;   // 只用它的 Anchor、Axis、Limits

    [Header("Door")]
    public Transform doorTransform;
    public float doorOpenAngle = 120f;

    [Header("Trigger Logic")]
    public float openTriggerAngle = -25f;
    public float resetAngle = -10f;     // 推回超過這個角度就關門

    [Header("Audio")]
    public AudioClip doorOpenClip;
    public AudioClip doorCloseClip;
    public AudioSource leverAudioSource;

    private Quaternion doorClosedRot;
    private Quaternion doorOpenRot;
    private bool doorOpened = false;

    private XRGrabInteractable grab;
    private Vector3 pivot;          // 轉軸位置 (world space)
    private Vector3 axis;           // 轉軸方向 (world space)
    private Vector3 startPos;
    private Quaternion startRot;
    private float angle = 0f;       // Lever 目前角度
    private Vector3 lastHandDir;
    private bool wasGrabbed = false;
    private float lastMoveTime = -1f;

    void Start()
    {
        doorClosedRot = doorTransform.localRotation;
        doorOpenRot = Quaternion.Euler(
            doorClosedRot.eulerAngles + new Vector3(0, doorOpenAngle, 0)
        );

        grab = GetComponent<XRGrabInteractable>();
        startPos = transform.position;
        startRot = transform.rotation;
        pivot = transform.TransformPoint(leverHinge.anchor);
        axis = transform.TransformDirection(leverHinge.axis).normalized;
    }

    void OnDisable()
    {
        wasGrabbed = false;
        if (leverAudioSource != null) leverAudioSource.Stop();
    }

    void Update()
    {
        if (grab.isSelected)
            FollowHand();
        else
            wasGrabbed = false;

        // 只有 Lever 正在動的時候才播聲音
        if (leverAudioSource != null)
        {
            bool moving = lastMoveTime >= 0f && Time.time - lastMoveTime < 0.15f;

            if (moving && !leverAudioSource.isPlaying)
                leverAudioSource.Play();
            else if (!moving)
                leverAudioSource.Stop();
        }

        // 推過 openTriggerAngle 開門，反方向推回超過 resetAngle 關門
        if (!doorOpened && angle < openTriggerAngle)
            SetDoor(true);
        else if (doorOpened && angle > resetAngle)
            SetDoor(false);
    }

    void FollowHand()
    {
        Transform hand = grab.firstInteractorSelecting.GetAttachTransform(grab);

        // 手相對轉軸的方向，投影到 Lever 的旋轉平面
        Vector3 handDir = Vector3.ProjectOnPlane(hand.position - pivot, axis);
        if (handDir.sqrMagnitude < 0.0001f) return;

        // 剛抓到的那一幀只記錄方向，Lever 不會瞬間跳過去
        if (wasGrabbed)
        {
            float delta = Vector3.SignedAngle(lastHandDir, handDir, axis);
            float newAngle = Mathf.Clamp(
                angle + delta, leverHinge.limits.min, leverHinge.limits.max
            );

            if (Mathf.Abs(newAngle - angle) > 0.1f)
                lastMoveTime = Time.time;

            angle = newAngle;

            Quaternion turn = Quaternion.AngleAxis(angle, axis);
            transform.SetPositionAndRotation(
                pivot + turn * (startPos - pivot),
                turn * startRot
            );
        }

        lastHandDir = handDir;
        wasGrabbed = true;
    }

    void SetDoor(bool open)
    {
        doorOpened = open;
        doorTransform.localRotation = open ? doorOpenRot : doorClosedRot;

        AudioSource doorAudio = doorTransform.GetComponent<AudioSource>();
        AudioClip clip = open ? doorOpenClip : doorCloseClip;
        if (doorAudio && clip)
        {
            doorAudio.clip = clip;
            doorAudio.Play();
        }
    }
}
