using Godot;
using System;

/// <summary>
/// Worm enemy - slow moving character that shoots bullets.
/// Spawned by the Pyramid enemy.
/// </summary>
public partial class Worm : CharacterBody2D
{
	[Export]
	public float Speed = 60.0f;
	
	[Export]
	public int MaxHealth = 1;
	
	[Export]
	public int ScoreValue = 150;
	
	[Export]
	public PackedScene BulletScene;
	
	[Export]
	public float ShootCooldown = 3.0f;
	
	private int _currentHealth;
	private float _shootTimer = 0f;
	private Vector2 _moveDirection = Vector2.Right;
	private float _directionChangeTimer = 0f;
	
	private Player _player;
	private Sprite2D _sprite;
	private GameManager _gameManager;
	private AudioManager _audioManager;

	public override void _Ready()
	{
		_currentHealth = MaxHealth;
		_player = GetNodeOrNull<Player>("/root/Game/Player");
		_sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		_gameManager = GetNodeOrNull<GameManager>("/root/GameManager");
		_audioManager = GetNodeOrNull<AudioManager>("/root/AudioManager");
		
		AddToGroup("enemies");
		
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
		
		// Handle shooting
		if (BulletScene != null && _shootTimer <= 0 && _player != null)
		{
			float distanceToPlayer = GlobalPosition.DistanceTo(_player.GlobalPosition);
			if (distanceToPlayer < 400.0f)
			{
				ShootAtPlayer();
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
		
		// Slow patrol behavior
		_directionChangeTimer -= (float)delta;
		
		if (_directionChangeTimer <= 0 || IsOnWall())
		{
			Vector2[] directions = { Vector2.Right, Vector2.Left, Vector2.Up, Vector2.Down };
			_moveDirection = directions[GD.RandRange(0, 3)];
			_directionChangeTimer = GD.Randf() * 4.0f + 2.0f;
		}
		
		Velocity = _moveDirection * Speed;
		
		MoveAndSlide();
		
		// Wrap around maze edges
		MazeManager mazeManager = GetNodeOrNull<MazeManager>("/root/Game/MazeManager");
		if (mazeManager != null)
		{
			GlobalPosition = mazeManager.WrapPosition(GlobalPosition);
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

	private void ShootAtPlayer()
	{
		if (BulletScene == null || _player == null) return;
		
		Vector2 directionToPlayer = (_player.GlobalPosition - GlobalPosition).Normalized();
		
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
		_audioManager?.PlayKill();
		
		if (_sprite != null)
		{
			_sprite.Visible = false;
		}
		
		SetCollisionLayerValue(1, false);
		
		// Check if we need to respawn items (no items left, and this was the last enemy)
		CheckRespawnItems();
		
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
					_gameManager.AddItems(newItemCount);
					GD.Print($"Respawned {newItemCount} items after last enemy was killed.");
				}
			}
		}
	}
}
