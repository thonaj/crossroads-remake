using Godot;
using System;

/// <summary>
/// Controls the start screen UI animations and behavior.
/// Also monitors the demo for when all enemies are killed and items collected,
/// then regenerates the maze to keep the demo running.
/// </summary>
public partial class StartScreen : Node2D
{
	private Label _subtitleLabel;
	private float _pulseTimer = 0f;
	private MazeManager _mazeManager;
	private float _checkTimer = 0f;

	public override void _Ready()
	{
		_subtitleLabel = GetNode<Label>("UI/SubtitleLabel");
		_mazeManager = GetNodeOrNull<MazeManager>("MazeManager");
	}

	public override void _Process(double delta)
	{
		// Pulse the subtitle text alpha
		_pulseTimer += (float)delta;
		float alpha = Mathf.Abs(Mathf.Sin(_pulseTimer * 2.0f));
		Color color = _subtitleLabel.Get("theme_override_colors/font_color").AsColor();
		color.A = alpha;
		_subtitleLabel.Set("theme_override_colors/font_color", color);
		
		// Check if demo needs to reset (all enemies killed, all items collected)
		_checkTimer += (float)delta;
		if (_checkTimer > 3.0f)
		{
			_checkTimer = 0f;
			CheckDemoReset();
		}
	}
	
	private void CheckDemoReset()
	{
		if (_mazeManager == null) return;
		
		// Check if there are any enemies or items left
		var enemies = GetTree().GetNodesInGroup("enemies");
		var items = GetTree().GetNodesInGroup("items");
		
		bool noEnemies = true;
		foreach (Node enemy in enemies)
		{
			if (IsInstanceValid(enemy))
			{
				noEnemies = false;
				break;
			}
		}
		
		bool noItems = true;
		foreach (Node item in items)
		{
			if (IsInstanceValid(item))
			{
				noItems = false;
				break;
			}
		}
		
		// If all enemies are dead and all items collected, regenerate the maze
		if (noEnemies && noItems)
		{
			GD.Print("Demo complete! Regenerating maze...");
			_mazeManager.GenerateLevel(10); // Level 10 to show all enemy types
			
			// Reset the demo player position
			DemoPlayer player = GetNodeOrNull<DemoPlayer>("Player");
			if (player != null)
			{
				player.GlobalPosition = _mazeManager.GetPlayerSpawnPosition();
			}
		}
	}
}


