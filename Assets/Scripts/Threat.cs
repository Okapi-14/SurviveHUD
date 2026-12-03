using UnityEngine;

public class Threat : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] private float health = 100f;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float moveSpeed = 2.2f;
    [SerializeField] private float detectionRange = 15f;
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float attackDamage = 12f;

    private float _timer;

    public void Hit(float damage)
    {
        health -= damage;
        if (health <= 0f)
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        var player = Survival.Instance;
        if (!player || player.Dead || player.Won) return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.transform.position);
        _timer -= Time.deltaTime;

        // Si le joueur est à portée de détection mais hors de portée d'attaque, la menace s'approche
        if (distanceToPlayer < detectionRange && distanceToPlayer > attackRange)
        {
            Vector3 direction = player.transform.position - transform.position;
            direction.y = 0f; // Garde le mouvement à plat sur le sol
            transform.position += direction.normalized * moveSpeed * Time.deltaTime;

            // Fait pivoter l'ennemi pour qu'il regarde vers le joueur
            if (direction != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }

        // Si le joueur est à portée d'attaque et que le délai est écoulé
        if (distanceToPlayer <= attackRange && _timer <= 0f)
        {
            player.Hurt(attackDamage, true); // Inflige des dégâts et fait saigner
            _timer = attackCooldown;
        }
    }
}