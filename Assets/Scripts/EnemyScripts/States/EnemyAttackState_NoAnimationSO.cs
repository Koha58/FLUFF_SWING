using UnityEngine;

/// <summary>
/// アニメーションを使わない敵用の攻撃ステート
/// （Spoolなど）
/// </summary>
[CreateAssetMenu(menuName = "State/EnemyAttackState_NoAnimation")]
public class EnemyAttackState_NoAnimationSO : EnemyStateSO
{
    public override void Enter(EnemyController owner)
    {
        // アニメ無し：何もしない
        // 必要なら owner.AttackIfPossible(); をここで1回だけ呼ぶ、なども可
    }

    public override void Tick(EnemyController owner, float deltaTime)
    {

    }

    public override void Exit(EnemyController owner) { }
}