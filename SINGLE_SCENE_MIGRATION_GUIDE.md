# Castle Crafters - Single Scene Migration Guide

## Overview

This guide will help you convert Castle Crafters from a multi-scene architecture to a single scene architecture using GameObjects that activate/deactivate based on game state.

## Benefits of Single Scene Approach

✅ **Seamless Transitions** - No loading screens between puzzle and castle modes  
✅ **Persistent State** - Game state, UI, and managers remain loaded  
✅ **Better Performance** - No scene loading overhead  
✅ **Easier Development** - Everything visible in one scene hierarchy  
✅ **Shared Resources** - Materials earned in puzzles immediately available for building  

## Architecture Overview

```
SampleScene (Main Scene)
├── Core Systems (Always Active)
│   ├── GameManager
│   ├── GameAreaManager ← NEW
│   ├── UIManager
│   ├── EventBus
│   └── AudioManager
├── UI Canvas (Always Active)
│   ├── Main Menu Screen
│   ├── Puzzle HUD Screen
│   ├── Castle Building Screen
│   └── Popups
├── Game Areas (Activate/Deactivate as needed)
│   ├── MainMenu Area (Active in MainMenu state)
│   ├── Puzzle Game Area (Active in Playing state)
│   │   ├── PuzzleManager
│   │   ├── PuzzleBoard
│   │   ├── PuzzleInput
│   │   └── TokenInventory
│   └── Castle Building Area (Active in Building state)
│       ├── CastleManager
│       ├── Building Grid
│       └── Castle Components
```

## Step-by-Step Migration Process

### Step 1: Use the Scene Merge Wizard

1. **Open Unity Editor**
2. **Go to**: `Castle Crafters → Scene Merge Wizard`
3. **Click**: "Step 1: Prepare Main Scene"
   - This will create GameAreaManager and proper hierarchy
   - Creates backup of your scene
4. **Click**: "Step 2: Show Manual Merge Guide"
   - Follow the detailed instructions
5. **Click**: "Step 3: Finalize Setup"
   - Adds helper components and validates setup

### Step 2: Manual Component Migration

The wizard will guide you through this, but here's the detail:

#### Open Both Scenes
```
File → Open Scene Additive → Select PuzzleScene.unity
```

#### Copy Components (NOT GameObjects)
From PuzzleScene → To SampleScene "Puzzle Game Area":

**✅ Copy These:**
- `Puzzle Manager` component
- `Puzzle Board` component  
- `Puzzle Input` component
- `Token Inventory` component
- `Selection Indicator` GameObject (as child of Puzzle Input)

**❌ Don't Copy These:**
- `Game Manager` (already exists in main scene)
- `Event Bus` (already exists in main scene)
- `Main Camera` (use the one in main scene)
- `UI` GameObjects (use main scene UI)

#### Verify References
- PuzzleManager → PuzzleBoard reference
- PuzzleManager → PuzzleInput reference  
- PuzzleInput → Selection Indicator reference
- All prefab references intact

### Step 3: Test the Setup

#### Debug Controls (Enabled in GameAreaManager)
- **Press 1** - Switch to Main Menu
- **Press 2** - Switch to Puzzle Mode
- **Press 3** - Switch to Castle Building

#### What to Verify
- ✅ Game areas activate/deactivate correctly
- ✅ UI screens transition properly
- ✅ Puzzle mechanics work in new setup
- ✅ No console errors
- ✅ Performance is smooth

### Step 4: Update Game Flow

Your existing game flow should work mostly unchanged:

```csharp
// This still works - GameAreaManager listens to these events
EventBus.Instance?.Publish(new GameStateChangedEvent(GameState.MainMenu, GameState.Playing));
```

The GameAreaManager automatically handles:
- Activating puzzle area when state = Playing
- Activating castle area when state = Building  
- Keeping UI and core systems always active

## New Components Added

### GameAreaManager
- **Purpose**: Manages GameObject activation based on game state
- **Location**: Core/Managers/GameAreaManager.cs
- **Features**: 
  - Automatic area switching
  - Debug keyboard shortcuts
  - Reference validation
  - Event-driven architecture

### SceneMergeHelper  
- **Purpose**: Helps setup puzzle component references
- **Location**: Core/SceneMergeHelper.cs
- **Features**:
  - Auto-reference setup
  - Component validation
  - Area initialization

### Scene Merge Wizard
- **Purpose**: Automates the migration process
- **Location**: Editor/SceneMergeWizard.cs
- **Access**: `Castle Crafters → Scene Merge Wizard`

## Technical Details

### Game State Flow
```
GameManager.ChangeState() 
  ↓
EventBus publishes GameStateChangedEvent
  ↓  
GameAreaManager.OnGameStateChanged()
  ↓
Activates appropriate game area
  ↓
UI screens update automatically
```

### Memory Management
- **Persistent**: Core systems, UI, shared resources
- **Activated/Deactivated**: Game-specific components
- **Performance**: Minimal overhead from inactive GameObjects

## Troubleshooting

### Common Issues

**🔍 "Puzzle doesn't work after migration"**
- Check PuzzleManager references to PuzzleBoard/PuzzleInput
- Verify puzzle components are in "Puzzle Game Area"
- Make sure Selection Indicator is child of Puzzle Input

**🔍 "UI doesn't update properly"**  
- Ensure UI Canvas is assigned in GameAreaManager
- Check that UI screens are not inside game areas
- Verify EventBus subscriptions are working

**🔍 "Transitions don't work"**
- Check GameAreaManager area references
- Verify game areas are children of GameAreaManager
- Test debug keys (1/2/3) to isolate issues

**🔍 "Performance problems"**
- Disable expensive components in inactive areas
- Use object pooling for frequently created objects
- Profile with Unity Profiler to identify bottlenecks

### Debug Tools

**Console Logging**
```csharp
// Enable debug mode in GameAreaManager inspector
debugMode = true;
logTransitions = true;
```

**Visual Debugging**
- Scene view shows active/inactive GameObjects
- Hierarchy highlights active areas
- Console logs all state transitions

## Benefits Realized

After migration, you'll have:

🚀 **Instant Transitions** - No loading between puzzle ↔ castle modes  
🔄 **Persistent Progress** - Resources, UI state, and game progress preserved  
🎮 **Better UX** - Smooth, responsive gameplay experience  
🛠️ **Easier Development** - Single scene to manage and debug  
📱 **Mobile Optimized** - No memory spikes from scene loading  

## Next Steps

1. **Test thoroughly** in all game modes
2. **Verify on target platforms** (mobile, etc.)
3. **Consider removing** PuzzleScene.unity once stable
4. **Update build settings** if needed
5. **Document any game-specific changes** for your team

## Support

If you encounter issues:
1. Check the Unity Console for error messages
2. Use the Scene Merge Wizard's validation tools
3. Review this guide's troubleshooting section
4. Test with a fresh copy of your backup scene

---

**Happy Coding! 🏰🧩** 