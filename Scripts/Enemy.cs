using Godot;
using System;

public enum EnemyType
{
	Patrol,   // Moves along set path
	Chaser,   // Follows the player
	Fast,     // High speed, low HP
	Tank,     // Slow, requires multiple hits
	Shark,    // Fast, constantly hunts player, no shooting, bites on contact
	Pyramid,  // Purple upside-down pyramid, slow, high HP, deflects bullets, spawns worms
	Ghost     // Blue pacman with feet, hunts like shark but slower, deflects bullets at high rate
}




public partial class Enemy : CharacterBody2D
{
	[Export]
	public EnemyType EnemyType = EnemyType.Patrol;
	
	[Export]
	public float Speed = 100.0f;
	
	[Export]
	public int MaxHealth = 1;
	
	[Export]
	public int ScoreValue = 100;
	
	[Export]
	public float ChaseRange = 200.0f;
	
	[Export]
	public PackedScene BulletScene;
	
	[Export]
	public float ShootCooldown = 2.0f;
	
	[Export]
	public PackedScene WormScene; // Scene for spawning worms (Pyramid only)
	
	private int _currentHealth;

	private float _shootTimer = 0f;
	private Vector2 _moveDirection = Vector2.Right;
	private float _directionChangeTimer = 0f;
	
	private Node2D _playerNode;
	private Player _player;
	private Sprite2D _sprite;
	private GameManager _gameManager;
	private AudioManager _audioManager;
	private MazeManager _mazeManager;

	
	// Patrol waypoints
	private Vector2[] _patrolPoints;
	private int _currentPatrolIndex = 0;
	
	// Wall avoidance state
	private float _stuckTimer = 0f;
	private Vector2 _lastPosition;
	private const float StuckThreshold = 0.5f; // Time before considering stuck
	private float _cumulativeMovement = 0f; // Track total movement to detect oscillation


	public override void _Ready()
	{
		_currentHealth = MaxHealth;
		
		// Find the player - try multiple approaches
		FindPlayer();




		_sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		_gameManager = GetNodeOrNull<GameManager>("/root/GameManager");
		_audioManager = GetNodeOrNull<AudioManager>("/root/AudioManager");
		_mazeManager = GetNodeOrNull<MazeManager>("/root/Game/MazeManager");
		if (_mazeManager == null)
			_mazeManager = GetNodeOrNull<MazeManager>("/root/StartScreen/MazeManager");
		
		AddToGroup("enemies");
		
		_lastPosition = GlobalPosition;
		
		// Connect body entered signal for player collision
		// CharacterBody2D doesn't have BodyEntered, so we use Area2D approach
		// Instead, collision with player is handled by the player's Area2D or direct overlap

		
		// Initialize based on type
		switch (EnemyType)
		{
			case EnemyType.Fast:
				Speed = 200.0f;
				MaxHealth = 1;
				ScoreValue = 150;
				break;
			case EnemyType.Tank:
				Speed = 60.0f;
				MaxHealth = 3;
				ScoreValue = 300;
				break;
			case EnemyType.Chaser:
				Speed = 80.0f;
				MaxHealth = 1;
				ScoreValue = 200;
				ChaseRange = 150.0f;
				break;

			case EnemyType.Shark:
				Speed = 160.0f; // Fast but manageable - player can react
				MaxHealth = 2;
				ScoreValue = 400;
				ChaseRange = 300.0f; // Chase range - will hunt when player is nearby
				break;


			case EnemyType.Pyramid:
				Speed = 40.0f; // Very slow
				MaxHealth = 5; // High HP - takes many hits
				ScoreValue = 500;
				ChaseRange = 400.0f;
				ShootCooldown = 4.0f; // Shoots bullets slowly
				break;

			case EnemyType.Ghost:
				Speed = 120.0f; // Slower than shark (250)
				MaxHealth = 2;
				ScoreValue = 350;
				ChaseRange = 300.0f;
				break;

			case EnemyType.Patrol:


			default:
				Speed = 100.0f;
				MaxHealth = 1;
				ScoreValue = 100;
				break;
		}

		
		_currentHealth = MaxHealth;
		_directionChangeTimer = GD.Randf() * 2.0f + 1.0f;
	}

