using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// AI-controlled player for the start screen demo.
/// Simple, verifiable AI: always moving toward a target.
/// Debug logging to verify AI is running.
/// </summary>
public partial class DemoPlayer : CharacterBody2D
{
	[Export]
	public float Speed = 200.0f;
	
	[Export]
	public float ShootCooldown = 0.15f;
	
	[Export]
	public PackedScene BulletScene;
	
	private Vector2 _cellSize = new Vector2(32, 32);
	private Vector2 _facingDirection = Vector2.Down;
	private float _shootTimer = 0f;
	
	private Sprite2D _sprite;
	private MazeManager _mazeManager;
	
	// AI state
	private enum AiState { MoveToItem, HuntEnemy, SeekTarget }
	private AiState _currentState = AiState.SeekTarget;
	private Vector2 _targetPosition;
	
	// Path following
	private Queue<Vector2> _pathWaypoints = new Queue<Vector2>();
	private Vector2 _currentWaypoint = Vector2.Zero;
	private bool _needsPathRecalc = true;
	
	// Track enemies and items
	private List<Node2D> _knownEnemies = new List<Node2D>();
	private List<Node2D> _knownItems = new List<Node2D>();
	
	// Debug
	private float _debugTimer = 0f;
	private int _frameCount = 0;
	
	// Directional sprites
	private Texture2D _textureDown;
	private Texture2D _textureUp;
	private Texture2D _textureRight;
	private Texture2D _textureLeft;

	public override void _Ready()
	{
		_sprite = GetNode<Sprite2D>("Sprite2D");
		_mazeManager = GetNodeOrNull<MazeManager>("../MazeManager");
		if (_mazeManager == null)
			_mazeManager = GetNodeOrNull<MazeManager>("/root/Game/MazeManager");
		
		_textureDown = ResourceLoader.Load<Texture2D>("res://Assets/Sprites/player_down.svg");
		_textureUp = ResourceLoader.Load<Texture2D>("res://Assets/Sprites/player_up.svg");
		_textureRight = ResourceLoader.Load<Texture2D>("res://Assets/Sprites/player_right.svg");
		_textureLeft = ResourceLoader.Load<Texture2D>("res://Assets/Sprites/player_left.svg");
		
		AddToGroup("player");
		
		if (_mazeManager != null)
		{
			GlobalPosition = _mazeManager.GetPlayerSpawnPosition();
		}
		
		UpdateSpriteDirection();
		_needsPathRecalc = true;
		
		GD.Print("DemoPlayer ready at ", GlobalPosition);
	}

	public override void _Process(double delta)
	{
		if (_shootTimer > 0)
			_shootTimer -= (float)delta;
		
		AutoShoot();
		
		if (Input.IsActionJustPressed("shoot"))
			StartGame();
	}

	public override void _PhysicsProcess(double delta)
	{
		_frameCount++;
		
		// Step 1: Pick a target
		PickTarget();
		
		// Step 2: Compute path if needed
		if (_needsPathRecalc)
		{
			ComputePath();
		}
		
		// Step 3: Move
		MoveTowardTarget();
		
		MoveAndSlide();
		
		if (_mazeManager != null)
			GlobalPosition = _mazeManager.WrapPosition(GlobalPosition);
		
		UpdateSpriteDirection();
		
		// Debug output every 2 seconds
		_debugTimer += (float)delta;
		if (_debugTimer > 2.0f)
		{
			_debugTimer = 0f;
			GD.Print($"AI: State={_currentState}, Target=({_targetPosition.X:F0},{_targetPosition.Y:F0}), " +
				$"Waypoints={_pathWaypoints.Count}, Recalc={_needsPathRecalc}, " +
				$"Items={_knownItems.Count}, Enemies={_knownEnemies.Count}, " +
				$"Vel=({Velocity.X:F0},{Velocity.Y:F0})");
		}
	}
	
