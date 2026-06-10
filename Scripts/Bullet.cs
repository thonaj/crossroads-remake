using Godot;
using System;

public partial class Bullet : Area2D
{
	[Export]
	public float Speed = 400.0f;
	
	[Export]
	public int MaxBounces = 3;
	
	[Export]
	public float Lifetime = 3.0f;
	
	public bool IsPlayerBullet { get; set; } = true;
	
	// After bouncing, the bullet becomes dangerous to its owner too
	public bool HasBounced { get; private set; } = false;
	
	private Vector2 _direction = Vector2.Zero;
	private int _bounceCount = 0;
	private float _lifetimeTimer = 0f;

	
	private Player _player;
	private AudioManager _audioManager;
	private MazeManager _mazeManager;

	public override void _Ready()
	{
		_lifetimeTimer = Lifetime;
		_player = GetNodeOrNull<Player>("/root/Game/Player");
		_audioManager = GetNodeOrNull<AudioManager>("/root/AudioManager");
		_mazeManager = GetNodeOrNull<MazeManager>("/root/Game/MazeManager");
		if (_mazeManager == null)
			_mazeManager = GetNodeOrNull<MazeManager>("/root/StartScreen/MazeManager");
		
		// Connect signals
		BodyEntered += OnBodyEntered;
		AreaEntered += OnAreaEntered;
		
		AddToGroup("bullets");
	}


	public override void _Process(double delta)
	{
		// Lifetime countdown
		_lifetimeTimer -= (float)delta;
		if (_lifetimeTimer <= 0)
		{
			QueueFree();
			return;
		}
		
		// Move bullet using GlobalPosition for consistency with wrapping
		if (_direction != Vector2.Zero)
		{
			GlobalPosition += _direction * Speed * (float)delta;
		}
		
		// Wrap around maze edges
		if (_mazeManager != null)
		{
			GlobalPosition = _mazeManager.WrapPosition(GlobalPosition);
		}
	}


	public void SetDirection(Vector2 direction)
	{
		_direction = direction.Normalized();
		
		// Rotate sprite to face direction
		Rotation = Mathf.Atan2(direction.Y, direction.X);
	}

	private void OnBodyEntered(Node2D body)
	{
		// Handle wall collision (ricochet)
		if (body.IsInGroup("walls"))
		{
			Ricochet(body);
		}
		// Handle enemy hit
		else if (body.IsInGroup("enemies") && IsPlayerBullet)
		{
			// Verify no wall between bullet and enemy
			if (IsPathBlockedByWall(body.GlobalPosition))
				return;
			
			// Enemy takes damage
			if (body is Enemy enemy)
			{
				enemy.TakeDamage();
			}
			else if (body is Worm worm)
			{
				worm.TakeDamage();
			}
			QueueFree();
		}

		// Handle player hit (from enemy bullets or own ricochet)
		else if (body.IsInGroup("player") && (!IsPlayerBullet || HasBounced))
		{
			// Verify no wall between bullet and player
			if (IsPathBlockedByWall(body.GlobalPosition))
				return;
			
			if (body is Player player)
			{
				player.OnHitByBullet();
			}
			QueueFree();
		}

	}


	private void OnAreaEntered(Area2D area)
	{
		// Handle player hit by own ricochet bullet
		if (area.IsInGroup("player_hitbox") && IsPlayerBullet)
		{
			if (_player != null)
			{
				_player.OnHitByBullet();
			}
			QueueFree();
		}
		
		// Handle bullet vs bullet collision - destroy both
		if (area.IsInGroup("bullets"))
		{
			// Small visual effect before destroying
			Modulate = new Color(1, 1, 1, 0.3f);
			
			// Destroy the other bullet
			if (area is Bullet otherBullet && !otherBullet.IsQueuedForDeletion())
			{
				otherBullet.QueueFree();
			}
			
			// Destroy this bullet
			QueueFree();
		}
	}


	/// <summary>
	/// Checks if there is a wall between the bullet's current position and the target position.
	/// Uses a raycast to detect walls in the path.
	/// </summary>
	private bool IsPathBlockedByWall(Vector2 targetPos)
	{
		// Use the physics space to cast a ray from bullet to target
		PhysicsDirectSpaceState2D spaceState = GetWorld2D().DirectSpaceState;
		
		// Slightly offset the start position to avoid self-collision
		Vector2 startPos = GlobalPosition;
		Vector2 direction = (targetPos - startPos).Normalized();
		float distance = startPos.DistanceTo(targetPos);
		
		// Only check if there's meaningful distance
		if (distance < 1.0f)
			return false;
		
		// Extend the ray slightly past the target to ensure we catch walls
		Vector2 endPos = startPos + direction * (distance + 2.0f);
		
		PhysicsRayQueryParameters2D query = PhysicsRayQueryParameters2D.Create(startPos, endPos);
		// Only collide with walls (layer 1)
		query.CollisionMask = 1;
		
		Godot.Collections.Dictionary result = spaceState.IntersectRay(query);
		
		if (result.Count > 0)
		{
			// Check if the collider is a wall
			if (result.ContainsKey("collider") && result["collider"].AsGodotObject() is Node2D collider)
			{
				return collider.IsInGroup("walls");
			}
		}
		
		return false;
	}
	
	private void Ricochet(Node2D wall)

	{
		if (_bounceCount >= MaxBounces)
		{
			QueueFree();
			return;
		}
		
		_bounceCount++;
		HasBounced = true;
		
		// Play ricochet sound
		_audioManager?.PlayRicochet();
		
		// Simple ricochet: reverse the direction (bullets only move in cardinal directions)
		// Since bullets only move up/down/left/right, just reverse the current axis
		if (_direction.X != 0)
		{
			_direction = new Vector2(-_direction.X, 0);
		}
		else if (_direction.Y != 0)
		{
			_direction = new Vector2(0, -_direction.Y);
		}
		
		// Update rotation
		Rotation = Mathf.Atan2(_direction.Y, _direction.X);
		
		// Small visual feedback
		Modulate = new Color(1, 1, 1, 0.8f);
	}

}
