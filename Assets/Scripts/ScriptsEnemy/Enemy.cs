using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Layer
{
    public const int Player = 6;
    public const int Floor = 7;
    public const int Pared = 8;
    public const int OutOfBounds = 9;
}
public abstract class Enemy : MonoBehaviour, IDamage
{

    [SerializeField] protected Transform player;
    protected PlayerFPS Jugador;
    protected Rigidbody rb;


    [SerializeField] protected int Life;
    [SerializeField] protected FlyWeight _data;

    protected virtual void Start()
    {
        rb = GetComponent<Rigidbody>();

        if (player == null) player = PlayerFPS._me;   // fallback si no lo pasó el spawner
        if (Jugador == null) Jugador = player.GetComponent<PlayerFPS>();

        PlayerFPS.death += destroy;
    }

    public virtual void TakeDamage(int damage)
    {
        Life -= damage;

        if (Life <= 0)
        {
            destroy();
        }
    }

    public void Init(Transform playerTransform)
    {
        player = playerTransform;
        Jugador = player != null ? player.GetComponent<PlayerFPS>() : null;
    }

    public void SetData(FlyWeight data)
    {
        if (data != null) _data = data;
    }

    private void OnDestroy()
    {
        PlayerFPS.death -= destroy;
    }

    void destroy()
    {
        Destroy(gameObject);
    }

    


}

