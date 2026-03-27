# PixelRunner -- 2D Platformer

A Unity 2D endless runner/platformer with procedural level generation.

## Features
- Procedural level generation with increasing difficulty
- Precise jumping mechanics (coyote time, jump buffering, variable height)
- Multiple enemy types (patrol, flying)
- Coin collection and scoring system
- Achievement system (10+ achievements)
- Object pooling for performance
- High score persistence

## Tech Stack
- Unity 2022.3+ (LTS)
- C# scripts only (this repo contains scripts, not full Unity project)

## Setup
1. Create a new Unity 2D project
2. Copy the `Assets/Scripts/` folder into your project
3. Set up the scene:
   - Create Player GameObject with Rigidbody2D, BoxCollider2D, attach PlayerController, PlayerHealth, PlayerAnimator
   - Create empty GameObject for LevelGenerator
   - Create empty GameObject for GameManager (will auto-persist)
   - Create enemy prefabs with Enemy scripts
   - Create coin prefab with Coin script
4. Configure serialized fields in Inspector

## Scripts Overview
| Script | Purpose |
|--------|---------|
| PlayerController | Movement, jumping, wall mechanics |
| LevelGenerator | Procedural platform/obstacle creation |
| GameManager | Game state, score, progression |
| Enemy/PatrolEnemy/FlyingEnemy | Enemy AI behaviors |
| AchievementManager | Track and unlock achievements |
| ObjectPool | Reusable object pooling |

## Controls
- Arrow Keys / A,D -- Move
- Space -- Jump (hold for higher)
- Escape -- Pause
