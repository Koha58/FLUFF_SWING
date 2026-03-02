using UnityEngine;

/// <summary>
/// 糸巻き砲台エネミー
/// ・一定間隔で弾を発射
/// ・Excel指定方向に向きを変更
/// ・HPに応じてスプライト変化
/// </summary>
public class SpoolCannonEnemy : MonoBehaviour
{
    // -------------------- 見た目 --------------------
    [SerializeField] private SpriteRenderer sr;          // 表示用
    [SerializeField] private Sprite[] stageSprites = new Sprite[4]; // HP段階ごとの見た目
    [SerializeField] private int maxHP = 3;

    // -------------------- 発射設定 --------------------
    [Header("Fire")]
    [SerializeField] private Transform muzzle;           // 発射位置
    [SerializeField] private ButtonBulletPool bulletPool; // 弾プール参照
    [SerializeField] private float fireInterval = 1.2f;  // 発射間隔

    // -------------------- 見た目角度補正 --------------------
    [Header("Visual")]
    [SerializeField] private float spriteAngleOffset = -90f;
    // 例：右向き(0°)で上を向いてしまう場合 -90 で補正

    // -------------------- 内部状態 --------------------
    private float timer;          // 発射タイマー
    private Vector2 fireDir = Vector2.right; // 現在の発射方向
    private bool stopped;         // 停止フラグ（HP0で停止）

    // -------------------- SE --------------------
    [SerializeField] private AudioClip fireSE;
    [SerializeField] private float fireSeMaxDistance = 18f; // 距離減衰最大距離
    [SerializeField] private float fireSeBaseVolume = 1f;   // 基本音量
    [SerializeField] private Transform seListener;          // リスナー（通常はPlayer）

    // 現在のスポーン方向（外部参照用）
    public SpawnDir CurrentDir { get; private set; } = SpawnDir.Right;

    // =====================================================
    // 初期化
    // =====================================================

    private void Awake()
    {
        // プール未設定なら自動取得
        if (bulletPool == null)
            bulletPool = FindFirstObjectByType<ButtonBulletPool>();
    }

    private void Start()
    {
        // SEリスナー未設定ならプレイヤー取得
        if (seListener == null)
        {
            var p = FindFirstObjectByType<PlayerMove>();
            if (p != null) seListener = p.transform;
        }
    }

    private void OnEnable()
    {
        timer = 0f;
        stopped = false;

        // 初期スプライト（HP満タン状態）
        if (sr != null && stageSprites.Length >= 4)
            sr.sprite = stageSprites[0];
    }

    // =====================================================
    // 発射処理
    // =====================================================

    private void Update()
    {
        if (stopped) return;                  // HP0なら停止
        if (bulletPool == null || muzzle == null) return;

        timer += Time.deltaTime;

        if (timer >= fireInterval)
        {
            timer -= fireInterval;

            // 弾取得
            var b = bulletPool.Get(muzzle.position, Quaternion.identity);
            if (b != null)
            {
                b.Launch(fireDir);

                // 発射SE再生（距離減衰あり）
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySpoolFireSE(
                        fireSE,
                        muzzle.position,
                        seListener,
                        fireSeMaxDistance,
                        fireSeBaseVolume
                    );
                }
            }
        }
    }

    // =====================================================
    // 発射方向設定（Excelから呼ばれる想定）
    // =====================================================

    public void SetFireDirection(SpawnDir dir)
    {
        CurrentDir = dir;

        // SpawnDir → Vector2変換
        fireDir = dir switch
        {
            SpawnDir.Up => Vector2.up,
            SpawnDir.Down => Vector2.down,
            SpawnDir.Left => Vector2.left,
            SpawnDir.Right => Vector2.right,
            _ => Vector2.right
        };

        // 角度計算（Z軸回転）
        float z = 0f;
        if (fireDir == Vector2.up) z = 90f;
        else if (fireDir == Vector2.left) z = 180f;
        else if (fireDir == Vector2.down) z = 270f;

        // 見た目だけ回転（親Transformは回さない）
        if (sr != null)
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, z + spriteAngleOffset);
        else
            transform.rotation = Quaternion.Euler(0f, 0f, z + spriteAngleOffset); // 保険
    }

    // =====================================================
    // HP段階変化
    // =====================================================

    public void OnHpChanged(int currentHp)
    {
        if (sr == null || stageSprites.Length < 4) return;

        // 残HPに応じて段階インデックス決定
        int idx = Mathf.Clamp(maxHP - currentHp, 0, 3);
        sr.sprite = stageSprites[idx];

        // HP0なら発射停止
        if (currentHp <= 0)
            stopped = true;
    }
}