	private void PickTarget()
	{
		RefreshKnownEntities();
		
		// Priority 1: Collect nearest item
		if (_knownItems.Count > 0)
		{
			Node2D nearest = null;
			float nearestDist = float.MaxValue;
			foreach (Node2D item in _knownItems)
			{
				if (!IsInstanceValid(item)) continue;
				float dist = GlobalPosition.DistanceSquaredTo(item.GlobalPosition);
				if (dist < nearestDist)
				{
					nearestDist = dist;
					nearest = item;
				}
			}
			if (nearest != null)
			{
				Vector2 itemPos = nearest.GlobalPosition;
				if (_currentState != AiState.MoveToItem || _targetPosition.DistanceSquaredTo(itemPos) > 100.0f)
				{
					_currentState = AiState.MoveToItem;
					_targetPosition = itemPos;
					_pathWaypoints.Clear();
					_needsPathRecalc = true;
				}
				return;
			}
		}
		
		// Priority 2: Hunt nearest enemy
		if (_knownEnemies.Count > 0)
		{
			Node2D nearest = null;
			float nearestDist = float.MaxValue;
			foreach (Node2D enemy in _knownEnemies)
			{
				if (!IsInstanceValid(enemy)) continue;
				float dist = GlobalPosition.DistanceSquaredTo(enemy.GlobalPosition);
				if (dist < nearestDist)
				{
					nearestDist = dist;
					nearest = enemy;
				}
			}
			if (nearest != null)
			{
				Vector2 enemyPos = nearest.GlobalPosition;
				if (_currentState != AiState.HuntEnemy || _targetPosition.DistanceSquaredTo(enemyPos) > 100.0f)
				{
					_currentState = AiState.HuntEnemy;
					_targetPosition = enemyPos;
					_pathWaypoints.Clear();
					_needsPathRecalc = true;
				}
				return;
			}
		}
		
		// Priority 3: Random cell
		if (_currentState != AiState.SeekTarget || _pathWaypoints.Count == 0)
		{
			PickRandomTarget();
		}
	}
	
	private void PickRandomTarget()
	{
		if (_mazeManager == null) return;
		
		Vector2I currentCell = _mazeManager.WorldToCell(GlobalPosition);
		Vector2I targetCell = currentCell;
		
		for (int attempt = 0; attempt < 30; attempt++)
		{
			int rx = GD.RandRange(1, _mazeManager.GetMazeGrid()[0].Length - 2);
			int ry = GD.RandRange(1, _mazeManager.GetMazeGrid().Length - 2);
			Vector2I testCell = new Vector2I(rx, ry);
			
			if (_mazeManager.IsCellOpen(testCell))
			{
				int dist = Mathf.Abs(testCell.X - currentCell.X) + Mathf.Abs(testCell.Y - currentCell.Y);
				if (dist > 8)
				{
					targetCell = testCell;
					break;
				}
			}
		}
		
		Vector2 newTarget = _mazeManager.CellToWorld(targetCell);
		
		_currentState = AiState.SeekTarget;
		_targetPosition = newTarget;
		_pathWaypoints.Clear();
		_needsPathRecalc = true;
	}
	
	private void ComputePath()
	{
		if (_mazeManager == null) return;
		if (_targetPosition == Vector2.Zero) return;
		
		List<Vector2> worldPath = _mazeManager.FindPathWorld(GlobalPosition, _targetPosition, 500);
		
		_pathWaypoints.Clear();
		
		if (worldPath.Count > 1)
		{
			for (int i = 1; i < worldPath.Count; i++)
			{
				_pathWaypoints.Enqueue(worldPath[i]);
			}
			_currentWaypoint = _pathWaypoints.Peek();
			_needsPathRecalc = false;
		}
		else if (worldPath.Count == 1)
		{
			// Already at target cell - move toward target position directly
			_pathWaypoints.Enqueue(_targetPosition);
			_currentWaypoint = _targetPosition;
			_needsPathRecalc = false;
		}
		else
		{
			// No path found - try again next frame
			_needsPathRecalc = true;
		}
	}

	
	private void MoveTowardTarget()
	{
		Vector2 moveDirection;
		
		if (_pathWaypoints.Count > 0)
		{
			float distanceToWaypoint = GlobalPosition.DistanceTo(_currentWaypoint);
			if (distanceToWaypoint < 4.0f)
			{
				_pathWaypoints.Dequeue();
				if (_pathWaypoints.Count > 0)
				{
					_currentWaypoint = _pathWaypoints.Peek();
				}
				else
				{
					// Path exhausted - recalc next frame, move toward target directly
					_needsPathRecalc = true;
					moveDirection = (_targetPosition - GlobalPosition).Normalized();
					SnapToCardinal(ref moveDirection);
					_facingDirection = moveDirection;
					Velocity = moveDirection * Speed;
					return;
				}
			}
			
			moveDirection = (_currentWaypoint - GlobalPosition).Normalized();
		}
		else
		{
			// No path - move toward target directly
			moveDirection = (_targetPosition - GlobalPosition).Normalized();
			_needsPathRecalc = true;
		}
		
		SnapToCardinal(ref moveDirection);
		_facingDirection = moveDirection;
		
		// Corridor snapping
		Vector2 velocity = moveDirection * Speed;
		
		if (moveDirection.X != 0)
		{
			float snappedY = Mathf.Round((GlobalPosition.Y - _cellSize.Y / 2) / _cellSize.Y) * _cellSize.Y + _cellSize.Y / 2;
			float diffY = snappedY - GlobalPosition.Y;
			if (Mathf.Abs(diffY) > 0.1f)
				velocity.Y = Mathf.Sign(diffY) * Mathf.Min(Mathf.Abs(diffY) * 10f, Speed);
		}
		else if (moveDirection.Y != 0)
		{
			float snappedX = Mathf.Round((GlobalPosition.X - _cellSize.X / 2) / _cellSize.X) * _cellSize.X + _cellSize.X / 2;
			float diffX = snappedX - GlobalPosition.X;
			if (Mathf.Abs(diffX) > 0.1f)
				velocity.X = Mathf.Sign(diffX) * Mathf.Min(Mathf.Abs(diffX) * 10f, Speed);
		}
		
		Velocity = velocity;
	}
	
