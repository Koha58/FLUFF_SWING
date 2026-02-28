using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Collider2D))]
public class ButtonBullet : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Collider2D col;

    [Header("Move")]
    [SerializeField] private float speed = 2f;
    [SerializeField] private float lifeTime = 6f;

    [Header("Damage")]
    [SerializeField] private int damage = 1;

    [Header("Effect")]
    [SerializeField] private GameObject smokeObject;
    [SerializeField] private float smokeDelay = 1f;

    [Header("Ground Fall")]
    [SerializeField] private float fallGravity = 3f;
    [SerializeField] private float returnAfterFall = 2f;

    private float alive;
    private bool hasHitGround;
    private Coroutine smokeCo;

    // プール参照
    private ButtonBulletPool pool;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (col == null) col = GetComponent<Collider2D>();
    }

    public void SetPool(ButtonBulletPool p) => pool = p;

    private void OnEnable()
    {
        // ここで「再利用時の初期化」を必ず行う
        alive = 0f;
        hasHitGround = false;

        if (smokeObject != null) smokeObject.SetActive(false);

        if (smokeCo != null) StopCoroutine(smokeCo);
        smokeCo = null;

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        col.isTrigger = true;
        col.enabled = true;
    }

    public void Launch(Vector2 dir)
    {
        dir = dir.normalized;

        rb.linearVelocity = dir * speed;

        RotateToDirection(dir);

        // 煙の遅延表示
        if (smokeDelay > 0f && smokeObject != null)
            smokeCo = StartCoroutine(ShowSmokeAfterDelay());
    }

    private void RotateToDirection(Vector2 dir)
    {
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private IEnumerator ShowSmokeAfterDelay()
    {
        yield return new WaitForSeconds(smokeDelay);
        if (!hasHitGround && smokeObject != null)
            smokeObject.SetActive(true);
        smokeCo = null;
    }

    private void Update()
    {
        if (hasHitGround) return;

        alive += Time.deltaTime;
        if (alive >= lifeTime)
            ReturnToPool();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHitGround) return;

        if (other.CompareTag("Player"))
        {
            other.GetComponent<IDamageable>()?.TakeDamage(damage);
            return;
        }

        if (other.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            StartFall();
        }
    }

    private void StartFall()
    {
        hasHitGround = true;

        // 煙を消す
        if (smokeObject != null) smokeObject.SetActive(false);

        // 直進停止→落下
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = fallGravity;
        rb.angularVelocity = Random.Range(-200f, 200f);

        // Triggerのままだと床をすり抜けるので、落下中に「衝突させたい」なら false にする
        // すり抜けでいいならこのままでOK
        col.isTrigger = false;

        Invoke(nameof(ReturnToPool), returnAfterFall);
    }

    private void ReturnToPool()
    {
        CancelInvoke(nameof(ReturnToPool));

        if (smokeCo != null) StopCoroutine(smokeCo);
        smokeCo = null;

        // ここで無効化（プールに戻す）
        if (pool != null) pool.Return(this);
        else gameObject.SetActive(false); // 念のため
    }
}