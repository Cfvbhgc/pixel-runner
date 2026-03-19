using UnityEngine;

namespace PixelRunner.Level
{
    public class ObstacleSpawner : MonoBehaviour
    {
        [SerializeField] private GameObject patrolEnemyPrefab;
        [SerializeField] private GameObject flyingEnemyPrefab;
        [SerializeField] private float baseEnemySpawnChance = 0.15f;
        [SerializeField] private float maxEnemySpawnChance = 0.5f;
        [SerializeField] private float flyingEnemyMinDifficulty = 0.3f;

        public void TrySpawnEnemy(Chunk chunk, float platformX, float platformY, float platformWidth, float difficulty)
        {
            float spawnChance = Mathf.Lerp(baseEnemySpawnChance, maxEnemySpawnChance, difficulty);

            if (Random.value > spawnChance) return;

            // Decide enemy type
            bool canSpawnFlying = difficulty >= flyingEnemyMinDifficulty && flyingEnemyPrefab != null;
            bool spawnFlying = canSpawnFlying && Random.value < 0.4f;

            if (spawnFlying)
            {
                SpawnFlyingEnemy(chunk, platformX, platformY);
            }
            else if (patrolEnemyPrefab != null && platformWidth >= 3f)
            {
                SpawnPatrolEnemy(chunk, platformX, platformY, platformWidth);
            }
        }

        private void SpawnPatrolEnemy(Chunk chunk, float platformX, float platformY, float platformWidth)
        {
            float enemyY = platformY + 0.75f;
            Vector3 pos = new Vector3(platformX, enemyY, 0f);
            GameObject enemy = Instantiate(patrolEnemyPrefab, pos, Quaternion.identity);

            Enemies.PatrolEnemy patrol = enemy.GetComponent<Enemies.PatrolEnemy>();
            if (patrol != null)
            {
                float halfWidth = platformWidth * 0.4f;
                patrol.SetPatrolPoints(
                    new Vector2(platformX - halfWidth, enemyY),
                    new Vector2(platformX + halfWidth, enemyY)
                );
            }

            chunk.AddEnemy(enemy);
        }

        private void SpawnFlyingEnemy(Chunk chunk, float platformX, float platformY)
        {
            float enemyY = platformY + Random.Range(2f, 4f);
            Vector3 pos = new Vector3(platformX, enemyY, 0f);
            GameObject enemy = Instantiate(flyingEnemyPrefab, pos, Quaternion.identity);
            chunk.AddEnemy(enemy);
        }
    }
}