	public override void _Process(double delta)
	{
		if (_currentHealth <= 0) return;
		
		// Update shoot timer
		if (_shootTimer > 0)
		{
			_shootTimer -= (float)delta;
		}
		
		// Handle shooting for enemies that can shoot
		if (BulletScene != null && _shootTimer <= 0 && _playerNode != null)
		{
			float distanceToPlayer = GlobalPosition.DistanceTo(_playerNode.GlobalPosition);
			if (distanceToPlayer < ChaseRange * 1.5f)
			{
				if (EnemyType == EnemyType.Pyramid)
				{
					PyramidShoot();
				}
				else
				{
					ShootAtPlayer();
				}
				_shootTimer = ShootCooldown;
			}
		}


	}

	public override void _PhysicsProcess(double delta)
	{
		if (_currentHealth <= 0)
		{
			Velocity = Vector2.Zero;
			return;
		}
		
		// Keep trying to find the player if not found yet
		// (needed for StartScreen where enemies are spawned during MazeManager._Ready()
		//  before the DemoPlayer has been added to the "player" group)
		if (_playerNode == null)
		{
			FindPlayer();
		}
		
		switch (EnemyType)
		{
			case EnemyType.Patrol:
				PatrolBehavior(delta);
				break;
			case EnemyType.Chaser:
				ChaseBehavior(delta);
				break;
			case EnemyType.Fast:
				ChaseBehavior(delta);
				break;
			case EnemyType.Tank:
				ChaseBehavior(delta);
				break;
			case EnemyType.Shark:
				SharkBehavior(delta);
				break;
			case EnemyType.Pyramid:
				PyramidBehavior(delta);
				break;
			case EnemyType.Ghost:
				SharkBehavior(delta); // Ghost uses same hunting behavior as Shark but slower
				break;
		}



		
		// Track if we're stuck (not making progress)
		// Use cumulative movement over time to detect oscillation (back-and-forth)
		float movementThisFrame = GlobalPosition.DistanceTo(_lastPosition);
		_cumulativeMovement += movementThisFrame;
		
		if (movementThisFrame < 1.0f)
		{
			_stuckTimer += (float)delta;
		}
		else
		{
			// Reset stuck timer if we moved a meaningful amount
			_stuckTimer = 0f;
		}
		
		// Also check cumulative movement over 1 second - if total movement is very low, we're stuck
		if (_stuckTimer >= StuckThreshold || (_cumulativeMovement < 10.0f && _stuckTimer > 0.1f))
		{
			// We're stuck! Pick a new direction
			_moveDirection = PickRandomOpenDirection();
			_stuckTimer = 0f;
			_cumulativeMovement = 0f;
		}
		
		// Reset cumulative movement periodically (every ~60 frames)
		if (_cumulativeMovement > 1000.0f)
			_cumulativeMovement = 0f;
		
		_lastPosition = GlobalPosition;

		
		MoveAndSlide();
		
		// Wrap around maze edges
		if (_mazeManager != null)
		{
			GlobalPosition = _mazeManager.WrapPosition(GlobalPosition);
		}
		
		// Check for collision with player
		for (int i = 0; i < GetSlideCollisionCount(); i++)
		{
			KinematicCollision2D collision = GetSlideCollision(i);
			if (collision.GetCollider() is Player player)
			{
				player.TakeDamage(1);
			}
		}

		
		// Update sprite direction
		if (_sprite != null && Velocity != Vector2.Zero)
		{
			_sprite.FlipH = Velocity.X < 0;
		}

	}

	private void PatrolBehavior(double delta)
	{
		// Simple patrol: move in a direction, change after timer or on wall hit
		_directionChangeTimer -= (float)delta;
		
		if (_directionChangeTimer <= 0 || IsOnWall())
		{
			// Pick a new random direction
			Vector2[] directions = { Vector2.Right, Vector2.Left, Vector2.Up, Vector2.Down };
			_moveDirection = directions[GD.RandRange(0, 3)];
			_directionChangeTimer = GD.Randf() * 3.0f + 1.0f;
		}
		
		Velocity = _moveDirection * Speed;
	}

