using UnityEngine;

/// <summary>
/// Lagged chase camera v2: adds speed/boost FOV kick and a slight camera
/// pull-back under boost. These two cues carry most of the sensation of
/// speed — tune them before touching particle effects.
/// Put this on the Main Camera — do NOT parent the camera to the ship.
/// </summary>
[RequireComponent(typeof(Camera))]
public class ChaseCamera : MonoBehaviour
{
    [Header("Follow")]
    [SerializeField] Transform target;
    [SerializeField] Vector3 localOffset = new Vector3(0f, 2.5f, -9f);
    [SerializeField] float lookAheadDistance = 30f;
    [SerializeField] float positionSmoothing = 6f;
    [SerializeField] float rotationSmoothing = 8f;

    [Header("Speed Feel")]
    [SerializeField] ShipFlightController ship;   // usually same object as target
    [SerializeField] float baseFov = 60f;
    [SerializeField] float fastFov = 68f;         // at top non-boost speed
    [SerializeField] float boostFov = 76f;        // while boosting
    [SerializeField] float fovSmoothing = 5f;
    [SerializeField] float boostPullback = 2.0f;  // extra follow distance on boost

    Camera cam;
    float currentPullback;

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (ship == null && target != null)
            ship = target.GetComponentInParent<ShipFlightController>();
    }

    void LateUpdate()
    {
        if (target == null) return;

        float dt = Time.deltaTime;
        float posT = 1f - Mathf.Exp(-positionSmoothing * dt);
        float rotT = 1f - Mathf.Exp(-rotationSmoothing * dt);
        float fovT = 1f - Mathf.Exp(-fovSmoothing * dt);

        // --- FOV & pullback from ship state ---
        float targetFov = baseFov;
        float targetPullback = 0f;
        if (ship != null)
        {
            targetFov = ship.IsBoosting
                ? boostFov
                : Mathf.Lerp(baseFov, fastFov, ship.NormalizedSpeed);
            targetPullback = ship.IsBoosting ? boostPullback : 0f;
        }
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, fovT);
        currentPullback = Mathf.Lerp(currentPullback, targetPullback, fovT);

        // --- Follow ---
        Vector3 offset = localOffset + Vector3.back * currentPullback;
        Vector3 desiredPos = target.TransformPoint(offset);
        transform.position = Vector3.Lerp(transform.position, desiredPos, posT);

        Vector3 lookPoint = target.position + target.forward * lookAheadDistance;
        Quaternion desiredRot = Quaternion.LookRotation(lookPoint - transform.position, target.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, rotT);
    }
}
