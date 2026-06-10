now create# Crossroads Remake

A Godot Engine 4.6 remake of the classic 1984 Commodore 64 game **Crossroads** by Mastertronic.

## About the Original Game

**Crossroads** (1984) was a maze-based action game for the Commodore 64 published by Mastertronic. The player navigates a procedurally generated maze, collecting items while avoiding patrolling and chasing enemies. The game featured:

- **Procedurally generated mazes** - Each level had a unique layout
- **Item collection** - Collect all items to complete a level
- **Multiple enemy types** - Patrolling enemies (follow set paths) and chasing enemies (pursue the player)
- **Shooting mechanics** - Players could shoot enemies with projectiles
- **Increasing difficulty** - More enemies and complex mazes in higher levels

## Project Structure

```
crossroads-remake/
├── Assets/
│   └── Sprites/           # Game sprites (PNG + SVG source files)
│       ├── player.png     # Player character sprite
│       ├── bullet.png     # Projectile sprite
│       ├── enemy_patrol.png # Patrolling enemy sprite
│       ├── enemy_chase.png  # Chasing enemy sprite
│       ├── item.png       # Collectible item sprite
│       └── wall.svg       # Wall tile SVG source
├── Scenes/
│   ├── Game.tscn          # Main game scene (entry point)
│   ├── Player.tscn        # Player character scene
│   ├── Enemy.tscn         # Enemy scene
│   ├── Bullet.tscn        # Projectile scene
│   └── Item.tscn          # Collectible item scene
├── Scripts/
│   ├── GameManager.cs     # Autoload - game state, level progression, scoring
│   ├── MazeManager.cs     # Procedural maze generation algorithm
│   ├── Player.cs          # Player movement, shooting, collision
│   ├── Enemy.cs           # Enemy AI (patrol + chase behaviors)
│   ├── Bullet.cs          # Projectile movement and collision
│   ├── HUD.cs             # HUD display (score, lives, level, items)
│   └── Item.cs            # Item collection logic
├── project.godot          # Godot project configuration
├── node_2d.tscn           # Default empty scene
└── CLINE.md               # This file - project documentation
```

## Current State

The project is in **early development** with the following implemented:

### Working
- ✅ **Procedural maze generation** - Mazes are generated with walls, corridors, and rooms
- ✅ **Player movement** - WASD/Arrow keys with smooth movement
- ✅ **Shooting** - Space/Shift to shoot bullets in the direction the player is facing
- ✅ **Enemy AI** - Patrolling enemies (random direction changes) and chasing enemies (pursue player)
- ✅ **Item collection** - Items placed in maze, collected on contact
- ✅ **Level progression** - Collect all items to advance to the next level
- ✅ **HUD** - Score, lives, level number, and items collected display
- ✅ **Game over screen** - Displayed when lives reach 0
- ✅ **Level cleared screen** - Displayed when all items collected
- ✅ **Bullet ricochet** - Bullets bounce off walls up to 3 times
- ✅ **Enemy shooting** - Enemies can shoot at the player
- ✅ **Collision detection** - Player-enemy, bullet-wall, bullet-enemy, bullet-player collisions
- ✅ **C# scripts** - All game logic written in C# with Godot 4.6 Mono

### Needs Work / Known Issues
- ❌ **Visual polish** - Walls use generated textures, sprites are basic colored shapes
- ❌ **Sound effects** - No audio yet
- ❌ **Title screen** - No menu/title screen
- ❌ **Enemy variety** - Only patrol and chase types, could use more
- ❌ **Power-ups** - No power-up system yet

## How to Run

1. Open Godot 4.6 Mono editor
2. Open the project from `c:\Git\crossroads-remake`
3. Run the main scene (`Scenes/Game.tscn`)
4. Or use the command line:
   ```
   Godot_v4.6.3-stable_mono_win64_console.exe --path c:\Git\crossroads-remake res://Scenes/Game.tscn
   ```

## Controls

| Action | Key |
|--------|-----|
| Move Up | W / Up Arrow |
| Move Down | S / Down Arrow |
| Move Left | A / Left Arrow |
| Move Right | D / Right Arrow |
| Shoot | Space / Shift |
| Pause | Escape / P |

## Development

### Prerequisites
- Godot Engine 4.6 Mono (C# support)
- .NET SDK (for C# compilation)

### Building
The C# project auto-builds when running from the editor. For manual build:
```
dotnet build
```

### Adding New Assets
1. Place sprite files (PNG or SVG) in `Assets/Sprites/`
2. Open the Godot editor to auto-import them (generates `.import` and `.ctex` files)
3. Reference them in scenes using `res://Assets/Sprites/filename.png` or `res://Assets/Sprites/filename.svg`

### Creating Sprites (Best Approach)

**Recommended: Generate PNGs directly with Python**

Godot loads PNG natively as `Texture2D`. SVGs require import and can be unreliable. The best approach for pixel art sprites is to generate PNGs programmatically using Python's built-in `struct` and `zlib` modules (no external dependencies needed).

**Python PNG Generator Template:**

```python
import struct, zlib

width, height = 32, 32
pixels = []  # List of (x, y, (R,G,B,A)) tuples

# Define your colors
COLOR = (255, 0, 0, 255)  # RGBA
EMPTY = (0, 0, 0, 0)      # Transparent

def set_pixel(x, y, color):
    pixels.append((x, y, color))

# Draw your sprite here using set_pixel() and loops
# Example: for x in range(10, 22): set_pixel(x, y, COLOR)

# Build raw pixel data
raw = b''
for y in range(height):
    raw += b'\x00'  # PNG filter byte
    for x in range(width):
        found = False
        for px, py, color in pixels:
            if px == x and py == y:
                raw += struct.pack('BBBB', *color)
                found = True
                break
        if not found:
            raw += struct.pack('BBBB', *EMPTY)

def create_png(width, height, raw_data):
    def chunk(chunk_type, data):
        c = chunk_type + data
        crc = struct.pack('>I', zlib.crc32(c) & 0xffffffff)
        return struct.pack('>I', len(data)) + c + crc
    sig = b'\x89PNG\r\n\x1a\n'
    ihdr = chunk(b'IHDR', struct.pack('>IIBBBBB', width, height, 8, 6, 0, 0, 0))
    idat = chunk(b'IDAT', zlib.compress(raw_data))
    iend = chunk(b'IEND', b'')
    return sig + ihdr + idat + iend

png_data = create_png(width, height, raw)
with open('Assets/Sprites/your_sprite.png', 'wb') as f:
    f.write(png_data)
```

**Important Notes:**
- **Run Python from PowerShell** (`powershell -Command "python script.py"`) - cmd.exe may have filesystem redirection issues on Windows
- **Always open the Godot editor** after adding new sprites to trigger the import process (generates `.import` and `.ctex` files in `.godot/imported/`)
- **Do NOT manually create `.import` files** - let Godot generate them
- **32x32 pixels** is the standard sprite size for this project (scaled up in scenes as needed)
- **Use RGBA color format** for transparency support

## Roadmap

1. **Phase 1** (Current) - Core gameplay loop working
2. **Phase 2** - Visual polish, proper pixel art sprites, animations
3. **Phase 3** - Sound effects and music
4. **Phase 4** - Title screen, game over, high scores
5. **Phase 5** - Power-ups, enemy variety, special items
6. **Phase 6** - Polish, balancing, release
