using UnityEngine;

public class SpoolCannonEnemy : MonoBehaviour
{
    [SerializeField] private SpriteRenderer sr;
    [SerializeField] private Sprite[] stageSprites = new Sprite[4]; // full,2/3,1/3,empty
    [SerializeField] private int maxHP = 3;

    [Header("Fire")]
    [SerializeField] private Transform muzzle;
    [SerializeField] private ButtonBulletPool bulletPool;
    [SerializeField] private float fireInterval = 1.2f;

    private float timer;
    private Vector2 initialDir;
    private bool dirInited;
    private bool stopped;

    [SerializeField] private Transform player;

    private void Awake()
    {
        if (player == null)
        {
            var p = FindFirstObjectByType<PlayerMove>();
            if (p != null) player = p.transform;
        }
        if (bulletPool == null)
            bulletPool = FindFirstObjectByType<ButtonBulletPool>();
    }

    private void OnEnable()
    {
        timer = 0f;
        dirInited = false;
        stopped = false;
        if (sr != null && stageSprites.Length >= 4) sr.sprite = stageSprites[0];
    }

    private void Update()
    {
        if (stopped) return;
        if (bulletPool == null || muzzle == null || player == null) return;

        if (!dirInited)
        {
            initialDir = GetCardinalDirectionTo(player.position);
            dirInited = true;
        }

        timer += Time.deltaTime;
        if (timer >= fireInterval)
        {
            timer -= fireInterval;
            var b = bulletPool.Get(muzzle.position, Quaternion.identity);
            if (b != null) b.Launch(initialDir);
        }
    }

    public void OnHpChanged(int currentHp)
    {
        if (sr == null || stageSprites.Length < 4) return;

        int idx = Mathf.Clamp(maxHP - currentHp, 0, 3);
        sr.sprite = stageSprites[idx];

        if (currentHp <= 0)
            stopped = true; // 発射停止（空見た目）
    }

    private Vector2 GetCardinalDirectionTo(Vector3 targetWorldPos)
    {
        Vector2 delta = (Vector2)(targetWorldPos - muzzle.position);
        if (delta.sqrMagnitude < 0.0001f) return Vector2.right;

        float ax = Mathf.Abs(delta.x);
        float ay = Mathf.Abs(delta.y);

        if (ax >= ay) return (delta.x >= 0f) ? Vector2.right : Vector2.left;
        return (delta.y >= 0f) ? Vector2.up : Vector2.down;
    }
}