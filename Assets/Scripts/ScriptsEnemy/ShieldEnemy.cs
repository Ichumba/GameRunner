using System.Collections;
using UnityEngine;
using UnityEngine.Events;


public class ShieldEnemy : Enemy
{
    [SerializeField] private float speed = 2f;
    [SerializeField] private float turnSpeed = 70f;

    [Range(10f, 360f)]
    [SerializeField] private float backArc = 120f;

    [SerializeField] private float attackRange = 1.5f;
    [Range(10f, 360f)]
    [SerializeField] private float attackAngle = 90f;
    [SerializeField] private float attackCooldown = 1f;
    [SerializeField] private float attackHitDelay = 0.4f;
    [SerializeField] private float attackDuration = 0.8f;


    [SerializeField] private Animator animator;
    [SerializeField] private string walkBool = "Walk";
    [SerializeField] private string attackTrigger = "Attack";

    [SerializeField] private UnityEvent onBlocked;   
    [SerializeField] private UnityEvent onBackHit;   


    [SerializeField] private GameObject blockedEffect;
    [SerializeField] private GameObject backHitEffect;
    [SerializeField] private float effectHeight = 1f;
    [SerializeField] private float effectDistance = 0.8f;
    [SerializeField] private float effectLifetime = 2f;

    private bool detected;
    private bool attacking;
    private bool walking;
    private float nextAttackTime;

    private int walkHash;
    private int attackHash;
    private bool hasWalkParam;
    private bool hasAttackParam;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator == null) return;

        animator.applyRootMotion = false;

        walkHash = Animator.StringToHash(walkBool);
        attackHash = Animator.StringToHash(attackTrigger);

        hasWalkParam = HasParameter(walkBool, AnimatorControllerParameterType.Bool);
        hasAttackParam = HasParameter(attackTrigger, AnimatorControllerParameterType.Trigger);

    }

    private void Update()
    {
        if (player == null) return;

        if (!detected && Vector3.Distance(transform.position, player.position) <= _data.Range)
            detected = true;
    }

    private void FixedUpdate()
    {
        if (!detected || player == null)
        {
            SetWalking(false);
            return;
        }

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;

        if (toPlayer.sqrMagnitude > 0.0001f)
        {
            Quaternion target = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.fixedDeltaTime);
        }

        if (attacking)
        {
            SetWalking(false);
            return;
        }

        if (toPlayer.magnitude <= attackRange)
        {
            SetWalking(false);

            if (Time.time >= nextAttackTime && IsFacing(toPlayer))
                StartCoroutine(AttackRoutine());

            return;
        }

        SetWalking(true);
        rb.MovePosition(rb.position + transform.forward * (speed * Time.fixedDeltaTime));
    }


    private IEnumerator AttackRoutine()
    {
        attacking = true;
        SetWalking(false);

        if (animator != null && hasAttackParam)
            animator.SetTrigger(attackHash);

        yield return new WaitForSeconds(attackHitDelay);
        TryHitPlayer();

        yield return new WaitForSeconds(Mathf.Max(0f, attackDuration - attackHitDelay));

        attacking = false;
        nextAttackTime = Time.time + attackCooldown;
    }

    private void TryHitPlayer()
    {
        if (Jugador == null || player == null) return;

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;

        if (toPlayer.magnitude > attackRange * 1.25f) return;
        if (!IsFacing(toPlayer)) return;

        Jugador.TakeDamage(_data.Damage);
    }

    private bool IsFacing(Vector3 toTarget)
    {
        Vector3 forward = transform.forward;
        forward.y = 0f;
        return Vector3.Angle(forward, toTarget) <= attackAngle * 0.5f;
    }


    private void SetWalking(bool value)
    {
        if (walking == value) return;
        walking = value;

        if (animator != null && hasWalkParam)
            animator.SetBool(walkHash, value);
    }

    private bool HasParameter(string parameterName, AnimatorControllerParameterType type)
    {
        if (animator.runtimeAnimatorController == null) return false;

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == parameterName && p.type == type) return true;
        }
        return false;
    }

    public override void TakeDamage(int damage)
    {
        Vector3 origin = player != null ? player.position : transform.position + transform.forward;
        TakeDamage(damage, origin);
    }

    public void TakeDamage(int damage, Vector3 attackerPosition)
    {
        if (IsBehind(attackerPosition))
        {
            SpawnEffect(backHitEffect, attackerPosition);
            base.TakeDamage(damage);
            onBackHit?.Invoke();
        }
        else
        {
            SpawnEffect(blockedEffect, attackerPosition);
            onBlocked?.Invoke();
        }
    }

    private void SpawnEffect(GameObject prefab, Vector3 attackerPosition)
    {
        if (prefab == null) return;

        Vector3 dir = attackerPosition - transform.position;
        dir.y = 0f;
        dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;

        Vector3 position = transform.position + Vector3.up * effectHeight + dir * effectDistance;
        Quaternion rotation = Quaternion.LookRotation(dir, Vector3.up);

        GameObject fx = Instantiate(prefab, position, rotation);
        Destroy(fx, effectLifetime);
    }

    public bool IsBehind(Vector3 attackerPosition)
    {
        Vector3 toAttacker = attackerPosition - transform.position;
        toAttacker.y = 0f;
        if (toAttacker.sqrMagnitude < 0.0001f) return false;

        Vector3 back = -transform.forward;
        back.y = 0f;

        return Vector3.Angle(back, toAttacker) <= backArc * 0.5f;
    }



    private void OnDrawGizmosSelected()
    {
        Vector3 back = -transform.forward;
        back.y = 0f;
        back.Normalize();

        Vector3 origin = transform.position;
        float length = 2.5f;

        Gizmos.color = Color.blue;
        Gizmos.DrawLine(origin, origin + transform.forward * length);  

        Gizmos.color = Color.red;                                      
        Gizmos.DrawLine(origin, origin + Quaternion.AngleAxis(backArc * 0.5f, Vector3.up) * back * length);
        Gizmos.DrawLine(origin, origin + Quaternion.AngleAxis(-backArc * 0.5f, Vector3.up) * back * length);

        Gizmos.color = new Color(1f, 0.5f, 0f);                      
        Gizmos.DrawWireSphere(origin, attackRange);
    }
}
