using Godot;

using System;
using System.Collections.Generic;

/// <summary>
/// Manages maze layouts, wall generation, and item/enemy placement for each level.
/// Uses Recursive Backtracker (DFS) algorithm for procedural maze generation.
/// </summary>
public partial class MazeManager : Node2D
{
	[Export]
	public PackedScene ItemScene;
	
	[Export]
	public PackedScene[] EnemyScenes;
	
	[Export]
	public PackedScene BulletScene;
	
	[Export]
	public PackedScene WormScene;
	
	[Export]

	public Vector2 CellSize = new Vector2(32, 32);

	[Export]
	public Vector2I MazeSize = new Vector2I(41, 31); // Must be odd numbers for proper maze generation
	
	private GameManager _gameManager;
	
	// Maze layout: 0 = empty, 1 = wall
	private int[][] _currentMaze;
	
	// Store wall nodes for cleanup
	private List<Node2D> _wallNodes = new List<Node2D>();
	
	// Random number generator
	private Random _rng = new Random();

	public override void _Ready()
	{
		_gameManager = GetNodeOrNull<GameManager>("/root/GameManager");
		
		// Check if we're in the StartScreen by looking for the StartScreen node
		// GameManager is an autoload singleton so it always exists
		bool isStartScreen = GetNodeOrNull("/root/StartScreen") != null;
		
		// Use level 10 for the demo (shows all enemy types), level 1 for the actual game
		int startLevel = isStartScreen ? 10 : 1;
		GenerateLevel(startLevel);
	}

	public void GenerateLevel(int level)
	{
		// Clear existing maze
		ClearMaze();
		
		// Generate a procedural maze using Recursive Backtracker
		_currentMaze = GenerateProceduralMaze(level);
		
		// Build walls
		BuildWalls();
		
		// Place items
		int itemCount = PlaceItems();
		
		// Place enemies
		int enemyCount = PlaceEnemies(level);
		
		// Notify game manager
		_gameManager?.StartLevel(level, itemCount);
		
		// Reset player stats for the new level
		Player player = GetNodeOrNull<Player>("/root/Game/Player");
		player?.ResetStats();
		
		GD.Print($"Level {level} generated: {itemCount} items, {enemyCount} enemies, maze size {_currentMaze[0].Length}x{_currentMaze.Length}");
	}

