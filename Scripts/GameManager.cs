using Godot;
using System;

public partial class GameManager : Node
{
	[Signal]
	public delegate void ScoreChangedEventHandler(int newScore);
	
	[Signal]
	public delegate void LivesChangedEventHandler(int newLives);
	
	[Signal]
	public delegate void LevelChangedEventHandler(int newLevel);
	
	[Signal]
	public delegate void ItemsCollectedChangedEventHandler(int collected, int total);
	
	[Signal]
	public delegate void GameOverEventHandler();
	
	[Signal]
	public delegate void LevelClearedEventHandler();

	private int _score = 0;
	private int _lives = 3;
	private int _currentLevel = 1;
	private int _itemsCollected = 0;
	private int _totalItemsInLevel = 0;
	
	public int Score => _score;
	public int Lives => _lives;
	public int CurrentLevel => _currentLevel;
	public int ItemsCollected => _itemsCollected;
	public int TotalItemsInLevel => _totalItemsInLevel;

	public override void _Ready()
	{
		// Auto-register as singleton if needed
	}

	public void AddScore(int points)
	{
		_score += points;
		EmitSignal(SignalName.ScoreChanged, _score);
	}

	public void TakeDamage()
	{
		_lives--;
		EmitSignal(SignalName.LivesChanged, _lives);
		
		if (_lives <= 0)
		{
			EmitSignal(SignalName.GameOver);
		}
	}

	public void CollectItem()
	{
		_itemsCollected++;
		EmitSignal(SignalName.ItemsCollectedChanged, _itemsCollected, _totalItemsInLevel);
		
		if (_itemsCollected >= _totalItemsInLevel)
		{
			EmitSignal(SignalName.LevelCleared);
		}
	}

	public void StartLevel(int level, int totalItems)
	{
		_currentLevel = level;
		_totalItemsInLevel = totalItems;
		_itemsCollected = 0;
		EmitSignal(SignalName.LevelChanged, _currentLevel);
		EmitSignal(SignalName.ItemsCollectedChanged, _itemsCollected, _totalItemsInLevel);
	}

	public void ResetGame()
	{
		_score = 0;
		_lives = 3;
		_currentLevel = 1;
		_itemsCollected = 0;
		_totalItemsInLevel = 0;
		
		EmitSignal(SignalName.ScoreChanged, _score);
		EmitSignal(SignalName.LivesChanged, _lives);
		EmitSignal(SignalName.LevelChanged, _currentLevel);
		EmitSignal(SignalName.ItemsCollectedChanged, _itemsCollected, _totalItemsInLevel);
	}

	public void NextLevel()
	{
		_currentLevel++;
		StartLevel(_currentLevel, _totalItemsInLevel); // Will be overridden by level config
	}
	
	/// <summary>
	/// Checks if there are any items remaining in the level.
	/// If no items are left and enemies are gone, new items will be spawned.
	/// </summary>
	public bool AreItemsRemaining()
	{
		// Check if any Item nodes still exist in the scene tree
		var items = GetTree().GetNodesInGroup("items");
		foreach (Node item in items)
		{
			if (IsInstanceValid(item))
				return true;
		}
		return false;
	}
	
	public void AddItems(int count)
	{
		_totalItemsInLevel += count;
		EmitSignal(SignalName.ItemsCollectedChanged, _itemsCollected, _totalItemsInLevel);
	}
}
