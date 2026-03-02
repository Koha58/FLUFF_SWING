using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System;

/// <summary>
/// プレイヤーの周囲に SpawnDataSO のデータに基づいて
/// オブジェクト（Enemy / Coin）をスポーンし、プレイヤーから離れたらプールに返却する管理クラス。
/// オブジェクトプールを利用して効率的にスポーン管理を行う。
/// </summary>
public class SpawnManagerWithPool : MonoBehaviour
{
    /// <summary>プレイヤーの Transform。距離判定に使用</summary>
    public Transform player;

    /// <summary>プレイヤーからのスポーン有効範囲</summary>
    [SerializeField] private float spawnRangeDefault = 70f;
    [SerializeField] private float despawnRangeDefault = 70f;

    [SerializeField] private float spawnRangeSpool = 120f;     // 早めに出す
    [SerializeField] private float despawnRangeSpool = 200f;   // かなり遠くまで残す

    /// <summary>現在のシーン用の SpawnDataSO</summary>
    private SpawnDataSO spawnData;

    /// <summary>生成済みオブジェクトを ID で管理</summary>
    private readonly Dictionary<int, GameObject> spawnedObjects = new();

    // 倒されたが、まだ範囲内にいるため再スポーンをブロックすべきID
    private readonly HashSet<int> defeatedButInRangeIds = new();

    // id → entry を引けるようにする（拾った瞬間に正しいプールへ返すため）
    private readonly Dictionary<int, SpawnDataEntry> entryById = new();


    /// <summary>
    /// Start: シーン名に応じて SpawnDataSO をロード
    /// </summary>
    void Start()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        // Resources/SpawnData フォルダからシーン名の SpawnDataSO をロード
        spawnData = Resources.Load<SpawnDataSO>($"SpawnData/{sceneName}");

        if (spawnData == null)
        {
            Debug.LogError($"SpawnDataSO が見つかりません: Resources/SpawnData/{sceneName}");
        }

