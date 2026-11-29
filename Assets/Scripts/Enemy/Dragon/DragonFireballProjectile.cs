using System.Collections.Generic;
using UnityEngine;

public class DragonFireballProjectile : MonoBehaviour
{
    [SerializeField] private int explosionDamage = 25;
    [SerializeField] private float speed = 12f;
    [SerializeField] private float lifeTime = 5f;

    [Header("충돌")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask targetLayer;

    [Header("폭발")]
    [SerializeField] private GameObject explosionEffect;
    [SerializeField] private float explosionRadius = 2.5f;

    private Vector3 direction;
    private Actor owner;
    private bool initialized = false;
    private bool exploded = false;

    public void Init(Vector3 dir, Actor owner)
    {
        direction = dir.normalized;
        this.owner = owner;
        initialized = true;

        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        if (!initialized || exploded) return;

        float moveDistance = speed * Time.deltaTime;

        if (Physics.Raycast(transform.position, direction, out RaycastHit hit, moveDistance, groundLayer))
        {
            Explode(hit.point);
            return;
        }

        transform.position += direction * moveDistance;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (exploded) return;

        Actor target = other.GetComponentInParent<Actor>();

        if (target == owner)
            return;

        if (target != null)
        {
            Vector3 hitPos = other.ClosestPoint(transform.position);
            Explode(hitPos);
            return;
        }

        if (((1 << other.gameObject.layer) & groundLayer) != 0)
        {
            Vector3 hitPos = other.ClosestPoint(transform.position);
            Explode(hitPos);
        }
    }

    // 이펙트 크기(EffectLook 5b, 명세 E31): 터지는 이펙트를 폭발 반지름(explosionRadius = 용 범위 표시 원 5)에 맞춤(코드가 크기를 안 건드리던 이펙트라 옛 배율 1).
    // 조절 창 미리 보기(DragonBoss.PreviewFit)가 프리팹의 이 부품으로 부름 — 피해 판정 없음
    public void SpawnExplosionVFX(Vector3 position)
    {
        if (explosionEffect == null) return;
        GameObject fx = Instantiate(explosionEffect, position, Quaternion.identity);
        fx.transform.localScale *= EffectFit.Scale(FitAttack.DragonFireball, FitUse.DragonFireball, 1f, explosionRadius, position, Vector3.forward, position);
        Destroy(fx, 3f);
    }

    private void Explode(Vector3 position)
    {
        exploded = true;

        SoundManager.Instance.PlaySound("DragonFireballExplosion");


        SpawnExplosionVFX(position);   // 이펙트 크기(EffectLook 5b): 폭발 반지름(= 범위 표시 원)에 맞춤 — 조절 창 미리 보기도 같은 함수

        HashSet<Actor> damagedTargets = new HashSet<Actor>();

        Collider[] hits = Physics.OverlapSphere(position, explosionRadius, targetLayer);

        foreach (Collider hit in hits)
        {
            Actor target = hit.GetComponentInParent<Actor>();

            if (target == null) continue;
            if (target == owner) continue;
            if (damagedTargets.Contains(target)) continue;

            damagedTargets.Add(target);
            target.TakeDamage(explosionDamage);
        }

        Destroy(gameObject);
    }
}