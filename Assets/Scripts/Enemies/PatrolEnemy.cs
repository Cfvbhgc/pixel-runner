using UnityEngine;

namespace PixelRunner.Enemies
{
    public class PatrolEnemy : Enemy
    {
        [SerializeField] private Vector2 pointA;
        [SerializeField] private Vector2 pointB;
        [SerializeField] private float waitTimeAtPoint = 0.5f;

        private bool _movingToB = true;
        private float _waitTimer;
        private bool _waiting;

        public void SetPatrolPoints(Vector2 a, Vector2 b)
        {
            pointA = a;
            pointB = b;
        }

        protected override void Move()
        {
            if (_waiting)
            {
                _waitTimer -= Time.deltaTime;
                if (_waitTimer <= 0f)
                {
                    _waiting = false;
                }
                return;
            }

            Vector2 target = _movingToB ? pointB : pointA;
            Vector2 currentPos = rb.position;

            Vector2 direction = (target - currentPos).normalized;
            rb.velocity = new Vector2(direction.x * moveSpeed, rb.velocity.y);

            // Flip sprite based on movement direction
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = direction.x < 0f;
            }

            // Check if reached target
            if (Vector2.Distance(new Vector2(currentPos.x, 0), new Vector2(target.x, 0)) < 0.2f)
            {
                _movingToB = !_movingToB;
                _waiting = true;
                _waitTimer = waitTimeAtPoint;
                rb.velocity = new Vector2(0f, rb.velocity.y);
            }
        }
    }
}