	private void ChaseBehavior(double delta)
	{
		if (_playerNode == null) return;
		
		float distanceToPlayer = GlobalPosition.DistanceTo(_playerNode.GlobalPosition);
		
		if (distanceToPlayer < ChaseRange)
		{
			// Chase the player - snap to cardinal directions
			Vector2 directionToPlayer = (_playerNode.GlobalPosition - GlobalPosition).Normalized();
			// Snap to cardinal directions
			if (Mathf.Abs(directionToPlayer.X) >= Mathf.Abs(directionToPlayer.Y))
			{
				_moveDirection = new Vector2(Mathf.Sign(directionToPlayer.X), 0);
			}
			else
			{
				_moveDirection = new Vector2(0, Mathf.Sign(directionToPlayer.Y));
			}
			Velocity = _moveDirection * Speed;
		}
		else
		{
			// Wander randomly
			PatrolBehavior(delta);
		}
	}



	private void SharkBehavior(double delta)
	{
		if (_playerNode == null) return;
		
		// If the player is dead, patrol around instead of standing still
		if (_player != null && _player.IsDead())
		{
			PatrolBehavior(delta);
			return;
		}
		
		// Shark constantly hunts the player regardless of distance
		Vector2 directionToPlayer = (_playerNode.GlobalPosition - GlobalPosition).Normalized();
		
		// Snap to cardinal directions
		if (Mathf.Abs(directionToPlayer.X) >= Mathf.Abs(directionToPlayer.Y))
		{
			_moveDirection = new Vector2(Mathf.Sign(directionToPlayer.X), 0);
		}
		else
		{
			_moveDirection = new Vector2(0, Mathf.Sign(directionToPlayer.Y));
		}
		
		// If hitting a wall, try the other axis direction
		if (IsOnWall())
		{
			// Try the perpendicular direction instead
			if (_moveDirection.X != 0)
			{
				// Was moving horizontally, try vertical toward player
				float vertDir = Mathf.Sign(_playerNode.GlobalPosition.Y - GlobalPosition.Y);
				_moveDirection = new Vector2(0, vertDir);
			}
			else
			{
				// Was moving vertically, try horizontal toward player
				float horizDir = Mathf.Sign(_playerNode.GlobalPosition.X - GlobalPosition.X);
				_moveDirection = new Vector2(horizDir, 0);
			}
		}
		
		Velocity = _moveDirection * Speed;
	}




	private void PyramidBehavior(double delta)
	{
		if (_playerNode == null) return;
		
		// If the player is dead, patrol around
		if (_player != null && _player.IsDead())
		{
			PatrolBehavior(delta);
			return;
		}
		
		// Slowly chase the player
		float distanceToPlayer = GlobalPosition.DistanceTo(_playerNode.GlobalPosition);
		
		if (distanceToPlayer < ChaseRange)
		{
			Vector2 directionToPlayer = (_playerNode.GlobalPosition - GlobalPosition).Normalized();
			if (Mathf.Abs(directionToPlayer.X) >= Mathf.Abs(directionToPlayer.Y))
			{
				_moveDirection = new Vector2(Mathf.Sign(directionToPlayer.X), 0);
			}
			else
			{
				_moveDirection = new Vector2(0, Mathf.Sign(directionToPlayer.Y));
			}
			Velocity = _moveDirection * Speed;
		}
		else
		{
			PatrolBehavior(delta);
		}
		
		// Pyramid also shoots bullets (handled in _Process)
		// Pyramid also spawns worms periodically (handled in _Process via shoot timer)
	}

	
	/// <summary>
	/// Pyramid-specific shoot: sometimes spawns a worm instead of a bullet.
	/// </summary>
	private void PyramidShoot()
	{
		if (_playerNode == null) return;
		
		// 40% chance to spawn a worm instead of shooting a bullet
		if (WormScene != null && GD.Randf() < 0.4f)
		{
			SpawnWorm();
		}
		else if (BulletScene != null)
		{
			// Shoot a bullet at the player
			Vector2 directionToPlayer = (_playerNode.GlobalPosition - GlobalPosition).Normalized();

			Vector2 shootDirection;
			if (Mathf.Abs(directionToPlayer.X) >= Mathf.Abs(directionToPlayer.Y))
			{
				shootDirection = new Vector2(Mathf.Sign(directionToPlayer.X), 0);
			}
			else
			{
				shootDirection = new Vector2(0, Mathf.Sign(directionToPlayer.Y));
			}
			
			Bullet bullet = BulletScene.Instantiate<Bullet>();
			GetParent().AddChild(bullet);
			bullet.GlobalPosition = GlobalPosition;
			bullet.SetDirection(shootDirection);
			bullet.IsPlayerBullet = false;
		}
	}
	
