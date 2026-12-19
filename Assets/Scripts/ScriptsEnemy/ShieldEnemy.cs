using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Enemigo con escudo: persigue al jugador pero gira lento, y solo recibe daño
/// si el ataque viene desde su espalda. Cualquier otro golpe queda bloqueado.
/// El "frente" del enemigo es transform.forward (eje Z azul).
/// </summary>
public class ShieldEnemy : Enemy
{
    [Header("Movimiento")]
    [SerializeField] private float speed = 2f;
    [Tooltip("Grados por segundo. Cuanto más bajo, más fácil es rodearlo para pegarle por la espalda.")]
    [SerializeField] private float turnSpeed = 70f;

    [Header("Escudo")]
    [Tooltip("Ancho (en grados) de la zona vulnerable centrada justo detrás del enemigo.")]
    [Range(10f, 360f)]
    [SerializeField] private float backArc = 120f;

    [Header("Ataque")]
    [SerializeField] private float attackCooldown = 1f;

    [Header("Feedback")]
    [SerializeField] private UnityEvent onBlocked;   // golpe bloqueado por el escudo (sonido, chispas, etc.)
    [SerializeField] private UnityEvent onBackHit;   // golpe recibido por la espalda

    private bool detected;
    private float nextAttackTime;

    private void Update()
    {
        if (player == null) return;

        if (!detected && Vector3.Distance(transform.position, player.position) <= _data.Range)
            detected = true;
    }

    private void FixedUpdate()
    {
        if (!detected || player == null) return;

        // Giro limitado: por eso el jugador puede rodearlo
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;

        if (toPlayer.sqrMagnitude > 0.0001f)
        {
            Quaternion target = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.fixedDeltaTime);
        }

        rb.MovePosition(rb.position + transform.forward * (speed * Time.fixedDeltaTime));
    }

    // ───────────────────────── Daño ─────────────────────────

    /// <summary>
    /// Versión que usa IDamage: como no trae el origen del golpe, se asume que viene del jugador.
    /// </summary>
    public override void TakeDamage(int damage)
    {
        Vector3 origin = player != null ? player.position : transform.position + transform.forward;
        TakeDamage(damage, origin);
    }

    /// <summary>
    /// Versión con origen explícito (por ejemplo la posición de donde salió la bala).
    /// </summary>
    public void TakeDamage(int damage, Vector3 attackerPosition)
    {
        if (IsBehind(attackerPosition))
        {
            base.TakeDamage(damage);
            onBackHit?.Invoke();
        }
        else
        {
            onBlocked?.Invoke();
        }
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

    // ───────────────────────── Ataque por contacto ─────────────────────────

    private void OnCollisionStay(Collision col)
    {
        if (col.gameObject.layer != Layer.Player) return;
        if (Time.time < nextAttackTime || Jugador == null) return;

        nextAttackTime = Time.time + attackCooldown;
        Jugador.TakeDamage(_data.Damage);
    }

    // ───────────────────────── Gizmos ─────────────────────────

    private void OnDrawGizmosSelected()
    {
        Vector3 back = -transform.forward;
        back.y = 0f;
        back.Normalize();

        Vector3 origin = transform.position;
        float length = 2.5f;

        Gizmos.color = Color.blue;
        Gizmos.DrawLine(origin, origin + transform.forward * length);   // frente (escudo)

        Gizmos.color = Color.red;                                       // zona vulnerable
        Gizmos.DrawLine(origin, origin + Quaternion.AngleAxis(backArc * 0.5f, Vector3.up) * back * length);
        Gizmos.DrawLine(origin, origin + Quaternion.AngleAxis(-backArc * 0.5f, Vector3.up) * back * length);
    }
}
