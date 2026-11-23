using UnityEngine;

public class KillZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        // Only the Player root (CharacterController) has the Player tag. Ragdoll bones and guards don't.
        if (!other.CompareTag("Player"))
            return;

        // Kill through Health so Health.IsDead and regen stay correct. HealthMax is always enough.
        Health health = other.GetComponentInChildren<Health>();
        if (health != null)
        {
            if (!health.IsDead)
                health.TakeDamage(health.HealthMax);
            return;
        }

        // No Health on the player: die directly.
        PlayerDeath playerDeath = other.GetComponentInChildren<PlayerDeath>();
        if (playerDeath != null)
            playerDeath.Die();
    }


    private void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(box.center, box.size);
    }

}