	private void SpawnWorm()
	{
		if (WormScene == null) return;
		
		// Get the maze manager to check for valid positions
		MazeManager mazeManager = GetNodeOrNull<MazeManager>("/root/Game/MazeManager");
		if (mazeManager == null) return;
		
		// Try to find a valid open cell adjacent to the pyramid
		Vector2[] offsets = { Vector2.Right * 32, Vector2.Left * 32, Vector2.Up * 32, Vector2.Down * 32 };
		
		// Shuffle offsets to try random order
		for (int i = offsets.Length - 1; i > 0; i--)
		{
			int j = GD.RandRange(0, i);
			Vector2 temp = offsets[i];
			offsets[i] = offsets[j];
			offsets[j] = temp;
		}
		
		Vector2? validPosition = null;
		foreach (Vector2 offset in offsets)
		{
			Vector2 testPos = GlobalPosition + offset;
			// Check if this position is in an open cell (not a wall)
			if (mazeManager.IsPositionOpen(testPos))
			{
				validPosition = testPos;
				break;
			}
		}
		
		// If no valid adjacent position found, place at pyramid's position
		if (validPosition == null)
		{
			validPosition = GlobalPosition;
		}
		
		Worm worm = WormScene.Instantiate<Worm>();
		GetParent().AddChild(worm);
		worm.GlobalPosition = validPosition.Value;
		
		// Give the worm a bullet scene to shoot with
		worm.BulletScene = BulletScene;
	}


	private void ShootAtPlayer()


	{
		if (BulletScene == null || _playerNode == null) return;
		
		Vector2 directionToPlayer = (_playerNode.GlobalPosition - GlobalPosition).Normalized();

		
		// Snap to cardinal directions
		Vector2 shootDirection;
		if (Mathf.Abs(directionToPlayer.X) >= Mathf.Abs(directionToPlayer.Y))
		{
			shootDirection = new Vector2(Mathf.Sign(directionToPlayer.X), 0);
		}
		else
		{
			shootDirection = new Vector2(0, Mathf.Sign(directionToPlayer.Y));
		}
		
		Bullet bullet = BulletScene.Instantiate<Bullet>();
		GetParent().AddChild(bullet);
		bullet.GlobalPosition = GlobalPosition;
		bullet.SetDirection(shootDirection);
		bullet.IsPlayerBullet = false;
	}


	public void TakeDamage(int damage = 1)
	{
		// Pyramid has a 50% chance to deflect bullets (no damage)
		if (EnemyType == EnemyType.Pyramid && GD.Randf() < 0.5f)
		{
			// Deflect! Show a flash effect but take no damage
			if (_sprite != null)
			{
				_sprite.Modulate = new Color(0.5f, 0.5f, 1.0f);
				GetTree().CreateTimer(0.1f).Timeout += () =>
				{
					if (_sprite != null && _currentHealth > 0)
						_sprite.Modulate = Colors.White;
				};
			}
			return;
		}
		
		// Ghost has a 75% chance to deflect bullets (higher than Pyramid)
		if (EnemyType == EnemyType.Ghost && GD.Randf() < 0.75f)
		{
			// Deflect! Show a blue flash effect but take no damage
			if (_sprite != null)
			{
				_sprite.Modulate = new Color(0.3f, 0.6f, 1.0f);
				GetTree().CreateTimer(0.1f).Timeout += () =>
				{
					if (_sprite != null && _currentHealth > 0)
						_sprite.Modulate = Colors.White;
				};
			}
			return;
		}

		
		_currentHealth -= damage;
		
		// Flash effect
		if (_sprite != null)
		{
			_sprite.Modulate = new Color(1, 0.3f, 0.3f);
			GetTree().CreateTimer(0.1f).Timeout += () =>
			{
				if (_sprite != null && _currentHealth > 0)
					_sprite.Modulate = Colors.White;
			};
		}
		
		if (_currentHealth <= 0)
		{
			Die();
		}
	}


