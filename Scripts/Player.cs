using Godot;
using System;

public partial class Player : CharacterBody2D
{
	[Export]
	public float BaseSpeed = 200.0f;
	
	[Export]
	public float BaseShootCooldown = 0.3f;
	
	[Export]
	public PackedScene BulletScene;
	
	[Export]
	public int MaxHealth = 3;
	
	// Speed boost per item collected
	[Export]
	public float SpeedBoostPerItem = 5.0f;
	
	// Shoot speed boost per item collected (reduction in cooldown)
	[Export]
	public float ShootCooldownReductionPerItem = 0.01f;
	
	// Cell size for corridor snapping (should match MazeManager.CellSize)
	private Vector2 _cellSize = new Vector2(32, 32);
	
	private int _currentHealth;
	private Vector2 _facingDirection = Vector2.Down;
	private float _shootTimer = 0f;
	private bool _isDead = false;
	private bool _isInvulnerable = false;
	private float _invulnerabilityTimer = 0f;
	
	private float _currentSpeed;
	private float _currentShootCooldown;
	
	private Sprite2D _sprite;

	private GameManager _gameManager;
	private AudioManager _audioManager;
	
	// Directional sprites
	private Texture2D _textureDown;
	private Texture2D _textureUp;
	private Texture2D _textureRight;
	private Texture2D _textureLeft;

	public override void _Ready()
	{
		_currentHealth = MaxHealth;
		_sprite = GetNode<Sprite2D>("Sprite2D");
		_gameManager = GetNode<GameManager>("/root/GameManager");
		_audioManager = GetNodeOrNull<AudioManager>("/root/AudioManager");
		
		if (_gameManager == null)
		{
			GD.PrintErr("Player: GameManager not found! Make sure it's added as an autoload.");
		}
		
		// Load directional textures
		_textureDown = ResourceLoader.Load<Texture2D>("res://Assets/Sprites/player_down.svg");
		_textureUp = ResourceLoader.Load<Texture2D>("res://Assets/Sprites/player_up.svg");
		_textureRight = ResourceLoader.Load<Texture2D>("res://Assets/Sprites/player_right.svg");
		_textureLeft = ResourceLoader.Load<Texture2D>("res://Assets/Sprites/player_left.svg");
		
		AddToGroup("player");
		
		// Initialize stats for the current level
		ResetStats();
		
		// Move to spawn position
		MazeManager mazeManager = GetNodeOrNull<MazeManager>("/root/Game/MazeManager");
		if (mazeManager != null)
		{
			GlobalPosition = mazeManager.GetPlayerSpawnPosition();
		}
		
		// Set initial sprite based on facing direction
		UpdateSpriteDirection();
	}
	
	/// <summary>
	/// Resets movement speed and shoot cooldown to base values at the start of each level.
	/// </summary>
	public void ResetStats()
	{
		_currentSpeed = BaseSpeed;
		_currentShootCooldown = BaseShootCooldown;
	}
	
	/// <summary>
	/// Called when the player collects an item to boost speed and fire rate.
	/// </summary>
	public void ApplyItemBoost()
	{
		_currentSpeed += SpeedBoostPerItem;
		_currentShootCooldown = Mathf.Max(0.05f, _currentShootCooldown - ShootCooldownReductionPerItem);
	}



	public override void _Process(double delta)
	{
		if (_isDead) return;
		
		// Update invulnerability timer
		if (_isInvulnerable)
		{
			_invulnerabilityTimer -= (float)delta;
			if (_invulnerabilityTimer <= 0)
			{
				_isInvulnerable = false;
				if (_sprite != null)
					_sprite.Modulate = Colors.White;
			}
			else
			{
				// Blink effect during invulnerability
				if (_sprite != null)
					_sprite.Modulate = (Mathf.FloorToInt(_invulnerabilityTimer * 5) % 2 == 0) 
						? new Color(1, 1, 1, 0.3f) 
						: Colors.White;
			}
		}
		
		// Update shoot cooldown timer
		if (_shootTimer > 0)
		{
			_shootTimer -= (float)delta;
		}
		
		// Handle shooting input - holding the button auto-fires based on cooldown
		if (Input.IsActionPressed("shoot") && _shootTimer <= 0)
		{
			Shoot();
		}
	}


