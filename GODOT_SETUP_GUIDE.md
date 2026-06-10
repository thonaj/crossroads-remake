# Godot Setup Guide for Unity Developers

This guide walks you through setting up and running the Crossroads remake in Godot 4.6, assuming you have some Unity experience but are new to Godot.

---

## Step 1: Install Godot 4.6

1. Go to https://godotengine.org/download/windows/
2. Download **Godot Engine 4.6** (the standard version, not .NET — we need the .NET version)
3. Actually, since this project uses C#, you need the **.NET version**:
   - Scroll down to the **Godot 4.6 .NET** section
   - Download `Godot_v4.6-stable_mono_win64.zip`
4. Extract the zip to a folder (e.g., `C:\Godot`)
5. Run `Godot_v4.6-stable_mono_win64.exe`

> **Note:** You'll also need .NET SDK 8.0 installed. If you don't have it:
> - Go to https://dotnet.microsoft.com/en-us/download/dotnet/8.0
> - Download and install the **.NET SDK 8.0** (x64)

---

## Step 2: Open the Project

1. Launch Godot 4.6
2. Click **"Import"** button
3. Navigate to `C:\Git\crossroads-remake`
4. Select the `project.godot` file
5. Click **"Import & Edit"**

The project will open. Godot may take a moment to import assets and build the C# solution.

---

## Step 3: Understanding Godot vs Unity (Quick Reference)

| Unity Concept | Godot Equivalent |
|---|---|
| GameObject | Node |
| Component | Node (everything is a node) |
| Transform | Node2D (for 2D) or Node3D (for 3D) |
| MonoBehaviour | Custom C# script inheriting from Node |
| Scene | Scene (.tscn file) |
| Prefab | Also a Scene (.tscn) |
| Collider | CollisionShape2D / CollisionShape3D |
| Rigidbody | RigidBody2D / CharacterBody2D |
| Animator | AnimationPlayer / AnimatedSprite2D |
| Awake() | _Ready() |
| Update() | _Process(delta) |
| FixedUpdate() | _PhysicsProcess(delta) |
| Start() | _Ready() (called after all _Ready) |
| OnCollisionEnter | _on_body_entered signal |
| OnTriggerEnter | _on_area_entered signal |
| Input.GetAxis | Input.GetVector() or Input.GetAxis() |
| SerializeField | [Export] attribute |
| SceneManager.LoadScene | GetTree().ChangeSceneToFile() |
| DontDestroyOnLoad | Autoload (singleton) |

---

## Step 4: Set Up the GameManager as an Autoload (Singleton)

In Unity, you might use a singleton pattern or DontDestroyOnLoad. In Godot, this is called an **Autoload**.

1. In the Godot editor, go to **Project > Project Settings** (top menu)
2. Click the **"Autoload"** tab
3. In the **"Path"** field, click the folder icon and navigate to:
   - `res://Scripts/GameManager.cs`
4. The **"Node Name"** should auto-fill as `GameManager`
5. Click **"Add"**
6. You should now see `GameManager` in the list

This makes GameManager accessible from any script via `GameManager` (or `/root/GameManager`).

---

## Step 5: Create Individual Scene Files

The main Game.tscn references scripts directly, but we need to create proper scene files for the player, bullets, enemies, and items so they have sprites and collision shapes.

### Create Player.tscn

1. In the **FileSystem** dock (bottom-left), right-click on `Scenes/` folder
2. Select **"New > Scene"**
3. In the scene tree (top-left), click **"Other Node"**
4. Search for and select **"CharacterBody2D"**
5. Name it **"Player"**
6. Save: **Scene > Save Scene** (or Ctrl+S), name it `Player.tscn` in the `Scenes/` folder

Now add children to the Player node:
1. Right-click **Player** > **Add Child Node**
2. Add a **CollisionShape2D**:
   - Select it, in the Inspector (right side), find **Shape** property
   - Click the dropdown > **New RectangleShape2D**
   - Set **Size** to (24, 24)