	/// <summary>
	/// Generates a procedural maze using the Recursive Backtracker (DFS) algorithm.
	/// The maze is generated on a grid where only odd coordinates are valid cells,
	/// and even coordinates are walls/passages between cells.
	/// Mazes are made vertically symmetrical, and sometimes also horizontally symmetrical.
	/// </summary>
	private int[][] GenerateProceduralMaze(int level)
	{
		// Ensure odd dimensions for proper maze generation
		int width = MazeSize.X % 2 == 0 ? MazeSize.X + 1 : MazeSize.X;
		int height = MazeSize.Y % 2 == 0 ? MazeSize.Y + 1 : MazeSize.Y;
		
		// Decide on symmetry type
		// Level 1-2: always vertical symmetry; Level 3+: sometimes both
		bool horizontalSymmetry = level >= 3 && _rng.Next(2) == 0;
		
		// For symmetry, we only generate one quadrant and mirror it.
		// The center row/col (height/2, width/2) is the mirror line.
		// Generation area is the top-left quadrant.
		int genHeight = (height + 1) / 2;
		int genWidth = (width + 1) / 2;
		
		// Initialize grid with all walls (1)
		int[][] maze = new int[height][];
		for (int y = 0; y < height; y++)
		{
			maze[y] = new int[width];
			for (int x = 0; x < width; x++)
			{
				maze[y][x] = 1;
			}
		}
		
		// Calculate the number of cells in the generation quadrant
		int cellsX = (genWidth - 1) / 2;
		int cellsY = (genHeight - 1) / 2;
		
		// Track visited cells
		bool[][] visited = new bool[cellsY][];
		for (int y = 0; y < cellsY; y++)
		{
			visited[y] = new bool[cellsX];
		}
		
		// Start from a random cell in the generation area
		int startX = _rng.Next(cellsX);
		int startY = _rng.Next(cellsY);
		
		// Carve the maze using iterative DFS (Recursive Backtracker)
		Stack<(int x, int y)> stack = new Stack<(int x, int y)>();
		stack.Push((startX, startY));
		visited[startY][startX] = true;
		
		// Mark the starting cell as open
		maze[startY * 2 + 1][startX * 2 + 1] = 0;
		
		while (stack.Count > 0)
		{
			(int cx, int cy) = stack.Peek();
			
			// Get unvisited neighbors
			List<(int x, int y)> neighbors = new List<(int x, int y)>();
			
			// Check all 4 directions
			if (cx > 0 && !visited[cy][cx - 1]) neighbors.Add((cx - 1, cy));
			if (cx < cellsX - 1 && !visited[cy][cx + 1]) neighbors.Add((cx + 1, cy));
			if (cy > 0 && !visited[cy - 1][cx]) neighbors.Add((cx, cy - 1));
			if (cy < cellsY - 1 && !visited[cy + 1][cx]) neighbors.Add((cx, cy + 1));
			
			if (neighbors.Count > 0)
			{
				// Choose a random unvisited neighbor
				(int nx, int ny) = neighbors[_rng.Next(neighbors.Count)];
				visited[ny][nx] = true;
				
				// Remove the wall between current cell and chosen neighbor
				int wallX = cx * 2 + 1 + (nx - cx);
				int wallY = cy * 2 + 1 + (ny - cy);
				maze[wallY][wallX] = 0;
				
				// Mark the neighbor cell as open
				maze[ny * 2 + 1][nx * 2 + 1] = 0;
				
				stack.Push((nx, ny));
			}
			else
			{
				// Backtrack
				stack.Pop();
			}
		}
		
		// Mirror the maze vertically (top to bottom)
		int centerY = height / 2;
		for (int y = 0; y < centerY; y++)
		{
			int mirrorY = height - 1 - y;
			for (int x = 0; x < genWidth; x++)
			{
				maze[mirrorY][x] = maze[y][x];
			}
		}
		
		// Mirror horizontally (left to right) - always do this since we only generated top-left quadrant
		int centerX = width / 2;
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < centerX; x++)
			{
				int mirrorX = width - 1 - x;
				maze[y][mirrorX] = maze[y][x];
			}
		}
		
		// If NOT doing horizontal symmetry, re-randomize the right half to break symmetry
		if (!horizontalSymmetry)
		{
			// Re-generate the right half independently (but keep vertical symmetry)
			// We do this by generating another maze in the top-right quadrant and mirroring down
			int rightCellsX = (width - 1) / 2 - cellsX;
			if (rightCellsX > 0)
			{
				bool[][] rightVisited = new bool[cellsY][];
				for (int y = 0; y < cellsY; y++)
				{
					rightVisited[y] = new bool[rightCellsX];
				}
				
				int rightStartX = _rng.Next(rightCellsX);
				int rightStartY = _rng.Next(cellsY);
				
				Stack<(int x, int y)> rightStack = new Stack<(int x, int y)>();
				rightStack.Push((rightStartX, rightStartY));
				rightVisited[rightStartY][rightStartX] = true;
				
				// Map right quadrant cell coords to maze coords
				int rightOffset = cellsX; // offset in cell coordinates
				maze[rightStartY * 2 + 1][(rightStartX + rightOffset) * 2 + 1] = 0;
				
				while (rightStack.Count > 0)
				{
					(int cx, int cy) = rightStack.Peek();
					
					List<(int x, int y)> neighbors = new List<(int x, int y)>();
					
					if (cx > 0 && !rightVisited[cy][cx - 1]) neighbors.Add((cx - 1, cy));
					if (cx < rightCellsX - 1 && !rightVisited[cy][cx + 1]) neighbors.Add((cx + 1, cy));
					if (cy > 0 && !rightVisited[cy - 1][cx]) neighbors.Add((cx, cy - 1));
					if (cy < cellsY - 1 && !rightVisited[cy + 1][cx]) neighbors.Add((cx, cy + 1));
					
					if (neighbors.Count > 0)
					{
						(int nx, int ny) = neighbors[_rng.Next(neighbors.Count)];
						rightVisited[ny][nx] = true;
						
						int wallX = (cx + rightOffset) * 2 + 1 + (nx - cx);
						int wallY = cy * 2 + 1 + (ny - cy);
						maze[wallY][wallX] = 0;
						
						maze[ny * 2 + 1][(nx + rightOffset) * 2 + 1] = 0;
						
						rightStack.Push((nx, ny));
					}
					else
					{
						rightStack.Pop();
					}
				}
				
				// Mirror the right half vertically
				for (int y = 0; y < centerY; y++)
				{
					int mirrorY = height - 1 - y;
					for (int x = centerX; x < width; x++)
					{
						maze[mirrorY][x] = maze[y][x];
					}
				}
			}
		}
		
		// Apply level-specific modifications
		ApplyLevelModifications(maze, level, (width - 1) / 2, (height - 1) / 2);
		
		// Add matching edge openings for wrap-around
		AddEdgeOpenings(maze);
		
		return maze;

	}

	/// <summary>
	/// Applies modifications to the maze based on the current level.
	/// Higher levels get more complex mazes with fewer rooms and more dead ends.
	/// All levels get extra openings for better flow.
	/// </summary>
	private void ApplyLevelModifications(int[][] maze, int level, int cellsX, int cellsY)
	{
		int height = maze.Length;
		int width = maze[0].Length;
		
		// All levels: add extra openings by removing random walls between open cells
		// This creates more connections and makes the maze less cramped
		int extraOpenings = 15 + level * 3;
		for (int o = 0; o < extraOpenings; o++)
		{
			int attempts = 0;
			while (attempts < 30)
			{
				int wx = _rng.Next(1, width - 1);
				int wy = _rng.Next(1, height - 1);
				
				if (maze[wy][wx] == 1)
				{
					// Check if this wall separates two open cells
					bool horizontal = (wx % 2 == 0 && wy % 2 == 1);
					bool vertical = (wx % 2 == 1 && wy % 2 == 0);
					
					if (horizontal && wx > 0 && wx < width - 1)
					{
						if (maze[wy][wx - 1] == 0 && maze[wy][wx + 1] == 0)
						{
							maze[wy][wx] = 0;
							break;
						}
					}
					else if (vertical && wy > 0 && wy < height - 1)
					{
						if (maze[wy - 1][wx] == 0 && maze[wy + 1][wx] == 0)
						{
							maze[wy][wx] = 0;
							break;
						}
					}
				}
				attempts++;
			}
		}
		
		// Level 1-2: Carve some open rooms for an easier experience
		if (level <= 2)
		{
			// Carve 2-3 open rooms by removing walls in small areas
			int roomsToCarve = 2 + (level == 1 ? 1 : 0);
			for (int r = 0; r < roomsToCarve; r++)
			{
				int roomCX = _rng.Next(1, cellsX - 2);
				int roomCY = _rng.Next(1, cellsY - 2);
				int roomSize = _rng.Next(1, 3); // 1 to 2 cells radius
				
				for (int dy = -roomSize; dy <= roomSize; dy++)
				{
					for (int dx = -roomSize; dx <= roomSize; dx++)
					{
						int wx = (roomCX + dx) * 2 + 1;
						int wy = (roomCY + dy) * 2 + 1;
						if (wx > 0 && wx < width - 1 && wy > 0 && wy < height - 1)
						{
							maze[wy][wx] = 0;
							// Also remove walls between cells in the room
							if (dx > -roomSize) maze[wy][wx - 1] = 0;
							if (dx < roomSize) maze[wy][wx + 1] = 0;
							if (dy > -roomSize) maze[wy - 1][wx] = 0;
							if (dy < roomSize) maze[wy + 1][wx] = 0;
						}
					}
				}
			}
		}
		
		// Level 3+: Remove some dead ends to create loops (makes mazes harder to navigate)
		if (level >= 3)
		{
			int loopsToAdd = Mathf.Min(level * 2, 20);
			for (int l = 0; l < loopsToAdd; l++)
			{
				// Find a wall that separates two open cells and remove it
				int attempts = 0;
				while (attempts < 50)
				{
					int wx = _rng.Next(1, width - 1);
					int wy = _rng.Next(1, height - 1);
					
					if (maze[wy][wx] == 1)
					{
						// Check if this wall separates two open cells
						bool horizontal = (wx % 2 == 0 && wy % 2 == 1);
						bool vertical = (wx % 2 == 1 && wy % 2 == 0);
						
						if (horizontal && wx > 0 && wx < width - 1)
						{
							if (maze[wy][wx - 1] == 0 && maze[wy][wx + 1] == 0)
							{
								maze[wy][wx] = 0;
								break;
							}
						}
						else if (vertical && wy > 0 && wy < height - 1)
						{
							if (maze[wy - 1][wx] == 0 && maze[wy + 1][wx] == 0)
							{
								maze[wy][wx] = 0;
								break;
							}
						}
					}
					attempts++;
				}
			}
		}
		
		// Level 5+: Add extra walls to create more complex paths
		if (level >= 5)
		{
			int extraWalls = Mathf.Min((level - 4) * 3, 15);
			for (int w = 0; w < extraWalls; w++)
			{
				int attempts = 0;
				while (attempts < 30)
				{
					int cx = _rng.Next(1, cellsX - 1);
					int cy = _rng.Next(1, cellsY - 1);
					
					// Try to add a wall in the middle of a passage
					int wx = cx * 2 + 1;
					int wy = cy * 2 + 1;
					
					// Check if this cell is open and has at least 2 open neighbors
					if (maze[wy][wx] == 0)
					{
						int openNeighbors = 0;
						if (wx > 0 && maze[wy][wx - 1] == 0) openNeighbors++;
						if (wx < width - 1 && maze[wy][wx + 1] == 0) openNeighbors++;
						if (wy > 0 && maze[wy - 1][wx] == 0) openNeighbors++;
						if (wy < height - 1 && maze[wy + 1][wx] == 0) openNeighbors++;
						
						if (openNeighbors >= 3)
						{
							maze[wy][wx] = 1;
							break;
						}
					}
					attempts++;
				}
			}
		}
		
		// Ensure the center area is always open for player spawn
		int centerX = width / 2;
		int centerY = height / 2;
		for (int dy = -2; dy <= 2; dy++)
		{
			for (int dx = -2; dx <= 2; dx++)
			{
				int sx = centerX + dx;
				int sy = centerY + dy;
				if (sx >= 0 && sx < width && sy >= 0 && sy < height)
				{
					maze[sy][sx] = 0;
				}
			}
		}
	}

	/// <summary>
	/// Adds matching edge openings on opposite sides of the maze for wrap-around.
	/// For each opening on the left edge, there's a matching opening on the right edge.
	/// For each opening on the top edge, there's a matching opening on the bottom edge.
	/// </summary>
	private void AddEdgeOpenings(int[][] maze)
	{
		int height = maze.Length;
		int width = maze[0].Length;
		
		// Add left-right edge openings (matching pairs)
		// Only carve at odd Y positions (cell centers) to ensure proper alignment
		int openingsPerSide = 2 + _rng.Next(2); // 2-3 openings per side
		List<int> leftOpenings = new List<int>();
		
		for (int o = 0; o < openingsPerSide * 3; o++) // Try more to find valid spots
		{
			// Pick a cell row (odd Y coordinate)
			int cellY = 1 + _rng.Next((height - 1) / 2) * 2;
			if (cellY >= height - 1) continue;
			
			// Check if the cell adjacent to the left edge is open
			if (maze[cellY][1] == 0 && !leftOpenings.Contains(cellY))
			{
				leftOpenings.Add(cellY);
				// Carve left edge opening
				maze[cellY][0] = 0;
				// Carve matching right edge opening
				maze[cellY][width - 1] = 0;
				
				if (leftOpenings.Count >= openingsPerSide)
					break;
			}
		}
		
		// Add top-bottom edge openings (matching pairs)
		int openingsPerSideV = 1 + _rng.Next(2); // 1-2 openings per side
		List<int> topOpenings = new List<int>();
		
		for (int o = 0; o < openingsPerSideV * 3; o++) // Try more to find valid spots
		{
			// Pick a cell column (odd X coordinate)
			int cellX = 1 + _rng.Next((width - 1) / 2) * 2;
			if (cellX >= width - 1) continue;
			
			// Check if the cell adjacent to the top edge is open
			if (maze[1][cellX] == 0 && !topOpenings.Contains(cellX))
			{
				topOpenings.Add(cellX);
				// Carve top edge opening
				maze[0][cellX] = 0;
				// Carve matching bottom edge opening
				maze[height - 1][cellX] = 0;
				
				if (topOpenings.Count >= openingsPerSideV)
					break;
			}
		}
	}

	private void ClearMaze()

	{
		// Remove all wall nodes
		foreach (Node2D wall in _wallNodes)
		{
			if (IsInstanceValid(wall))
				wall.QueueFree();
		}
		_wallNodes.Clear();
		
		// Remove items, enemies, and worms (children that are not walls)
		foreach (Node child in GetChildren())
		{
			if (child is Item || child is Enemy || child is Worm)
			{
				child.QueueFree();
			}
		}

	}

	private void BuildWalls()
	{
		// Create StaticBody2D walls for each wall cell
		for (int y = 0; y < _currentMaze.Length; y++)
		{
			for (int x = 0; x < _currentMaze[y].Length; x++)
			{
				if (_currentMaze[y][x] == 1)
				{
					Vector2 worldPos = new Vector2(
						x * CellSize.X + CellSize.X / 2,
						y * CellSize.Y + CellSize.Y / 2
					);
					
					// Create wall as a StaticBody2D with a colored rectangle
					StaticBody2D wall = new StaticBody2D();
					wall.Name = $"Wall_{x}_{y}";
					wall.Position = worldPos;
					
					// Add collision shape
					CollisionShape2D collisionShape = new CollisionShape2D();
					RectangleShape2D rect = new RectangleShape2D();
					rect.Size = CellSize;
					collisionShape.Shape = rect;
					wall.AddChild(collisionShape);
					
					// Add a colored sprite for visibility using a generated texture
					Sprite2D wallSprite = new Sprite2D();
					int cellW = (int)CellSize.X;
					int cellH = (int)CellSize.Y;
					Image image = Image.CreateEmpty(cellW, cellH, false, Image.Format.Rgba8);

					image.Fill(new Color(0.3f, 0.3f, 0.8f)); // Blue walls
					// Add border for definition
					for (int px = 0; px < cellW; px++)
					{
						image.SetPixel(px, 0, new Color(0.2f, 0.2f, 0.6f));
						image.SetPixel(px, cellH - 1, new Color(0.2f, 0.2f, 0.6f));
					}
					for (int py = 0; py < cellH; py++)
					{
						image.SetPixel(0, py, new Color(0.2f, 0.2f, 0.6f));
						image.SetPixel(cellW - 1, py, new Color(0.2f, 0.2f, 0.6f));
					}
					ImageTexture texture = ImageTexture.CreateFromImage(image);
					wallSprite.Texture = texture;
					wall.AddChild(wallSprite);
					
					// Add to groups for collision detection
					wall.AddToGroup("walls");
					
					AddChild(wall);
					_wallNodes.Add(wall);
				}
			}
		}
	}

	private int PlaceItems()
	{
		int count = 0;
		int itemsToPlace = 4 + (_gameManager?.CurrentLevel ?? 1); // Start at 5, +1 per level
		
		count = SpawnItems(itemsToPlace);
		
		return count;
	}
	
	/// <summary>
	/// Spawns additional items in empty cells of the maze.
	/// Used when the last enemy is killed and there are no items left.
	/// </summary>
	public int SpawnItems(int count)
	{
		int spawned = 0;
		
		// Find empty cells and place items
		List<Vector2I> emptyCells = GetEmptyCells();
		
		// Remove cells that already have items in them
		List<Vector2I> occupiedCells = new List<Vector2I>();
		foreach (Node child in GetChildren())
		{
			if (child is Item item && IsInstanceValid(item))
			{
				Vector2I cell = new Vector2I(
					Mathf.FloorToInt(item.GlobalPosition.X / CellSize.X),
					Mathf.FloorToInt(item.GlobalPosition.Y / CellSize.Y)
				);
				occupiedCells.Add(cell);
			}
		}
		emptyCells.RemoveAll(cell => occupiedCells.Contains(cell));
		
		// Shuffle empty cells
		for (int i = emptyCells.Count - 1; i > 0; i--)
		{
			int j = _rng.Next(0, i + 1);
			Vector2I temp = emptyCells[i];
			emptyCells[i] = emptyCells[j];
			emptyCells[j] = temp;
		}
		
		int toPlace = Mathf.Min(count, emptyCells.Count);
		for (int i = 0; i < toPlace; i++)
		{
			Vector2I cell = emptyCells[i];
			Vector2 worldPos = new Vector2(
				cell.X * CellSize.X + CellSize.X / 2,
				cell.Y * CellSize.Y + CellSize.Y / 2
			);
			
			if (ItemScene != null)
			{
				Item item = ItemScene.Instantiate<Item>();
				AddChild(item);
				item.GlobalPosition = worldPos;
				spawned++;
			}
		}
		
		return spawned;
	}

	private int PlaceEnemies(int level)
	{
		int count = 0;
		int enemiesToPlace = 5 + level * 2;
		
		List<Vector2I> emptyCells = GetEmptyCells();
		
		// Shuffle empty cells
		for (int i = emptyCells.Count - 1; i > 0; i--)
		{
			int j = _rng.Next(0, i + 1);
			Vector2I temp = emptyCells[i];
			emptyCells[i] = emptyCells[j];
			emptyCells[j] = temp;
		}
		
		int sharksPlaced = 0;
		int maxSharks = (level >= 2) ? 1 : 0; // Sharks start appearing on level 2
		
		int pyramidsPlaced = 0;
		int maxPyramids = (level >= 4) ? 1 : 0; // Pyramids start appearing on level 4

		
		int ghostsPlaced = 0;
		int maxGhosts = (level >= 4) ? 1 : 0; // Ghosts start appearing on level 4
		
		int toPlace = Mathf.Min(enemiesToPlace, emptyCells.Count);
		for (int i = 0; i < toPlace; i++)
		{
			Vector2I cell = emptyCells[i];
			Vector2 worldPos = new Vector2(
				cell.X * CellSize.X + CellSize.X / 2,
				cell.Y * CellSize.Y + CellSize.Y / 2
			);
			
			if (EnemyScenes != null && EnemyScenes.Length > 0)
			{
				// Pick a random enemy scene, but limit special types
				int enemyIndex = _rng.Next(0, EnemyScenes.Length);
				PackedScene selectedScene = EnemyScenes[enemyIndex];
				
				// Check if this is a shark scene (index 1) and if we've hit the limit
				if (enemyIndex == 1 && sharksPlaced >= maxSharks)
				{
					// Fall back to the first enemy type instead
					selectedScene = EnemyScenes[0];
					enemyIndex = 0;
				}
				
				// Check if this is a pyramid scene (index 2) and if we've hit the limit
				if (enemyIndex == 2 && pyramidsPlaced >= maxPyramids)
				{
					// Fall back to the first enemy type instead
					selectedScene = EnemyScenes[0];
					enemyIndex = 0;
				}
				
				// Check if this is a ghost scene (index 3) and if we've hit the limit
				if (enemyIndex == 3 && ghostsPlaced >= maxGhosts)
				{
					// Fall back to the first enemy type instead
					selectedScene = EnemyScenes[0];
					enemyIndex = 0;
				}
				
				Enemy enemy = selectedScene.Instantiate<Enemy>();
				AddChild(enemy);
				enemy.GlobalPosition = worldPos;
				enemy.BulletScene = BulletScene;
				
				// Pass WormScene to pyramid enemies
				if (enemyIndex == 2 && WormScene != null)
				{
					enemy.WormScene = WormScene;
				}
				
				count++;
				
				if (enemyIndex == 1)
					sharksPlaced++;
				if (enemyIndex == 2)
					pyramidsPlaced++;
				if (enemyIndex == 3)
					ghostsPlaced++;
			}

		}

		
		return count;
	}




	private List<Vector2I> GetEmptyCells()
	{
		List<Vector2I> emptyCells = new List<Vector2I>();
		
		if (_currentMaze == null) return emptyCells;
		
		for (int y = 0; y < _currentMaze.Length; y++)
		{
			for (int x = 0; x < _currentMaze[y].Length; x++)
			{
				if (_currentMaze[y][x] == 0)
				{
					emptyCells.Add(new Vector2I(x, y));
				}
			}
		}
		
		return emptyCells;
	}

	public Vector2 GetPlayerSpawnPosition()
	{
		// Find center of maze
		if (_currentMaze == null) return Vector2.Zero;
		
		int centerX = _currentMaze[0].Length / 2;
		int centerY = _currentMaze.Length / 2;
		
		return new Vector2(
			centerX * CellSize.X + CellSize.X / 2,
			centerY * CellSize.Y + CellSize.Y / 2
		);
	}
	
	/// <summary>
	/// Returns the current maze grid for debugging purposes.
	/// </summary>
	public int[][] GetMazeGrid()
	{
		return _currentMaze;
	}
	
	/// <summary>
	/// Returns the total pixel size of the maze (width, height).
	/// Used for wrap-around calculations.
	/// </summary>
	public Vector2 GetMazePixelSize()
	{
		if (_currentMaze == null) return Vector2.Zero;
		return new Vector2(
			_currentMaze[0].Length * CellSize.X,
			_currentMaze.Length * CellSize.Y
		);
	}
	
	/// <summary>
	/// Checks if a world position is in an open cell (not a wall).
	/// Used by enemies to find valid spawn positions.
	/// </summary>

	public bool IsPositionOpen(Vector2 worldPos)
	{
		if (_currentMaze == null) return false;
		
		int cellX = Mathf.FloorToInt(worldPos.X / CellSize.X);
		int cellY = Mathf.FloorToInt(worldPos.Y / CellSize.Y);
		
		if (cellX < 0 || cellX >= _currentMaze[0].Length || cellY < 0 || cellY >= _currentMaze.Length)
			return false;
		
		return _currentMaze[cellY][cellX] == 0;
	}
	
	public Vector2 WrapPosition(Vector2 position)

	{
		Vector2 mazeSize = GetMazePixelSize();
		if (mazeSize == Vector2.Zero) return position;
		
		float wrappedX = position.X;
		float wrappedY = position.Y;
		
		if (position.X < 0)
			wrappedX = mazeSize.X + position.X;
		else if (position.X >= mazeSize.X)
			wrappedX = position.X - mazeSize.X;
		
		if (position.Y < 0)
			wrappedY = mazeSize.Y + position.Y;
		else if (position.Y >= mazeSize.Y)
			wrappedY = position.Y - mazeSize.Y;
		
		return new Vector2(wrappedX, wrappedY);
	}
	
	/// <summary>
	/// Converts a world position to cell coordinates.
	/// Uses FloorToInt with half-cell offset to avoid banker's rounding issues
	/// (e.g., 8.5 rounding to 8 instead of 9).
	/// </summary>
	public Vector2I WorldToCell(Vector2 worldPos)
	{
		return new Vector2I(
			Mathf.FloorToInt(worldPos.X / CellSize.X),
			Mathf.FloorToInt(worldPos.Y / CellSize.Y)
		);
	}
	
	/// <summary>
	/// Converts cell coordinates to the center of the cell in world space.
	/// </summary>
	public Vector2 CellToWorld(Vector2I cell)
	{
		return new Vector2(
			cell.X * CellSize.X + CellSize.X / 2,
			cell.Y * CellSize.Y + CellSize.Y / 2
		);
	}
	
	/// <summary>
	/// Checks if a cell coordinate is within the maze bounds and is an open path (not a wall).
	/// </summary>
	public bool IsCellOpen(Vector2I cell)
	{
		if (_currentMaze == null) return false;
		if (cell.X < 0 || cell.X >= _currentMaze[0].Length || cell.Y < 0 || cell.Y >= _currentMaze.Length)
			return false;
		return _currentMaze[cell.Y][cell.X] == 0;
	}
	
	/// <summary>
	/// Performs a Greedy Best-First Search from startCell to endCell through the maze.
	/// Uses Manhattan distance heuristic to prioritize cells closer to the target.
	/// This finds paths much faster than BFS and naturally goes toward the target.
	/// Uses a 2D int array for visited tracking (much faster than Dictionary/HashSet).
	/// Returns a list of cell coordinates representing the path from start to end (inclusive).
	/// Returns an empty list if no path is found.
	/// MaxSteps limits the search to prevent long processing times.
	/// </summary>
	public List<Vector2I> FindPathBFS(Vector2I startCell, Vector2I endCell, int maxSteps = 500)
	{
		List<Vector2I> path = new List<Vector2I>();
		if (_currentMaze == null) return path;
		if (!IsCellOpen(startCell) || !IsCellOpen(endCell)) return path;
		if (startCell == endCell) { path.Add(startCell); return path; }
		
		int width = _currentMaze[0].Length;
		int height = _currentMaze.Length;
		
		// Use a 2D int array for visited tracking (0=unvisited, 1=visited)
		int[][] visited = new int[height][];
		for (int y = 0; y < height; y++)
		{
			visited[y] = new int[width];
		}
		
		// Use a 2D array to store the parent of each cell for path reconstruction
		// Stored as a single int: (parentY << 16) | parentX, or -1 for no parent
		int[][] parentData = new int[height][];
		for (int y = 0; y < height; y++)
		{
			parentData[y] = new int[width];
			for (int x = 0; x < width; x++)
				parentData[y][x] = -1;
		}
		
		// Greedy Best-First Search using sorted insertion by Manhattan distance to target.
		// Cells are inserted in sorted order so the best cell is always at the front (O(1) pop).
		// This is much faster than scanning the entire frontier each iteration.
		List<Vector2I> frontier = new List<Vector2I>();
		frontier.Add(startCell);
		visited[startCell.Y][startCell.X] = 1;
		
		// Precompute target distance for each cell to avoid recomputing
		int targetX = endCell.X;
		int targetY = endCell.Y;
		
		// Cardinal directions: right, left, down, up
		Vector2I[] directions = { new Vector2I(1, 0), new Vector2I(-1, 0), new Vector2I(0, 1), new Vector2I(0, -1) };
		
		bool found = false;
		int steps = 0;
		
		while (frontier.Count > 0 && steps < maxSteps)
		{
			// Pop the best cell from the front (sorted by Manhattan distance)
			Vector2I current = frontier[0];
			frontier.RemoveAt(0);
			steps++;
			
			if (current == endCell)
			{
				found = true;
				break;
			}
			
			for (int d = 0; d < 4; d++)
			{
				int nx = current.X + directions[d].X;
				int ny = current.Y + directions[d].Y;
				
				// Bounds check
				if (nx < 0 || nx >= width || ny < 0 || ny >= height)
					continue;
				
				// Not visited and is open path
				if (visited[ny][nx] == 0 && _currentMaze[ny][nx] == 0)
				{
					visited[ny][nx] = 1;
					parentData[ny][nx] = (current.Y << 16) | (current.X & 0xFFFF);
					
					// Insert in sorted order by Manhattan distance to target
					// This keeps the best cell at the front for O(1) popping
					int newDist = Mathf.Abs(nx - targetX) + Mathf.Abs(ny - targetY);
					int insertIdx = 0;
					while (insertIdx < frontier.Count)
					{
						int existingDist = Mathf.Abs(frontier[insertIdx].X - targetX) + Mathf.Abs(frontier[insertIdx].Y - targetY);
						if (newDist < existingDist)
							break;
						insertIdx++;
					}
					frontier.Insert(insertIdx, new Vector2I(nx, ny));
				}
			}
		}
		
		if (!found) return path;
		
		// Reconstruct path from end to start
		int px = endCell.X;
		int py = endCell.Y;
		while (parentData[py][px] != -1)
		{
			path.Add(new Vector2I(px, py));
			int parent = parentData[py][px];
			px = parent & 0xFFFF;
			py = parent >> 16;
		}
		path.Add(startCell);
		path.Reverse(); // Now path is from start to end
		
		return path;
	}
	
	/// <summary>
	/// Finds the nearest open cell to the given cell by spiral search.
	/// Returns the original cell if it's already open.
	/// </summary>
	private Vector2I FindNearestOpenCell(Vector2I cell)
	{
		if (IsCellOpen(cell)) return cell;
		
		int maxRadius = 10;
		for (int r = 1; r <= maxRadius; r++)
		{
			for (int dx = -r; dx <= r; dx++)
			{
				for (int dy = -r; dy <= r; dy++)
				{
					if (Mathf.Abs(dx) != r && Mathf.Abs(dy) != r) continue;
					Vector2I testCell = new Vector2I(cell.X + dx, cell.Y + dy);
					if (IsCellOpen(testCell))
						return testCell;
				}
			}
		}
		return cell;
	}

	/// <summary>
	/// Finds a path from a world position to a target world position using BFS.
	/// Returns a list of world positions (cell centers) representing the path.
	/// Returns an empty list if no path is found.
	/// Automatically finds nearest open cells if start or end is in a wall.
	/// </summary>
	public List<Vector2> FindPathWorld(Vector2 fromWorld, Vector2 toWorld, int maxSteps = 500)
	{
		Vector2I startCell = FindNearestOpenCell(WorldToCell(fromWorld));
		Vector2I endCell = FindNearestOpenCell(WorldToCell(toWorld));
		
		List<Vector2I> cellPath = FindPathBFS(startCell, endCell, maxSteps);
		List<Vector2> worldPath = new List<Vector2>();
		
		foreach (Vector2I cell in cellPath)
		{
			worldPath.Add(CellToWorld(cell));
		}
		
		return worldPath;
	}


}


