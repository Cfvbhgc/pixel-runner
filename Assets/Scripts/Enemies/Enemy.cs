using UnityEngine;

namespace PixelRunner.Enemies
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public abstract class Enemy : MonoBehaviour
    {
        [SerializeField] protected int maxHealth = 1;
        [SerializeField] protected int contactDamage = 1;
        [SerializeField] protected float moveSpeed = 2f;

        protected int currentHealth;
        protected Rigidbody2D rb;
        protected SpriteRenderer spriteRenderer;
        protected bool isDead;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            currentHealth = maxHealth;
        }

        protected virtual void OnEnable()
        {
            currentHealth = maxHealth;
            isDead = false;
        }

        protected virtual void Update()
        {
            if (isDead) return;
            Move();
        }

        protected abstract void Move();

        public virtual void TakeDamage(int damage)
        {
            if (isDead) return;

            currentHealth -= damage;
            if (currentHealth <= 0)
            {
                Die();
            }
        }

        protected virtual void Die()
        {
            isDead = true;

            // Notify score manager
            Core.ScoreManager scoreManager = FindObjectOfType<Core.ScoreManager>();
            if (scoreManager != null)
            {
                scoreManager.AddKill();
            }

            // Notify achievement manager
            Achievements.AchievementManager am = Achievements.AchievementManager.Instance;
            if (am != null)
            {
                am.OnEnemyKilled();
            }

            gameObject.SetActive(false);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (isDead) return;

            if (collision.gameObject.CompareTag("Player"))
            {
                // Check if player is jumping on top of the enemy (stomp)
                float playerBottomY = collision.transform.position.y - 0.5f;
                float enemyTopY = transform.position.y + 0.3f;

                if (playerBottomY >= enemyTopY && collision.relativeVelocity.y < -1f)
                {
                    // Player stomped on enemy
                    TakeDamage(maxHealth);

                    // Bounce the player
                    Rigidbody2D playerRb = collision.gameObject.GetComponent<Rigidbody2D>();
                    if (playerRb != null)
                    {
                        playerRb.velocity = new Vector2(playerRb.velocity.x, 10f);
                    }
                }
                else
                {
                    // Enemy damages player
                    Player.PlayerHealth playerHealth = collision.gameObject.GetComponent<Player.PlayerHealth>();
                    if (playerHealth != null)
                    {
                        playerHealth.TakeDamage(contactDamage, transform.position);
                    }
                }
            }
        }
    }
}
