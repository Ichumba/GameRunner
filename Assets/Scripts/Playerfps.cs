using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class PlayerFPS : MonoBehaviour, IDamage, IBoostable
{
    [SerializeField] private float _life;
    [SerializeField] private float _maxLife;
    [SerializeField] private float _shield;
    [SerializeField] private Image BarraVida;
    [SerializeField] private AudioSource Hit;
    [SerializeField] private AudioSource Life;
    [SerializeField] private AudioSource Shield;

    private bool _dead;

    MovePj _move;
    public float LifeValue => _life;
    public float MaxLifeValue => _maxLife;
    public float ShieldValue => _shield;

    public static Transform _me { get; private set; }
    public delegate void Die();
    static public event Die death;

    void Awake()
    {
        _me = GetComponent<Transform>();
        _move = GetComponent<MovePj>();
    }

    private void Start()
    {
        _life = Mathf.Min(_life, _maxLife);
        _shield = 0;
        
        UpdateHealthBar();
    }

    private void Update()
    {
        UpdateHealthBar();
    }

     
    public void ApplyBoost(BoostType boostType, float value, float duration)
    {
        switch (boostType)
        {
            case BoostType.Health:
                IncreaseHealth((int)value);
                break;
            case BoostType.Shield:
                ApplyShield(value);
                break;
            case BoostType.Speed:
                if (_move != null) _move.ApplyBoost(boostType, value, duration);
                break;
            default:
                Debug.LogWarning($"Boost type {boostType} doesn't exist.", this);
                break;
        }
    }

    private void IncreaseHealth(int amount)
    {
        Life.Play();
        _life += amount;
        _life = Mathf.Min(_life, _maxLife);
        Debug.Log("Vida actual: " + _life);
        UpdateHealthBar();
    }

    private void ApplyShield(float amount)
    {
        Shield.Play();
        _shield += amount;
        Debug.Log("Escudo actual: " + _shield);
    }

    public void TakeDamage(int damage)
    {
        if (_shield > 0)
        {
            _shield -= damage;
            if (_shield < 0)
            {
                _life += _shield;
                _shield = 0;
            }
        }
        else
        {
            _life -= damage;
            Hit.Play();
        }

        Debug.Log("Vida actual después del daño: " + _life);
        Debug.Log("Escudo actual después del daño: " + _shield);

        UpdateHealthBar();

        if (_life <= 0) KillPlayer();
    }

    private void KillPlayer()
    {
        if (_dead) return;
        _dead = true;
        death?.Invoke();
        Destroy(gameObject, 0.3f);
    }

    private void UpdateHealthBar()
    {
        if (BarraVida != null)
        {
            BarraVida.fillAmount = _life / _maxLife;
        }
    }



    private void OnTriggerEnter(Collider col)
    {

        if (col.gameObject.layer == Layer.OutOfBounds)
        {
            Transform respawn = col.transform.parent.transform;
            _life -= 10;
            UpdateHealthBar();
            if (_life <= 0) { KillPlayer(); return; }
            transform.position = respawn.position;
        }
    }
}
