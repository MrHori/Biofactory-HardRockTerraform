# Biofactory — Hard Rock Terraform

A lightweight fan-made modification for **Biofactory Playtest** that allows destroying **Hard Rock** using the standard terraforming tool just like regular dirt (without adding mined blocks to your inventory).

For better visual clarity, the terraforming brush highlights terrain types in three colors:
- **Green:** Regular dirt (diggable)
- **Purple:** Hard rock (now diggable)
- **Red:** Empty space / unbreakable objects

> ⚠️ **Disclaimer:** This is an unofficial modification created by patching the game's assembly (`Biofactory.World.dll`). Always back up your original game files and save data (`%USERPROFILE%\AppData\LocalLow\Bioreactor Studios\Biofactory\saves`) before installing. Future game updates may break compatibility.

---

## Transparency & Source Diff (What Was Changed)

To ensure complete transparency and security, here are the exact three code modifications made inside `Biofactory.World.dll` (`Biofactory.Environment` namespace). You can apply these changes yourself using **dnSpyEx** without downloading any pre-compiled `.dll` files!

### 1. `Terrain.IsTerrainInBrush`
Removed the `!terrainBlockAtPosition.IsIndestructible` check so the brush recognizes hard rock as valid terrain:
```csharp
if (terrainBlockAtPosition)
```

### 2. `Terrain.SetTerrainID`
Removed the `!terrainBlockAtPosition.IsIndestructible` check when clearing cells (`value == 0`):
```csharp
if (value == 0)
```

### 3. `TerrainBrushPreview.Refresh`
Added state `2` to highlight indestructible blocks (Hard Rock) in purple (`new Color(0.65f, 0.25f, 0.95f, 0.45f)`):
```csharp
TerrainBlock terrainBlockAtPosition = terrain.GetTerrainBlockAtPosition(this._brushCells[i]);
int num = ((terrainBlockAtPosition == null) ? 0 : (terrainBlockAtPosition.IsIndestructible ? 2 : 1));
if (this._states[i] != num)
{
    this._states[i] = num;
    Color color = ((num == 1) ? TerrainBrushPreview.DiggableColor : ((num == 2) ? new Color(0.65f, 0.25f, 0.95f, 0.45f) : TerrainBrushPreview.BlockedColor));
    this._block.SetColor(TerrainBrushPreview.BaseColorId, color);
    this._renderers[i].SetPropertyBlock(this._block);
}
```

---

## Installation (Pre-compiled Release)

1. Download `Biofactory.World.dll` from the **[Releases](../../releases)** tab on the right.
2. Open your game directory:  
   `C:\Program Files (x86)\Steam\steamapps\common\Biofactory Playtest\Biofactory_Data\Managed`
3. **Back up** your original `Biofactory.World.dll` and your saves.
4. Replace `Biofactory.World.dll` with the downloaded file and launch the game.

## How to Uninstall / Revert

Restore your backed-up `Biofactory.World.dll` or in Steam right-click **Biofactory Playtest** → *Properties* → *Installed Files* → **Verify integrity of game files**.
