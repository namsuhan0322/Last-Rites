using UnityEngine;
using System.Collections;

public class LineAOE : MonoBehaviour
{
    public float lifeTime = 3f;
    public float width = 2f;
    public float length = 15f;
    public int damage = 20;
    public LayerMask targetLayer;

    [SerializeField] private GameObject vfxPrefab;
    [SerializeField] private int vfxCount = 15;
    [Tooltip("범위 표시 통일(EffectLook): 메뉴 SuHan/EffectLook/1 이 TG_Rect 를 넣음. 비어 있으면 옛 사각판으로 그림")]
    [SerializeField] private GameObject telegraphPrefab;

    private BoxCollider boxCollider;
    private MeshRenderer meshRenderer;

    public void Init(float time)
    {
        lifeTime = time;

        transform.localScale = new Vector3(width, length, 1f);

        meshRenderer = GetComponent<MeshRenderer>();
        boxCollider = GetComponent<BoxCollider>();

        // 범위 표시 통일(EffectLook E10): 자기 사각판은 숨기고 같은 자리·크기의 띠 범위 표시가 lifeTime 동안 차오름(판정은 그대로)
        if (telegraphPrefab != null)
        {
            if (meshRenderer != null) meshRenderer.enabled = false;
            Vector3 dir = transform.up; dir.y = 0f;   // 이 사각판은 눕혀져 있어 길이 방향 = up
            if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
            dir.Normalize();
            var tgo = Instantiate(telegraphPrefab, transform.position - dir * (length * 0.5f), Quaternion.LookRotation(dir));
            var tg = tgo.GetComponent<Telegraph>();
            tg.SetWorldSize(width, length);
            tg.Play(lifeTime);
            Destroy(tgo, lifeTime + EffectLookRules.FlashTime);
        }

        if (meshRenderer != null)
        {
            Color c = meshRenderer.material.color;
            c.a = 0f;
            meshRenderer.material.color = c;
        }

        StartCoroutine(Process());
    }

    IEnumerator Process()
    {
        float timer = 0f;

        while (timer < lifeTime)
        {
            timer += Time.deltaTime;
            float t = timer / lifeTime;

            if (meshRenderer != null)
            {
                Color c = meshRenderer.material.color;
                c.a = Mathf.Lerp(0f, 1f, t);
                meshRenderer.material.color = c;
            }

            yield return null;
        }

        SoundManager.Instance.PlaySound("WolfFireballExplosion");

        for (int i = 0; i < vfxCount; i++)
        {
            float randX = Random.Range(-width * 0.5f, width * 0.5f);
            float randZ = Random.Range(-length * 0.5f, length * 0.5f);

            Vector3 pos = transform.position +
                          transform.right * randX +
                          transform.up * randZ; 

            GameObject vfx = Instantiate(vfxPrefab, pos, Quaternion.identity);
            Destroy(vfx, 2f);
        }

        Vector3 center = transform.position + transform.forward * (length * 0.5f);

        Actor[] actors = FindObjectsByType<Actor>(FindObjectsSortMode.None);

        foreach (var actor in actors)
        {
            if (actor == null || actor.IsDead) continue;

            if (((1 << actor.gameObject.layer) & targetLayer) == 0) continue;

            Collider col = actor.GetComponentInChildren<Collider>();
            if (col == null) continue;

            Vector3 checkPos = col.bounds.center;
          
            float backOffset = 30f; 

            Vector3 origin = transform.position - transform.up * backOffset; 

            Vector3 toTarget = checkPos - origin;

            Vector3 forward = transform.up;
            Vector3 right = transform.right;

            float z = Vector3.Dot(toTarget, forward);
            float x = Vector3.Dot(toTarget, right);

            float hitWidth = width * 0.45f;
            float radius = col.bounds.extents.x;

            bool isInside =
                Mathf.Abs(x) <= (hitWidth + radius * 0.5f) &&
                z >= 0f &&          
                z <= length;        

            Debug.DrawRay(origin, forward * length, Color.blue, 2f);
            Debug.DrawRay(origin, right * width, Color.yellow, 2f);
            if (isInside)
            {
                actor.TakeDamage(damage, 1f);
            }
        }

        Destroy(gameObject);
    }
}
