using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Procedural head-look. Rotates the Vippet's neck_jnt toward a world target
/// (the held food) in LateUpdate, layered on top of the Animator output.
///
/// It can't just call neckBone.LookAt(): (1) the Animator rewrites the bone
/// every frame, so this has to run in LateUpdate; (2) LookAt assumes local +Z is
/// "forward", which isn't true for the Maya rig bones. Instead it reads which way
/// the neck currently points (head_jnt relative to neck_jnt) and rotates from
/// there with FromToRotation, so no per-rig axis tuning is needed.
/// </summary>
public class VippetHeadLook : MonoBehaviour
{
    [SerializeField] private string neckBoneName = "neck_jnt";
    [SerializeField] private string headBoneName = "head_jnt";   // read only, as the reference direction
    [SerializeField, Range(0f, 120f)] private float maxYaw = 70f;    // left/right swing from the animated pose
    [SerializeField, Range(0f, 90f)] private float maxPitch = 45f;   // up/down swing from the animated pose
    [SerializeField] private float turnSpeed = 220f;                 // deg/sec, eases the look in AND out

    // The food often only travels a small angle off the dog's forward axis (as
    // seen from the neck), so the raw look angle feels timid. Multiply it before
    // clamping to exaggerate the turn. 1 = literal, 2 = twice as far.
    [SerializeField, Range(1f, 4f)] private float yawGain = 1.6f;

    // The neck->head bone vector points up-and-forward in the rest pose, so aiming
    // it straight at the food pitches the muzzle down. This offsets the aim to
    // compensate: positive tilts the gaze up, negative down. If it corrects the
    // wrong way, negate it. Only applied while there is a target.
    [SerializeField, Range(-90f, 90f)] private float aimPitchOffset = 25f;

    private Transform _neck;
    private Transform _head;
    private Transform _target;
    private Quaternion _applied = Quaternion.identity;

    /// <summary>Start turning the head toward this transform (tracks it every frame).</summary>
    public void SetTarget(Transform t) => _target = t;

    /// <summary>Stop looking; the head eases back to the animated pose.</summary>
    public void ClearTarget() => _target = null;

    private void LateUpdate()
    {
        // Bones only exist once the rig prefab is spawned at runtime, so resolve lazily.
        if (_neck == null) _neck = FindDeepChild(transform, neckBoneName);
        if (_head == null) _head = FindDeepChild(transform, headBoneName);
        if (_neck == null || _head == null) return;

        // In the clean animated pose (Animator has already written it this frame)
        // the neck bone points at its child, head_jnt.
        Vector3 boneDir = _head.position - _neck.position;
        if (boneDir.sqrMagnitude < 1e-8f) return;
        boneDir.Normalize();

        Quaternion goal = Quaternion.identity;
        if (_target != null)
        {
            Vector3 wantDir = _target.position - _neck.position;
            if (wantDir.sqrMagnitude > 1e-6f)
            {
                wantDir.Normalize();

                // Split into yaw (about world up) and pitch (elevation) so the two
                // clamp independently and the pitch offset doesn't spend yaw range.
                float curYaw = Mathf.Atan2(boneDir.x, boneDir.z) * Mathf.Rad2Deg;
                float curPitch = Mathf.Asin(Mathf.Clamp(boneDir.y, -1f, 1f)) * Mathf.Rad2Deg;
                float wantYaw = Mathf.Atan2(wantDir.x, wantDir.z) * Mathf.Rad2Deg;
                float wantPitch = Mathf.Asin(Mathf.Clamp(wantDir.y, -1f, 1f)) * Mathf.Rad2Deg + aimPitchOffset;

                float deltaYaw = Mathf.DeltaAngle(curYaw, wantYaw) * yawGain;
                float newYaw = (curYaw + Mathf.Clamp(deltaYaw, -maxYaw, maxYaw)) * Mathf.Deg2Rad;
                float newPitch = (curPitch + Mathf.Clamp(wantPitch - curPitch, -maxPitch, maxPitch)) * Mathf.Deg2Rad;

                float cosP = Mathf.Cos(newPitch);
                Vector3 aimDir = new Vector3(Mathf.Sin(newYaw) * cosP, Mathf.Sin(newPitch), Mathf.Cos(newYaw) * cosP);
                goal = Quaternion.FromToRotation(boneDir, aimDir);              // axis-safe "LookAt"
            }
        }

        _applied = Quaternion.RotateTowards(_applied, goal, turnSpeed * Time.deltaTime); // smooth in & out
        _neck.rotation = _applied * _neck.rotation;                             // override the bone
    }

    private static Transform FindDeepChild(Transform root, string name) => TransformUtils.FindDeepChild(root, name);

    private void OnDrawGizmosSelected()
    {
        if (_neck == null || _target == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(_neck.position, _target.position);
    }
}