        if (spawnData != null)
        {
            entryById.Clear();
            foreach (var e in spawnData.entries)
                entryById[e.id] = e;
        }

    }

    void Update()
    {
        if (player == null || spawnData == null) return;

        foreach (var entry in spawnData.entries)
        {
            // プレイヤーとスポーンポイントの距離を判定（固定）
            float distance = Vector3.Distance(player.position, entry.position);

            float spawnRange = GetSpawnRange(entry);
            float despawnRange = GetDespawnRange(entry);

            bool canSpawn = distance <= spawnRange;
            bool shouldDespawnByDistance = distance > despawnRange;

            // --- 🎯 生成判定 ---
            // defeatedButInRangeIds に含まれていないことを確認
            if (canSpawn && !spawnedObjects.ContainsKey(entry.id) && !defeatedButInRangeIds.Contains(entry.id))
            {
                var newObj = SpawnFromPool(entry);
                if (newObj != null) spawnedObjects.Add(entry.id, newObj);
            }

            // --- 🎯 回収判定 ---
            // 1. 既にスポーンされている敵の回収 (プレイヤーが遠ざかった場合)
            if (spawnedObjects.TryGetValue(entry.id, out GameObject targetObj))
            {
                bool shouldDespawn = false;

                if (entry.type.Equals("coin", StringComparison.OrdinalIgnoreCase))
                {
                    // Coin (固定) → スポーンポイントが範囲外なら回収
                    shouldDespawn = shouldDespawnByDistance;
                }
                else if (entry.type.Equals("enemy", StringComparison.OrdinalIgnoreCase))
                {
                    shouldDespawn = shouldDespawnByDistance;
                }

                if (shouldDespawn)
                {
                    ReturnToPool(targetObj, entry);
                    // 回収したら、次のスポーンに備えてIDを削除
                    spawnedObjects.Remove(entry.id);
                }
            }

            // 2. 倒された敵のブロック解除判定
            if (defeatedButInRangeIds.Contains(entry.id))
            {
                // スポーンポイントが範囲外になったら、ブロックを解除（再スポーン可能にする）
                if (distance > despawnRange)
                {
                    defeatedButInRangeIds.Remove(entry.id);
                    Debug.Log($"[SpawnManager] Entry ID {entry.id} respawn block lifted.");
                }
            }
        }
    }

    /// <summary>
    /// SpawnDataEntry に応じてオブジェクトをプールから取得してスポーン
    /// </summary>
    /// <param name="entry">SpawnDataEntry</param>
    /// <returns>生成された GameObject、取得失敗なら null</returns>
    private GameObject SpawnFromPool(SpawnDataEntry entry)
    {
        string type = entry.type.ToLower();

        if (type == "enemy")
        {
            // Enemy は EnemyPool から取得
            string enemyName = System.IO.Path.GetFileName(entry.prefabName);
            var enemy = EnemyPool.Instance.GetFromPool(enemyName, entry.position);

            if (enemy != null)
            {
                var enemyCtrl = enemy.GetComponent<EnemyController>();
                if (enemyCtrl != null)
                {
                    // 1. スポーンマネージャーの参照とIDを渡す
                    enemyCtrl.Setup(this, entry.id);

                    // 2. パトロール敵なら、ここでPatrolStartXを設定する
                    // PatrolMoveStateSO.Enter に依存せず、スポーン位置を起点とする
                    if (enemyCtrl.Type == EnemyType.Patrol)
                    {
                        enemyCtrl.PatrolStartX = entry.position.x;
                        enemyCtrl.Direction = -1; // 初期方向も強制
                    }

                    // Spoolだけ向きを反映
                    if (enemyName.Equals("Spool", StringComparison.OrdinalIgnoreCase))
                    {
                        var spool = enemy.GetComponent<SpoolCannonEnemy>();
                        if (spool != null) spool.SetFireDirection(entry.dir);
                    }
                }

                return enemy.gameObject;
            }
            return null;
        }
        else if (type == "coin")
        {
            var coin = CoinPoolManager.Instance.GetCoin(entry.position);

            if (coin != null)
            {
                var coinCtrl = coin.GetComponent<Coin>();
                if (coinCtrl != null)
                {
                    coinCtrl.Setup(this, entry.id); // マネージャとIDを渡す
                }
            }

            return coin;
        }

        else
        {
            Debug.LogWarning($"Unknown spawn type: {entry.type}");
            return null;
        }
    }

    /// <summary>
    /// オブジェクトをプールに返却
    /// </summary>
    /// <param name="obj">返却する GameObject</param>
    /// <param name="entry">対応する SpawnDataEntry</param>
    private void ReturnToPool(GameObject obj, SpawnDataEntry entry)
    {
        if (entry.type == "enemy")
        {
            // Enemy は EnemyController を経由してプールに返却
            var enemyCtrl = obj.GetComponent<EnemyController>();
            if (enemyCtrl != null)
                EnemyPool.Instance.ReturnToPool(enemyCtrl);
            else
                Destroy(obj); // 取得できなければ破棄
        }
        else if (entry.type == "coin")
        {
            // Coin は CoinPoolManager に返却
            CoinPoolManager.Instance.ReturnCoin(obj);
        }
        else
        {
            // 未知のタイプは破棄
            Destroy(obj);
        }
    }

    /// <summary>
    /// オブジェクトが倒された（または永続的にプールに返却された）ことを通知し、
    /// SpawnManagerの管理対象から削除する。これにより、再度スポーン可能になる。
    /// </summary>
    public void NotifyObjectDestroyed(int entryId)
    {
        // id から entry を引く（coin/enemy どちらでもプール返却できる）
        if (!entryById.TryGetValue(entryId, out var entry))
            return;

        // spawnedObjects にいるならプールへ返す
        if (spawnedObjects.TryGetValue(entryId, out var obj))
        {
            ReturnToPool(obj, entry);
            spawnedObjects.Remove(entryId);
        }

        // 範囲内での再スポーンを禁止
        defeatedButInRangeIds.Add(entryId);

        Debug.Log($"[SpawnManager] Entry ID {entryId} consumed/destroyed. Blocking respawn until player leaves range.");
    }

    /// <summary>
    /// 指定されたエントリの「スポーン判定距離」を返す。
    /// 敵以外（coinなど）はデフォルト距離を使用。
    /// Spool（砲台）の場合のみ、専用の広いスポーン距離を使用する。
    /// </summary>
    private float GetSpawnRange(SpawnDataEntry entry)
    {
        // enemyタイプ以外（例：coin）はデフォルト距離
        if (!entry.type.Equals("enemy", StringComparison.OrdinalIgnoreCase))
            return spawnRangeDefault;

        // prefabName からファイル名のみ取得（パス除去）
        string enemyName = System.IO.Path.GetFileName(entry.prefabName);

        // Spool（砲台）の場合は広いスポーン距離を使用
        if (enemyName.Equals("Spool", StringComparison.OrdinalIgnoreCase))
            return spawnRangeSpool;

        // それ以外の敵は通常距離
        return spawnRangeDefault;
    }

    /// <summary>
    /// 指定されたエントリの「デスポーン（回収）判定距離」を返す。
    /// 敵以外はデフォルト距離を使用。
    /// Spoolのみ、より遠くまで残るよう専用の距離を使用する。
    /// </summary>
    private float GetDespawnRange(SpawnDataEntry entry)
    {
        // enemyタイプ以外（例：coin）はデフォルト距離
        if (!entry.type.Equals("enemy", StringComparison.OrdinalIgnoreCase))
            return despawnRangeDefault;

        // prefabName から敵名を取得
        string enemyName = System.IO.Path.GetFileName(entry.prefabName);

        // Spool（砲台）は消えにくくするため広いデスポーン距離を使用
        if (enemyName.Equals("Spool", StringComparison.OrdinalIgnoreCase))
            return despawnRangeSpool;

        // それ以外の敵は通常距離
        return despawnRangeDefault;
    }
}
