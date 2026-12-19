using System.Collections;
using UnityEngine;

/// <summary>
/// Agarre automático de salientes + trepada con E.
/// Los colliders de las salientes tienen que estar en la layer "edgeLayer".
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
[RequireComponent(typeof(MovePj))]
public class Climb : MonoBehaviour
{
    private enum State { None, Grabbing, Hanging, Climbing }

    private struct LedgeInfo
    {
        public float topY;          // altura de la cara superior de la saliente
        public Vector3 wallPoint;   // punto sobre la pared (solo XZ importa)
        public Vector3 normal;      // normal plana de la pared (apunta hacia el jugador)
        public float distance;
    }

    public LayerMask edgeLayer;
    public float grabReach = 0.6f;
    public float castRadius = 0.15f;
    public float reachBelowHead = 0.7f;
    public float reachAboveHead = 0.5f;
    [Tooltip("Ángulos que ser revisan")]
    public float[] scanAngles = { 0f, -30f, 30f };
    [Tooltip("Desfases hacia adentro de la saliente donde se busca su cara superior.")]
    public float[] topProbeInsets = { 0.05f, 0.2f, 0.4f };
    [Range(0f, 1f)] public float minTopNormalY = 0.6f;
    [Tooltip("Limite de velocidad vertical para agarrarse, si es superior no se agarra")]
    public float maxUpwardVelocityToGrab = 3f;
    [Tooltip("Tiempo sin poder volver a agarrarse tras soltarse o terminar de trepar.")]
    public float regrabCooldown = 0.35f;

    public KeyCode climbKey = KeyCode.E;
    public float climbInputBuffer = 0.3f;
    public float grabSnapTime = 0.08f;
    public float hangHeadBelowLedge = 0.1f;
    public float wallGap = 0.05f;
    public float climbUpTime = 0.25f;
    public float climbForwardTime = 0.15f;
    public float climbForwardMargin = 0.15f;

    [Header("Soltarse saltando")]
    public float jumpForce = 5f;
    public float jumpAwayForce = 2f;

    public bool IsClimbing => state != State.None;
    public bool IsHanging => state == State.Hanging;

    private State state = State.None;
    private Rigidbody rb;
    private CapsuleCollider col;
    private MovePj movePj;

    private Coroutine current;
    private float lastClimbPressTime = float.NegativeInfinity;
    private float nextGrabTime;

    private Vector3 hangPosition;
    private Vector3 climbEndPosition;
    private Vector3 hangNormal;

    private readonly RaycastHit[] castHits = new RaycastHit[8];