	public override void _PhysicsProcess(double delta)
	{
		if (_isDead) return;
		
		// Get input direction using direct key checks for maximum compatibility
		Vector2 inputDirection = Vector2.Zero;
		if (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right)) inputDirection.X += 1;
		if (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left)) inputDirection.X -= 1;
		if (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down)) inputDirection.Y += 1;
		if (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up)) inputDirection.Y -= 1;
		
		if (inputDirection != Vector2.Zero)
		{
			// Snap to cardinal directions (up/down/left/right only, no diagonal)
			if (Mathf.Abs(inputDirection.X) >= Mathf.Abs(inputDirection.Y))
			{
				_facingDirection = new Vector2(Mathf.Sign(inputDirection.X), 0);
			}
			else
			{
				_facingDirection = new Vector2(0, Mathf.Sign(inputDirection.Y));
			}
			
			// Apply corridor snapping: when moving in one direction,
			// snap the perpendicular axis to align with the corridor grid
			Vector2 velocity = _facingDirection * _currentSpeed;
			
			if (_facingDirection.X != 0)
			{
				// Moving horizontally - snap Y to nearest cell center
				float snappedY = Mathf.Round((GlobalPosition.Y - _cellSize.Y / 2) / _cellSize.Y) * _cellSize.Y + _cellSize.Y / 2;
				float diffY = snappedY - GlobalPosition.Y;
				if (Mathf.Abs(diffY) > 0.1f)
				{
					// Apply a gentle snap toward the corridor center
					velocity.Y = Mathf.Sign(diffY) * Mathf.Min(Mathf.Abs(diffY) * 10f, _currentSpeed);
				}
			}
			else if (_facingDirection.Y != 0)
			{
				// Moving vertically - snap X to nearest cell center
				float snappedX = Mathf.Round((GlobalPosition.X - _cellSize.X / 2) / _cellSize.X) * _cellSize.X + _cellSize.X / 2;
				float diffX = snappedX - GlobalPosition.X;
				if (Mathf.Abs(diffX) > 0.1f)
				{
					// Apply a gentle snap toward the corridor center
					velocity.X = Mathf.Sign(diffX) * Mathf.Min(Mathf.Abs(diffX) * 10f, _currentSpeed);
				}
			}
			
			Velocity = velocity;
			
			// Update sprite based on facing direction
			UpdateSpriteDirection();

		}
		else
		{
			// When no input, apply gentle snap to nearest corridor alignment
			SnapToCorridor();
			Velocity = Vector2.Zero;
		}
		
		MoveAndSlide();
		
		// Wrap around maze edges
		MazeManager mazeManager = GetNodeOrNull<MazeManager>("/root/Game/MazeManager");
		if (mazeManager != null)
		{
			GlobalPosition = mazeManager.WrapPosition(GlobalPosition);
		}
		
		// Check for collision with enemies
		for (int i = 0; i < GetSlideCollisionCount(); i++)
		{
			KinematicCollision2D collision = GetSlideCollision(i);
			if (collision.GetCollider() is Enemy enemy && enemy.IsInGroup("enemies"))
			{
				TakeDamage(1);
			}
		}

	}
	
	/// <summary>
	/// Gently snaps the player to the nearest corridor alignment when idle.
	/// This prevents getting stuck on wall corners when changing directions.
	/// </summary>
	private void SnapToCorridor()
	{
		// Snap X to nearest cell center
		float targetX = Mathf.Round((GlobalPosition.X - _cellSize.X / 2) / _cellSize.X) * _cellSize.X + _cellSize.X / 2;
		float diffX = targetX - GlobalPosition.X;
		if (Mathf.Abs(diffX) > 0.1f)
		{
			GlobalPosition = new Vector2(
				GlobalPosition.X + Mathf.Sign(diffX) * Mathf.Min(Mathf.Abs(diffX), 1.0f),
				GlobalPosition.Y
			);
		}
		
		// Snap Y to nearest cell center
		float targetY = Mathf.Round((GlobalPosition.Y - _cellSize.Y / 2) / _cellSize.Y) * _cellSize.Y + _cellSize.Y / 2;
		float diffY = targetY - GlobalPosition.Y;
		if (Mathf.Abs(diffY) > 0.1f)
		{
			GlobalPosition = new Vector2(
				GlobalPosition.X,
				GlobalPosition.Y + Mathf.Sign(diffY) * Mathf.Min(Mathf.Abs(diffY), 1.0f)
			);
		}
	}

	private void Shoot()

	{
		if (BulletScene == null)
		{
			GD.PrintErr("Player: BulletScene not assigned!");
			return;
		}
		
		_shootTimer = _currentShootCooldown;
		
		// Play shoot sound
		_audioManager?.PlayShoot();
		
		// Instantiate bullet
		Bullet bullet = BulletScene.Instantiate<Bullet>();
		GetParent().AddChild(bullet);
		bullet.GlobalPosition = GlobalPosition;
		bullet.SetDirection(_facingDirection);
		bullet.IsPlayerBullet = true;
	}

	public void TakeDamage(int damage = 1)
	{
		if (_isDead || _isInvulnerable) return;
		
		_currentHealth -= damage;

		
		// Play hit sound
		_audioManager?.PlayHit();
		
		// Flash effect
		if (_sprite != null)
		{
			_sprite.Modulate = new Color(1, 0.3f, 0.3f);
			GetTree().CreateTimer(0.1f).Timeout += () =>
			{
				if (_sprite != null && !_isDead)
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
		_isDead = true;
		Velocity = Vector2.Zero;
		
		if (_sprite != null)
		{
			_sprite.Visible = false;
		}
		
		// Disable collision
		SetCollisionLayerValue(1, false);
		
		// Lose a life
		_gameManager?.TakeDamage();
		
		// Respawn or game over after delay
		GetTree().CreateTimer(1.5f).Timeout += () =>
		{
			if (_gameManager != null && _gameManager.Lives > 0)
			{
				Respawn();
			}
		};
	}

	private void Respawn()
	{
		_isDead = false;
		_currentHealth = MaxHealth;
		SetCollisionLayerValue(1, true);
		
		// Start invulnerability period (10 seconds)
		_isInvulnerable = true;
		_invulnerabilityTimer = 10.0f;
		
		if (_sprite != null)
		{
			_sprite.Modulate = Colors.White;
			_sprite.Visible = true;
		}
		
		// Reset position to spawn point
		MazeManager mazeManager = GetNodeOrNull<MazeManager>("/root/Game/MazeManager");
		if (mazeManager != null)
		{
			GlobalPosition = mazeManager.GetPlayerSpawnPosition();
		}
	}



	private void UpdateSpriteDirection()
	{
		if (_sprite == null) return;
		
		if (_facingDirection == Vector2.Down)
		{
			_sprite.Texture = _textureDown;
		}
		else if (_facingDirection == Vector2.Up)
		{
			_sprite.Texture = _textureUp;
		}
		else if (_facingDirection == Vector2.Right)
		{
			_sprite.Texture = _textureRight;
		}
		else if (_facingDirection == Vector2.Left)
		{
			_sprite.Texture = _textureLeft;
		}
	}

	public void OnHitByBullet()
	{
		TakeDamage(1);
	}
	
	public bool IsDead()
	{
		return _isDead;
	}

}