3. Add an **AnimatedSprite2D**:
   - Select it, in the Inspector, find **SpriteFrames**
   - Click **"New SpriteFrames"** then click it again to edit
   - In the bottom panel, the SpriteFrames editor opens
   - Click **"Add Animation"** and create: `idle`, `walk`, `walk_up`, `walk_down`, `walk_left`, `walk_right`, `death`
   - For now, leave them empty (we'll add sprites later)

Attach the script:
1. Select the **Player** node
2. In the Inspector, click the **"Script"** dropdown > **Load**
3. Navigate to `res://Scripts/Player.cs`
4. Click **Open**

Set the BulletScene export:
1. With Player selected, in the Inspector find **BulletScene** (under Script Variables)
2. We'll assign this after creating Bullet.tscn

### Create Bullet.tscn

1. **Scene > New Scene**
2. **Other Node** > **Area2D** > Name: **Bullet**
3. Save as `Scenes/Bullet.tscn`

Add children:
1. **CollisionShape2D** - Shape: **New RectangleShape2D**, Size: (8, 8)
2. **Sprite2D** (or AnimatedSprite2D) - for now, just a colored rectangle

Attach script:
1. Select **Bullet** node
2. Load script from `res://Scripts/Bullet.cs`

### Create Enemy.tscn

1. **Scene > New Scene**
2. **Other Node** > **CharacterBody2D** > Name: **Enemy**
3. Save as `Scenes/Enemy.tscn`

Add children:
1. **CollisionShape2D** - Shape: **New RectangleShape2D**, Size: (24, 24)
2. **AnimatedSprite2D** - Create animations: `idle`, `move`, `move_up`, `move_down`, `move_left`, `move_right`, `death`

Attach script:
1. Select **Enemy** node
2. Load script from `res://Scripts/Enemy.cs`

### Create Item.tscn

1. **Scene > New Scene**
2. **Other Node** > **Area2D** > Name: **Item**
3. Save as `Scenes/Item.tscn`

Add children:
1. **CollisionShape2D** - Shape: **New RectangleShape2D**, Size: (16, 16)
2. **AnimatedSprite2D** - Create animations: `default`, `collect`

Attach script:
1. Select **Item** node
2. Load script from `res://Scripts/Item.cs`

---

## Step 6: Wire Up the Main Game Scene

1. Open `Scenes/Game.tscn` (double-click in FileSystem)
2. You'll see the scene tree with MazeManager, Player, and HUD

### Fix the Player node in Game.tscn

The Player in Game.tscn currently has inline nodes. We should replace it with our Player.tscn instance:

1. Right-click the **Player** node in the scene tree
2. Select **"Editable Children"** (this lets us modify the instance)
3. OR better: Delete the current Player node and instance Player.tscn:
   - Right-click **Player** > **Delete**
   - Click the **"Instance Child Scene"** button (chain link icon) at the top of the scene tree
   - Select `Player.tscn`
   - Name it **Player**

### Set up the TileMap for walls

1. Select the **TileMap** node under MazeManager
2. In the Inspector, find the **TileSet** property
3. Click the dropdown > **"New TileSet"**
4. Click the TileSet to open the TileSet editor in the bottom panel
5. Click **"Add Tile"** and set the size to 32x32
6. For now, you can create a simple colored square texture:
   - In the FileSystem, right-click `Assets/Sprites/tiles/` > **New Resource > Image**
   - Create a simple 32x32 PNG (or use Godot's built-in placeholder)

### Assign BulletScene references

1. Select the **Player** node
2. In the Inspector, find **BulletScene** under Script Variables
3. Click and select `Scenes/Bullet.tscn`

### Set up MazeManager

1. Select the **MazeManager** node
2. In the Inspector:
   - **ItemScene** → assign `Scenes/Item.tscn`
   - **EnemyScenes** (array) → add elements and assign `Scenes/Enemy.tscn` (you can add multiple for different enemy types)
   - **CellSize** → (32, 32)
   - **MazeSize** → (20, 15)

---

## Step 7: Add Placeholder Sprites (So You Can See Something)

Since we don't have real art yet, let's create colored rectangles as placeholders:

### Quick way - Use ColorRect or colored sprites:

For each scene (Player, Enemy, Bullet, Item), instead of (or in addition to) AnimatedSprite2D:

1. Add a **ColorRect** as a child
2. Set its **Size** to match the collision shape
3. Set its **Color** to something visible:
   - Player: Green
   - Enemy: Red
   - Bullet: Yellow
   - Item: Blue

OR even simpler - use **Sprite2D** with a colored texture:

1. In the FileSystem, right-click > **New Resource > Image**
2. Create a small colored PNG (you can use Paint or any image editor)
3. Drag it onto the Sprite2D's **Texture** property

---

## Step 8: Add a Camera

The game needs a Camera2D to follow the player:

1. In `Game.tscn`, right-click the **Player** node
2. **Add Child Node** > **Camera2D**
3. Select the Camera2D
4. In the Inspector, check **"Enabled"** (should be on by default)
5. Check **"Position Smoothing"** for smooth camera follow (optional)

---

## Step 9: Configure Display/Window Size

1. Go to **Project > Project Settings**
2. Click the **"Display"** tab
3. Under **Window**:
   - Set **Width** to 640 (20 tiles × 32px)
   - Set **Height** to 480 (15 tiles × 32px)
   - Set **Mode** to "2d"
   - Check **"Resizable"** if desired
   - Set **Aspect** to "keep" (maintains aspect ratio)

---

## Step 10: Run the Game

1. Click the **"Play"** button (triangle icon) in the top-right corner
   - OR press **F5** (or **F6** to run with specific scene)
2. The game should start with:
   - WASD or Arrow Keys to move
   - Space or Enter to shoot
   - Enemies will spawn and move around
   - Items (blue squares) can be collected

---

## Step 11: Build the C# Project (if you get errors)

If you see errors about missing C# classes:

1. In Godot, go to **Project > Tools > C# > Create C# Solution**
2. Then **Project > Tools > C# > Build C# Solution**
3. Wait for the build to complete

---

## Common Issues & Fixes

| Issue | Fix |
|---|---|
| "Script not found" errors | Make sure scripts are in `Scripts/` folder and scenes reference them correctly |
| C# build errors | Go to **Project > Tools > C# > Build Solution** |
| Player doesn't move | Check Input Map in Project Settings - ensure move_up/down/left/right and shoot actions exist |
| No walls visible | TileMap needs a TileSet with at least one tile assigned |
| "NullReferenceException" | GameManager needs to be added as an Autoload (Step 4) |
| Can't see anything | Add a Camera2D to the Player (Step 8) |
| Bullets not appearing | Assign BulletScene to Player's script variables in Inspector |

---

## Next Steps After Getting It Running

1. **Create pixel art sprites** for the player, enemies, walls, items, and bullets
2. **Set up AnimatedSprite2D animations** with the sprites
3. **Add sound effects** (shoot, collect, hit, death)
4. **Create more maze levels** in MazeManager.cs
5. **Add a main menu** scene
6. **Polish** with particles, screen shake, etc.

---

## Godot Editor Layout (Quick Tour)

```
┌─────────────────┬──────────────────────┬─────────────────┐
│  Scene Tree     │   Viewport (Game)    │   Inspector     │
│  (Top-Left)     │   (Center)           │   (Right)       │
│                 │                      │                 │
│  Lists all      │   Where you see      │   Properties    │
│  nodes in the   │   and interact       │   of selected   │
│  current scene  │   with the game      │   node/script   │
│                 │                      │                 │
├─────────────────┴──────────────────────┴─────────────────┤
│  Bottom Panel                                              │
│  FileSystem | Output | Debugger | Animation | SpriteFrames │
└───────────────────────────────────────────────────────────┘
```

- **Scene Tree** (top-left): Like Unity's Hierarchy
- **Viewport** (center): Like Unity's Scene/Game view
- **Inspector** (right): Like Unity's Inspector
- **FileSystem** (bottom-left): Like Unity's Project window
