# DSP Mecha Swapper

A BepInEx plugin for **Dyson Sphere Program** that allows you to customize your mecha's color.

![Version](https://img.shields.io/badge/version-2.0.0-blue)
![Game Version](https://img.shields.io/badge/DSP-Compatible-green)
![BepInEx](https://img.shields.io/badge/BepInEx-5.4.17+-orange)

## Features

- Change your mecha's color in real-time
- Easy color customization via source code
- Automatically applies color on game load
- Persistent color through game sessions

## Requirements

- [Dyson Sphere Program](https://store.steampowered.com/app/1366540/Dyson_Sphere_Program/)
- [BepInEx 5.4.17+](https://github.com/BepInEx/BepInEx/releases)

## Installation

1. Install BepInEx if you haven't already:
   - Download BepInEx from the [releases page](https://github.com/BepInEx/BepInEx/releases)
   - Extract the files into your Dyson Sphere Program game directory
   - Run the game once to generate BepInEx folders

2. Download the latest release of DSP Mecha Swapper from the [Releases](../../releases) page

3. Extract \`DSP.MechaSwapper.dll\` into \`BepInEx/plugins/\` folder

4. Launch the game!

## Customizing Colors

To change the mecha color, you'll need to modify the source code and rebuild:

1. Open \`src/MechaSwapperPlugin.cs\`
2. Find line 27 with the color definition:
   \`\`\`csharp
   private static readonly Color CUSTOM_MECHA_COLOR = new Color(0.2f, 0.8f, 1.0f); // Cyan-blue
   \`\`\`
3. Change the RGB values (range: 0.0 to 1.0):
   - **Cyan-blue**: \`new Color(0.2f, 0.8f, 1.0f)\`
   - **Pink-red**: \`new Color(1.0f, 0.3f, 0.5f)\`
   - **Gold**: \`new Color(1.0f, 0.84f, 0.0f)\`
   - **Purple**: \`new Color(0.6f, 0.2f, 1.0f)\`
   - **Green**: \`new Color(0.2f, 1.0f, 0.3f)\`

4. Rebuild the plugin (see Building from Source below)

## Building from Source

### Prerequisites
- Mono (Linux/Mac) or .NET Framework SDK (Windows)
- Git

### Build Steps

\`\`\`bash
# Clone the repository
git clone <your-repo-url>
cd DSP.MechaSwapper

# Build using xbuild (Mono) or msbuild (Windows)
xbuild DSP.MechaSwapper.csproj /p:Configuration=Release
# OR on Windows:
msbuild DSP.MechaSwapper.csproj /p:Configuration=Release

# The compiled DLL will be in bin/Release/DSP.MechaSwapper.dll
\`\`\`

## How It Works

The plugin uses Harmony to patch into the game's rendering system:

1. **Mecha.Init**: Patches the mecha initialization to inspect the mecha structure
2. **Player.animator**: Accesses renderers through the player's animator component
3. **Material Modification**: Finds materials starting with "icarus" and applies custom colors
4. **MechaArmorModel.RefreshMaterialParametersStatic**: Maintains the custom color when the game updates materials

## Troubleshooting

### Plugin not loading
- Check \`BepInEx/LogOutput.log\` for errors
- Ensure BepInEx is properly installed
- Verify the DLL is in the correct \`BepInEx/plugins/\` folder

### Color not changing
- Make sure you see \`[MechaSwapper] VERSION 2.0.0-CONTINUOUS-UPDATE LOADING\` in the logs
- Look for \`SUCCESS: Applied color to X material properties!\` messages
- If you don't see success messages, the plugin may need an update for your game version

### Game crashes
- Remove the plugin and verify the game works without it
- Check for conflicts with other mods
- Report the issue with your log file

## Logs

The plugin outputs detailed logs to \`BepInEx/LogOutput.log\`. You can check this file for:
- Plugin initialization status
- Materials being modified
- Success/failure messages
- Any errors encountered

## Credits

- Inspired by [dsp-icarus-skins](https://github.com/GreyHak/dsp-icarus-skins) by GreyHak
- Built with [BepInEx](https://github.com/BepInEx/BepInEx)
- Uses [Harmony](https://github.com/pardeike/Harmony) for runtime patching

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Disclaimer

This is an unofficial mod and is not affiliated with or endorsed by Youthcat Studio or Gamera Game.

---

**Dyson Sphere Program** is developed by Youthcat Studio and published by Gamera Game.