	private void Die()
	{
		_gameManager?.AddScore(ScoreValue);
		
		// Play kill sound
		_audioManager?.PlayKill();
		
		if (_sprite != null)
		{
			_sprite.Visible = false;
		}
		
		// Disable collision
		SetCollisionLayerValue(1, false);
		
		// Check if we need to respawn items (no items left, and this was the last enemy)
		CheckRespawnItems();
		
		// Remove after delay
		GetTree().CreateTimer(0.5f).Timeout += QueueFree;

	}
	
	private void CheckRespawnItems()
	{
		// If there are no items left in the level, spawn new ones so the level can be cleared
		if (_gameManager != null && !_gameManager.AreItemsRemaining())
		{
			MazeManager mazeManager = GetNodeOrNull<MazeManager>("/root/Game/MazeManager");
			if (mazeManager != null)
			{
				int newItemCount = mazeManager.SpawnItems(4 + (_gameManager?.CurrentLevel ?? 1));
				if (newItemCount > 0)
				{
					// Update the total items count in the game manager
					// We add the new items to the total so the player can collect enough to clear the level
					_gameManager.AddItems(newItemCount);
					GD.Print($"Respawned {newItemCount} items after last enemy was killed.");
				}
			}
		}
	}

	/// <summary>
	/// Picks a random open direction from the current position using maze data.
	/// Falls back to a random cardinal direction if maze data is unavailable.
	/// </summary>
	private Vector2 PickRandomOpenDirection()
	{
		if (_mazeManager == null)
		{
			Vector2[] dirs = { Vector2.Right, Vector2.Left, Vector2.Up, Vector2.Down };
			return dirs[GD.RandRange(0, 3)];
		}
		
		// Check all four cardinal directions and collect open ones
		Vector2[] allDirections = { Vector2.Right, Vector2.Left, Vector2.Up, Vector2.Down };
		System.Collections.Generic.List<Vector2> openDirections = new System.Collections.Generic.List<Vector2>();
		
		foreach (Vector2 dir in allDirections)
		{
			Vector2 testPos = GlobalPosition + dir * 32;
			if (_mazeManager.IsPositionOpen(testPos))
			{
				openDirections.Add(dir);
			}
		}
		
		if (openDirections.Count > 0)
		{
			return openDirections[GD.RandRange(0, openDirections.Count - 1)];
		}
		
		// Fallback to random direction
		return allDirections[GD.RandRange(0, 3)];
	}

	/// <summary>
	/// Finds the player node using multiple approaches.
	/// First tries group lookup, then falls back to hardcoded paths.
	/// </summary>
	private void FindPlayer()
	{
		// Try group lookup first (works in both Game and StartScreen scenes)
		var players = GetTree().GetNodesInGroup("player");
		if (players.Count > 0)
		{
			_playerNode = players[0] as Node2D;
			_player = players[0] as Player;
			if (_playerNode != null)
				return;
		}
		
		// Fallback to hardcoded paths
		_player = GetNodeOrNull<Player>("/root/Game/Player");
		if (_player == null)
			_player = GetNodeOrNull<Player>("/root/StartScreen/Player");
		_playerNode = _player;
	}



	private void OnBodyEntered(Node2D body)
	{
		if (body.IsInGroup("player"))
		{
			if (body is Player player)
			{
				player.TakeDamage(1);
			}
		}
	}
}
