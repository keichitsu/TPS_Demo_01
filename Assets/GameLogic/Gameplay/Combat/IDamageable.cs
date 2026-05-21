// Desc: 伤害接口
// Func : 所有可接受伤害的对象（玩家、敌人）都应实现此接口
// Time: 2026-05-21

public interface IDamageable
{
    void TakeDamage(float damage, ulong attackerId);
}
