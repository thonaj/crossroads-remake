using Godot;
using System;

public partial class Item : Area2D
{
	[Export]
	public int ScoreValue = 50;
	
	[Export]
	public string ItemName = "Spar";
	
	private Sprite2D _sprite;
	private GameManager _gameManager;
	private AudioManager _audioManager;
	private Player _player;
	private bool _collected = false;

	public override void _Ready()
	{
		_sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		_gameManager = GetNodeOrNull<GameManager>("/root/GameManager");
		_audioManager = GetNodeOrNull<AudioManager>("/root/AudioManager");
		_player = GetNodeOrNull<Player>("/root/Game/Player");
		
		AddToGroup("items");
		
		// Connect signals
		BodyEntered += OnBodyEntered;
	}

	private void OnBodyEntered(Node2D body)
	{
		if (_collected) return;
		
		// Player collects items
		if (body.IsInGroup("player"))
		{
			Collect(true);
		}
		// Enemies can also collect items (steal them!)
		else if (body.IsInGroup("enemies"))
		{
			Collect(false);
		}
	}


	private void Collect(bool collectedByPlayer)
	{
		_collected = true;
		
		// Play item collect sound
		_audioManager?.PlayItem();
		
		if (collectedByPlayer)
		{
			// Add score
			_gameManager?.AddScore(ScoreValue);
			
			// Notify game manager that an item was collected by the player
			_gameManager?.CollectItem();
			
			// Apply speed and fire rate boost
			_player?.ApplyItemBoost();
		}
		else
		{
			// Enemy collected the item - respawn a new item elsewhere in the maze
			// so the player doesn't run out of items to collect
			MazeManager mazeManager = GetNodeOrNull<MazeManager>("/root/Game/MazeManager");
			if (mazeManager != null)
			{
				int spawned = mazeManager.SpawnItems(1);
				if (spawned > 0)
				{
					_gameManager?.AddItems(1);
				}
			}
		}
		
		// Hide sprite
		if (_sprite != null)
		{
			_sprite.Visible = false;
		}
		
		// Disable collision
		SetCollisionLayerValue(1, false);
		SetCollisionMaskValue(1, false);
		
		// Remove after delay
		GetTree().CreateTimer(0.3f).Timeout += QueueFree;
	}
}
