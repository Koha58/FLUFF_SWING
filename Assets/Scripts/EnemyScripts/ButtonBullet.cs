using UnityEngine;
using System.Collections;

/// <summary>
/// ボタン弾クラス
/// ・発射後は直進
/// ・地面ヒットで落下状態へ移行
/// ・一定時間後にプールへ返却
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class ButtonBullet : MonoBehaviour
{
    // -------------------- 参照 --------------------
    [Header("Refs")]
    [SerializeField] private Rigidbody2D rb;   // 物理制御用
    [SerializeField] private Collider2D col;   // 当たり判定

    // -------------------- 移動設定 --------------------
    [Header("Move")]
    [SerializeField] private float speed = 2f;     // 初速
    [SerializeField] private float lifeTime = 6f;  // 飛行中の最大生存時間

    // -------------------- ダメージ --------------------
    [Header("Damage")]
    [SerializeField] private int damage = 1;

    // -------------------- エフェクト --------------------
    [Header("Effect")]
    [SerializeField] private GameObject smokeObject;  // 飛行中の煙
    [SerializeField] private float smokeDelay = 0.5f; // 表示遅延

    // -------------------- 地面ヒット後 --------------------
    [Header("Ground Fall")]
    [SerializeField] private float fallGravity = 3f;       // 落下重力
    [SerializeField] private float returnAfterFall = 2f;   // 落下後返却までの時間

    // -------------------- SE --------------------
    [Header("SE")]
    [SerializeField] private AudioClip hitGroundSE;
    [SerializeField] private float hitSeVolume = DEFAULT_HIT_SE_VOLUME;
    [SerializeField] private float hitSeMaxDistance = DEFAULT_HIT_SE_DISTANCE;

    // SEデフォルト値
    private const float DEFAULT_HIT_SE_VOLUME = 1f;
    private const float DEFAULT_HIT_SE_DISTANCE = 6f;

    // -------------------- 内部状態 --------------------
    private float alive;             // 生存時間カウント
    private bool hasHitGround;       // 地面ヒット済みフラグ
    private Coroutine smokeCo;       // 煙遅延表示コルーチン

    // 所属プール参照
    private ButtonBulletPool pool;

    // =====================================================
    // 初期化
    // =====================================================

    private void Awake()
    {
        // 未設定なら自動取得
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (col == null) col = GetComponent<Collider2D>();
    }

    /// <summary>
    /// プール登録
    /// </summary>
    public void SetPool(ButtonBulletPool p) => pool = p;

    /// <summary>
    /// 再利用時の初期化処理（重要）
    /// </summary>
    private void OnEnable()
    {
        alive = 0f;
        hasHitGround = false;

        // 煙リセット
        if (smokeObject != null) smokeObject.SetActive(false);

        if (smokeCo != null) StopCoroutine(smokeCo);
        smokeCo = null;

        // 物理初期化（直進モード）
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        // 飛行中はトリガー判定
        col.isTrigger = true;
        col.enabled = true;
    }

    // =====================================================
    // 発射処理
    // =====================================================

    /// <summary>
    /// 指定方向へ発射
    /// </summary>
    public void Launch(Vector2 dir)
    {
        dir = dir.normalized;

        rb.linearVelocity = dir * speed;
        RotateToDirection(dir);

        // 煙の遅延表示
        if (smokeDelay > 0f && smokeObject != null)
            smokeCo = StartCoroutine(ShowSmokeAfterDelay());
    }

    /// <summary>
    /// 進行方向に回転
    /// </summary>
    private void RotateToDirection(Vector2 dir)
    {
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    /// <summary>
    /// 一定時間後に煙を表示
    /// </summary>
    private IEnumerator ShowSmokeAfterDelay()
    {
        yield return new WaitForSeconds(smokeDelay);

        if (!hasHitGround && smokeObject != null)
            smokeObject.SetActive(true);

        smokeCo = null;
    }

    // =====================================================
    // 飛行中管理
    // =====================================================

    private void Update()
    {
        if (hasHitGround) return;

        alive += Time.deltaTime;

        // 飛行時間超過で回収
        if (alive >= lifeTime)
            ReturnToPool();
    }

    // =====================================================
    // 衝突判定
    // =====================================================

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHitGround) return;

        // プレイヤーにヒット
        if (other.CompareTag("Player"))
        {
            other.GetComponent<IDamageable>()?.TakeDamage(damage);
            return;
        }

        // 地面にヒット
        if (other.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            StartFall();
        }
    }

    // =====================================================
    // 地面ヒット後処理
    // =====================================================

    private void StartFall()
    {
        hasHitGround = true;

        // 地面ヒットSE（距離減衰付き）
        if (hitGroundSE != null && AudioManager.Instance != null)
        {
            var player = FindFirstObjectByType<PlayerMove>();
            if (player != null)
            {
                AudioManager.Instance.PlaySEWithDistance(
                    hitGroundSE,
                    transform.position,
                    player.transform,
                    hitSeMaxDistance,
                    hitSeVolume
                );
            }
        }

        // 煙停止
        if (smokeObject != null) smokeObject.SetActive(false);

        // 直進停止 → 落下モードへ変更
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = fallGravity;
        rb.angularVelocity = Random.Range(-200f, 200f);

        // 物理衝突有効化
        col.isTrigger = false;

        // 一定時間後に回収
        Invoke(nameof(ReturnToPool), returnAfterFall);
    }

    // =====================================================
    // プール返却
    // =====================================================

    private void ReturnToPool()
    {
        CancelInvoke(nameof(ReturnToPool));

        if (smokeCo != null) StopCoroutine(smokeCo);
        smokeCo = null;

        if (pool != null)
            pool.Return(this);
        else
            gameObject.SetActive(false); // フォールバック
    }
}