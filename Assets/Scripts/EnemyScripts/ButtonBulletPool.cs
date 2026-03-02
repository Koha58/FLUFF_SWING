using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ButtonBullet 用オブジェクトプール
/// ・事前生成（Prewarm）
/// ・最大アクティブ数制限
/// ・上限到達時はプレイヤーから最も遠い弾を回収
/// </summary>
public class ButtonBulletPool : MonoBehaviour
{
    [Header("Pool Settings")]
    [SerializeField] private ButtonBullet prefab;      // 生成する弾のPrefab
    [SerializeField] private int prewarmCount = 50;    // 起動時に事前生成する数
    [SerializeField] private int maxActiveCount = 100; // 同時に存在できる最大弾数
    [SerializeField] private Transform player;         // 距離判定用プレイヤー参照

    // 非アクティブ待機中の弾
    private readonly Queue<ButtonBullet> pool = new();

    // 現在アクティブな弾
    private readonly List<ButtonBullet> activeBullets = new();

    private void Awake()
    {
        // プレイヤー未設定の場合は自動取得
        if (player == null)
        {
            var p = FindFirstObjectByType<PlayerMove>();
            if (p != null) player = p.transform;
        }

        // 事前生成
        Prewarm(prewarmCount);
    }

    /// <summary>
    /// 指定数だけ弾を事前生成してプールに格納
    /// </summary>
    private void Prewarm(int count)
    {
        for (int i = 0; i < count; i++)
        {
            var b = CreateNew();
            b.gameObject.SetActive(false);
            pool.Enqueue(b);
        }
    }

    /// <summary>
    /// 新しい弾を生成
    /// </summary>
    private ButtonBullet CreateNew()
    {
        var b = Instantiate(prefab, transform);
        b.SetPool(this); // 自分のプール参照を渡す
        return b;
    }

    /// <summary>
    /// 弾を取得（発射時に呼ぶ）
    /// </summary>
    public ButtonBullet Get(Vector3 pos, Quaternion rot)
    {
        // 最大数を超える場合は最遠弾を回収
        if (activeBullets.Count >= maxActiveCount)
        {
            RemoveFarthestBullet();
        }

        // プールから取得（なければ新規生成）
        ButtonBullet b = (pool.Count > 0) ? pool.Dequeue() : CreateNew();

        // 位置・回転設定
        b.transform.SetPositionAndRotation(pos, rot);
        b.gameObject.SetActive(true);

        // アクティブ管理リストへ追加
        activeBullets.Add(b);

        return b;
    }

    /// <summary>
    /// 弾をプールへ戻す
    /// </summary>
    public void Return(ButtonBullet b)
    {
        // アクティブリストから除去
        if (activeBullets.Contains(b))
            activeBullets.Remove(b);

        // 非アクティブ化して待機キューへ
        b.gameObject.SetActive(false);
        pool.Enqueue(b);
    }

    /// <summary>
    /// プレイヤーから最も遠い弾を回収する
    /// </summary>
    private void RemoveFarthestBullet()
    {
        if (player == null || activeBullets.Count == 0) return;

        ButtonBullet farthest = null;
        float maxDist = -1f;

        Vector2 playerPos = player.position;

        foreach (var b in activeBullets)
        {
            // 距離の二乗で比較（sqrtを避けて軽量化）
            float dist = (b.transform.position - (Vector3)playerPos).sqrMagnitude;

            if (dist > maxDist)
            {
                maxDist = dist;
                farthest = b;
            }
        }

        // 最遠弾をプールへ戻す
        if (farthest != null)
        {
            Return(farthest);
        }
    }
}