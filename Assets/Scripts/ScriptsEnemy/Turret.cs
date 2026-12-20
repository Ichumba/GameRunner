using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Turret : Enemy
{
    [SerializeField] float shoot;
    [SerializeField] private Bullet bala;
    [SerializeField] private Transform ShootingPoint;

    [SerializeField] private GameObject muzzleEffect;
    [SerializeField] private float effectLifetime = 1.5f;

    AudioSource _source;
    private bool disparado = false;



    void Update()
    {
        if (disparado == false && Vector3.Distance(transform.position, player.position) <= _data.Range)
        {
            StartCoroutine(Disparo(shoot));
        }


    }

    private void FixedUpdate()
    {
        Vector3 direction = player.position - transform.position;
        transform.forward = -direction.normalized;
    }

    IEnumerator Disparo(float Shot)
    {
        
        disparado = true;
        yield return new WaitForSeconds(Shot);
        var bullet = BulletFactory.Instance.GetFromPool();
        bullet.damage = _data.Damage;
        bullet.transform.position = ShootingPoint.position;
        bullet.transform.rotation = ShootingPoint.rotation;

        if (muzzleEffect != null)
        {
            GameObject fx = Instantiate(muzzleEffect, ShootingPoint.position, ShootingPoint.rotation);
            Destroy(fx, effectLifetime);
        }

        disparado = false;
    }


}