    private float BodyRadius =>
        col.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<CapsuleCollider>();
        movePj = GetComponent<MovePj>();
    }

    private void OnDisable()
    {
        if (state != State.None)
        {
            rb.isKinematic = false;
            state = State.None;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(climbKey))
            lastClimbPressTime = Time.time;

        if (state == State.Hanging && Time.time - lastClimbPressTime <= climbInputBuffer)
        {
            lastClimbPressTime = float.NegativeInfinity;
            current = StartCoroutine(ClimbRoutine());
        }
    }

    private void FixedUpdate()
    {
        if (state != State.None) return;
        if (Time.time < nextGrabTime) return;
        if (movePj.IsGrounded || IsStandingOnSomething()) return;
        if (rb.velocity.y > maxUpwardVelocityToGrab) return;

        if (TryFindLedge(out LedgeInfo ledge))
            current = StartCoroutine(GrabRoutine(ledge));
    }

    private bool IsStandingOnSomething()
    {
        Bounds b = col.bounds;
        float r = BodyRadius * 0.8f;
        Vector3 center = new Vector3(b.center.x, b.min.y - 0.1f + r, b.center.z);
        return Physics.CheckSphere(center, r, ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore);
    }

    private bool TryFindLedge(out LedgeInfo best)
    {
        best = default;
        bool found = false;

        Bounds b = col.bounds;
        float lowY = b.max.y - reachBelowHead;
        float highY = b.max.y + reachAboveHead;
        float bodyRadius = BodyRadius;

        Vector3 p1 = new Vector3(b.center.x, lowY - 0.1f + castRadius, b.center.z);
        Vector3 p2 = new Vector3(b.center.x, Mathf.Max(highY - castRadius, p1.y + 0.01f), b.center.z);

        Vector3 flatForward = transform.forward;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude < 0.001f) return false;
        flatForward.Normalize();

        float castDistance = bodyRadius + grabReach;

        foreach (float angle in scanAngles)
        {
            Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * flatForward;

            int count = Physics.CapsuleCastNonAlloc(p1, p2, castRadius, dir, castHits, castDistance, edgeLayer);

            for (int i = 0; i < count; i++)
            {
                RaycastHit h = castHits[i];

                Vector3 wallPoint = h.point;
                Vector3 n = h.normal;

                if (h.distance <= 0f)
                {
                    wallPoint = new Vector3(b.center.x, 0f, b.center.z) + dir * bodyRadius;
                    n = -dir;
                }

                n.y = 0f;
                if (n.sqrMagnitude < 0.01f) n = -dir;
                n.Normalize();

                if (!TryFindTop(wallPoint, n, lowY, highY, out float topY)) continue;

                if (!found || h.distance < best.distance)
                {
                    best = new LedgeInfo { topY = topY, wallPoint = wallPoint, normal = n, distance = h.distance };
                    found = true;
                }
            }

            if (found) return true;
        }

        return found;
    }

    private bool TryFindTop(Vector3 wallPoint, Vector3 normal, float lowY, float highY, out float topY)
    {
        topY = 0f;
        float startY = highY + 0.1f;
        float length = startY - (lowY - 0.2f);

        foreach (float inset in topProbeInsets)
        {
            Vector3 origin = wallPoint - normal * inset;
            origin.y = startY;

            if (Physics.Raycast(origin, Vector3.down, out RaycastHit top, length, edgeLayer)
                && top.normal.y >= minTopNormalY
                && top.point.y >= lowY - 0.05f
                && top.point.y <= highY + 0.05f)
            {
                topY = top.point.y;
                return true;
            }
        }
        return false;
    }


    private IEnumerator GrabRoutine(LedgeInfo ledge)
    {
        state = State.Grabbing;

        Bounds b = col.bounds;
        float headOffset = b.max.y - transform.position.y;
        float feetOffset = transform.position.y - b.min.y;
        float radius = BodyRadius;

        hangNormal = ledge.normal;

        Vector3 wallXZ = new Vector3(ledge.wallPoint.x, 0f, ledge.wallPoint.z);

        hangPosition = wallXZ + ledge.normal * (radius + wallGap);
        hangPosition.y = ledge.topY - headOffset - hangHeadBelowLedge;

        climbEndPosition = wallXZ - ledge.normal * (radius + climbForwardMargin);
        climbEndPosition.y = ledge.topY + feetOffset + 0.02f;

        Vector3 probe = new Vector3(climbEndPosition.x, ledge.topY + 0.6f, climbEndPosition.z);
        if (Physics.Raycast(probe, Vector3.down, out RaycastHit floor, 1.2f,
                            ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore)
            && Mathf.Abs(floor.point.y - ledge.topY) <= 0.5f)
        {
            climbEndPosition.y = floor.point.y + feetOffset + 0.02f;
        }

        rb.velocity = Vector3.zero; 
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;

        yield return MoveRoutine(hangPosition, grabSnapTime);

        state = State.Hanging;
        current = null;
    }

    private IEnumerator ClimbRoutine()
    {
        state = State.Climbing;

        Vector3 up = new Vector3(hangPosition.x, climbEndPosition.y, hangPosition.z);
        yield return MoveRoutine(up, climbUpTime);
        yield return MoveRoutine(climbEndPosition, climbForwardTime);

        DepenetrateFromGeometry();

        rb.isKinematic = false;
        rb.velocity = Vector3.zero;
        rb.WakeUp();
        state = State.None;
        nextGrabTime = Time.time + regrabCooldown;
        current = null;
    }

    private readonly Collider[] overlapBuffer = new Collider[8];

    private void DepenetrateFromGeometry()
    {
        float r = BodyRadius;

        for (int iteration = 0; iteration < 3; iteration++)
        {
            Physics.SyncTransforms();
            Bounds b = col.bounds;
            float half = Mathf.Max(b.extents.y - r, 0f);
            Vector3 p1 = b.center + Vector3.up * half;
            Vector3 p2 = b.center - Vector3.up * half;

            int count = Physics.OverlapCapsuleNonAlloc(p1, p2, r, overlapBuffer, ~0, QueryTriggerInteraction.Ignore);
            bool moved = false;

            for (int i = 0; i < count; i++)
            {
                Collider other = overlapBuffer[i];
                if (other == col || other.transform.IsChildOf(transform)) continue;

                if (Physics.ComputePenetration(col, transform.position, transform.rotation,
                                               other, other.transform.position, other.transform.rotation,
                                               out Vector3 dir, out float dist))
                {
                    transform.position += dir * dist;
                    moved = true;
                }
            }

            if (!moved) break;
        }

        rb.position = transform.position;
    }

    private IEnumerator MoveRoutine(Vector3 target, float duration)
    {
        Vector3 start = rb.position;
        float elapsed = 0f;
        duration = Mathf.Max(duration, 0.01f);

        while (elapsed < duration)
        {
            elapsed += Time.fixedDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            rb.MovePosition(Vector3.Lerp(start, target, t));
            yield return new WaitForFixedUpdate();
        }
    }

    public void JumpOff()
    {
        if (state != State.Hanging && state != State.Grabbing) return;

        if (current != null) StopCoroutine(current);
        current = null;

        rb.isKinematic = false;
        rb.velocity = Vector3.up * jumpForce + hangNormal * jumpAwayForce;
        state = State.None;
        nextGrabTime = Time.time + regrabCooldown;
    }

    private void OnDrawGizmosSelected()
    {
        CapsuleCollider c = GetComponent<CapsuleCollider>();
        if (c == null) return;

        Bounds b = c.bounds;
        float r = c.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
        float low = b.max.y - reachBelowHead;
        float high = b.max.y + reachAboveHead;
        float side = 2f * (r + grabReach);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(new Vector3(b.center.x, (low + high) * 0.5f, b.center.z),
                            new Vector3(side, high - low, side));
    }
}
