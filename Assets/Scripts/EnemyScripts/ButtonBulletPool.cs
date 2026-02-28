using System.Collections.Generic;
using UnityEngine;

public class ButtonBulletPool : MonoBehaviour
{
    [SerializeField] private ButtonBullet prefab;
    [SerializeField] private int prewarmCount = 50;
    [SerializeField] private int maxActiveCount = 100;
    [SerializeField] private Transform player;

    private readonly Queue<ButtonBullet> pool = new();
    private readonly List<ButtonBullet> activeBullets = new();

    private void Awake()
    {
        if (player == null)
        {
            var p = FindFirstObjectByType<PlayerMove>();
            if (p != null) player = p.transform;
        }

        Prewarm(prewarmCount);
    }

    private void Prewarm(int count)
    {
        for (int i = 0; i < count; i++)
        {
            var b = CreateNew();
            b.gameObject.SetActive(false);
            pool.Enqueue(b);
        }
    }

    private ButtonBullet CreateNew()
    {
        var b = Instantiate(prefab, transform);
        b.SetPool(this);
        return b;
    }

    public ButtonBullet Get(Vector3 pos, Quaternion rot)
    {
        // 🔹上限到達時 → 一番遠い弾を削除
        if (activeBullets.Count >= maxActiveCount)
        {
            RemoveFarthestBullet();
        }

        ButtonBullet b = (pool.Count > 0) ? pool.Dequeue() : CreateNew();

        b.transform.SetPositionAndRotation(pos, rot);
        b.gameObject.SetActive(true);

        activeBullets.Add(b);

        return b;
    }

    public void Return(ButtonBullet b)
    {
        if (activeBullets.Contains(b))
            activeBullets.Remove(b);

        b.gameObject.SetActive(false);
        pool.Enqueue(b);
    }

    private void RemoveFarthestBullet()
    {
        if (player == null || activeBullets.Count == 0) return;

        ButtonBullet farthest = null;
        float maxDist = -1f;

        Vector2 playerPos = player.position;

        foreach (var b in activeBullets)
        {
            float dist = (b.transform.position - (Vector3)playerPos).sqrMagnitude;
            if (dist > maxDist)
            {
                maxDist = dist;
                farthest = b;
            }
        }

        if (farthest != null)
        {
            Return(farthest);
        }
    }
}