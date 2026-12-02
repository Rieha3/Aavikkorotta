using UnityEngine;

public interface IDamageable
{
    void TakeDamage(float damage);
    void BreakSomething(Vector3 playerPos);
    bool IsDead();
}
