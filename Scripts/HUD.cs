using Godot;
using System;

public partial class HUD : CanvasLayer
{
	private Label _scoreLabel;
	private Label _livesLabel;
	private Label _levelLabel;
	private Label _itemsLabel;
	private Label _gameOverLabel;
	private Label _levelClearedLabel;
	
	private GameManager _gameManager;

	public override void _Ready()
	{
		_scoreLabel = GetNode<Label>("ScoreLabel");
		_livesLabel = GetNode<Label>("LivesLabel");
		_levelLabel = GetNode<Label>("LevelLabel");
		_itemsLabel = GetNode<Label>("ItemsLabel");
		_gameOverLabel = GetNode<Label>("GameOverLabel");
		_levelClearedLabel = GetNode<Label>("LevelClearedLabel");
		
		_gameManager = GetNode<GameManager>("/root/GameManager");
		
		// Hide overlay labels initially
		_gameOverLabel.Visible = false;
		_levelClearedLabel.Visible = false;
		
		// Connect to game manager signals
		if (_gameManager != null)
		{
			_gameManager.ScoreChanged += OnScoreChanged;
			_gameManager.LivesChanged += OnLivesChanged;
			_gameManager.LevelChanged += OnLevelChanged;
			_gameManager.ItemsCollectedChanged += OnItemsCollectedChanged;
			_gameManager.GameOver += OnGameOver;
			_gameManager.LevelCleared += OnLevelCleared;
		}
		
		// Initialize labels
		UpdateScoreLabel(0);
		UpdateLivesLabel(3);
		UpdateLevelLabel(1);
		UpdateItemsLabel(0, 0);
	}
	
	private void OnScoreChanged(int newScore)
	{
		UpdateScoreLabel(newScore);
	}
	
	private void OnLivesChanged(int newLives)
	{
		UpdateLivesLabel(newLives);
	}
	
	private void OnLevelChanged(int newLevel)
	{
		UpdateLevelLabel(newLevel);
	}
	
	private void OnItemsCollectedChanged(int collected, int total)
	{
		UpdateItemsLabel(collected, total);
	}
	
	private void OnGameOver()
	{
		_gameOverLabel.Visible = true;
	}
	
	private void OnLevelCleared()
	{
		_levelClearedLabel.Visible = true;
		
		// Hide after a delay and advance to next level
		GetTree().CreateTimer(2.0f).Timeout += () =>
		{
			_levelClearedLabel.Visible = false;
			_gameManager?.NextLevel();
			
			// Find MazeManager and regenerate
			MazeManager mazeManager = GetNodeOrNull<MazeManager>("/root/Game/MazeManager");
			if (mazeManager != null)
			{
				mazeManager.GenerateLevel(_gameManager?.CurrentLevel ?? 1);
			}
		};
	}
	
	private void UpdateScoreLabel(int score)
	{
		_scoreLabel.Text = $"Score: {score}";
	}
	
	private void UpdateLivesLabel(int lives)
	{
		_livesLabel.Text = $"Lives: {lives}";
	}
	
	private void UpdateLevelLabel(int level)
	{
		_levelLabel.Text = $"Level: {level}";
	}
	
	private void UpdateItemsLabel(int collected, int total)
	{
		_itemsLabel.Text = $"Items: {collected}/{total}";
	}
}
