using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class PlayerMeleeAttack : MonoBehaviour
{
    [Header("Attack")]
    [Range(0, 2)]
    [SerializeField] private int mouseButton = 0;
    [SerializeField] private int damage = 10;
    [SerializeField] private float attackRange = 2f;
    [Range(10f, 360f)]
    [SerializeField] private float attackAngle = 100f;
    [SerializeField] private Transform attackPoint;

    [SerializeField] private float cooldown = 0.5f;
    [SerializeField] private float hitDelay = 0.15f;

    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Debug")]
    [Tooltip("Muestra en consola qué detecta cada ataque. Desactivalo cuando todo funcione.")]
    [SerializeField] private bool debugLog = true;

    [Header("Feedback")]
    // al iniciar el ataque
    [SerializeField] private UnityEvent onSwing;  
    // si el golpe alcanzó a alguien
    [SerializeField] private UnityEvent onHit;    

    private Climb climb;
    private float nextAttackTime;
    private readonly HashSet<IDamage> alreadyHit = new HashSet<IDamage>();

    private void Awake()
    {
        climb = GetComponent<Climb>();
    }

    private void Update()
    {
        if (!Input.GetMouseButtonDown(mouseButton)) return;

        if (debugLog) Debug.Log("[Melee] Click detectado.", this);

        if (climb != null && climb.IsClimbing)
        {
            if (debugLog) Debug.Log("Can´t attack while climbing.", this);
            return;
        }

        if (Time.time < nextAttackTime)
        {
            if (debugLog) Debug.Log("can´t attack yet.", this);
            return;
        }

        nextAttackTime = Time.time + cooldown;
        StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        onSwing?.Invoke();

        if (hitDelay > 0f)
            yield return new WaitForSeconds(hitDelay);

        DealDamage();
    }

    public void DealDamage()
    {
        Vector3 origin = attackPoint != null ? attackPoint.position : transform.position;

        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Collider[] hits = Physics.OverlapSphere(origin, attackRange, hitLayers, QueryTriggerInteraction.Collide);

        alreadyHit.Clear();
        bool hitSomeone = false;
        int withDamage = 0;

        foreach (Collider col in hits)
        {
            IDamage target = col.GetComponentInParent<IDamage>();
            if (target == null) continue;

            if (target is Component c && c.transform.IsChildOf(transform)) continue;

            withDamage++;

            if (alreadyHit.Contains(target)) continue;

            Vector3 closest = col.bounds.ClosestPoint(origin);
            Vector3 toTarget = closest - origin;
            toTarget.y = 0f;

            alreadyHit.Add(target);
            target.TakeDamage(damage);
            hitSomeone = true;

            if (debugLog)
                Debug.Log($"hit {col.name} dealt {damage} damage", col);
        }

        if (hitSomeone) onHit?.Invoke();
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = attackPoint != null ? attackPoint.position : transform.position;

        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(origin, attackRange);
        Gizmos.DrawLine(origin, origin + Quaternion.AngleAxis(attackAngle * 0.5f, Vector3.up) * forward * attackRange);
        Gizmos.DrawLine(origin, origin + Quaternion.AngleAxis(-attackAngle * 0.5f, Vector3.up) * forward * attackRange);
    }
}