	private void SnapToCardinal(ref Vector2 direction)
	{
		if (Mathf.Abs(direction.X) >= Mathf.Abs(direction.Y))
			direction = new Vector2(Mathf.Sign(direction.X), 0);
		else
			direction = new Vector2(0, Mathf.Sign(direction.Y));
	}
	
	private Node2D FindUrgentEnemy()
	{
		foreach (Node2D enemy in _knownEnemies)
		{
			if (!IsInstanceValid(enemy)) continue;
			if (HasLineOfSight(enemy.GlobalPosition))
				return enemy;
		}
		return null;
	}
	
	private bool HasLineOfSight(Vector2 targetPos)
	{
		PhysicsDirectSpaceState2D spaceState = GetWorld2D().DirectSpaceState;
		Vector2 startPos = GlobalPosition;
		float distance = startPos.DistanceTo(targetPos);
		if (distance < 1.0f) return true;
		
		Vector2 direction = (targetPos - startPos).Normalized();
		Vector2 endPos = startPos + direction * (distance + 2.0f);
		
		PhysicsRayQueryParameters2D query = PhysicsRayQueryParameters2D.Create(startPos, endPos);
		query.CollisionMask = 1;
		
		Godot.Collections.Dictionary result = spaceState.IntersectRay(query);
		
		if (result.Count > 0)
		{
			if (result.ContainsKey("collider") && result["collider"].AsGodotObject() is Node2D collider)
				return !collider.IsInGroup("walls");
		}
		return true;
	}
	
	private void RefreshKnownEntities()
	{
		_knownItems.Clear();
		var items = GetTree().GetNodesInGroup("items");
		foreach (Node item in items)
		{
			if (IsInstanceValid(item) && item is Node2D item2D)
				_knownItems.Add(item2D);
		}
		
		_knownEnemies.Clear();
		var enemies = GetTree().GetNodesInGroup("enemies");
		foreach (Node enemy in enemies)
		{
			if (IsInstanceValid(enemy) && enemy is Node2D enemy2D)
				_knownEnemies.Add(enemy2D);
		}
	}
	
	private void AutoShoot()
	{
		if (BulletScene == null || _shootTimer > 0) return;
		
		Node2D targetEnemy = FindUrgentEnemy();
		if (targetEnemy != null)
		{
			Vector2 directionToEnemy = (targetEnemy.GlobalPosition - GlobalPosition).Normalized();
			if (Mathf.Abs(directionToEnemy.X) >= Mathf.Abs(directionToEnemy.Y))
				_facingDirection = new Vector2(Mathf.Sign(directionToEnemy.X), 0);
			else
				_facingDirection = new Vector2(0, Mathf.Sign(directionToEnemy.Y));
			
			Shoot();
		}
	}
	
	private void Shoot()
	{
		if (BulletScene == null) return;
		_shootTimer = ShootCooldown;
		
		Bullet bullet = BulletScene.Instantiate<Bullet>();
		GetParent().AddChild(bullet);
		bullet.GlobalPosition = GlobalPosition;
		bullet.SetDirection(_facingDirection);
		bullet.IsPlayerBullet = true;
	}
	
	private void UpdateSpriteDirection()
	{
		if (_sprite == null) return;
		
		if (_facingDirection == Vector2.Down)
			_sprite.Texture = _textureDown;
		else if (_facingDirection == Vector2.Up)
			_sprite.Texture = _textureUp;
		else if (_facingDirection == Vector2.Right)
			_sprite.Texture = _textureRight;
		else if (_facingDirection == Vector2.Left)
			_sprite.Texture = _textureLeft;
	}
	
	private void StartGame()
	{
		GetTree().ChangeSceneToFile("res://Scenes/Game.tscn");
	}
}
