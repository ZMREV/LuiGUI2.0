# LuiGUI 2.0

A Windows HUD editor by Ardivee, rebuilt and extended by ZMRev. This independent fork includes layer editing, PSD and PNG import, HUD layout files, a local simulator, Lua preview and export tools.

## Run the release

1. Extract the entire release ZIP to a writable folder on Windows with .NET Framework 4.7.2 or later.
2. Run LuiGUI.exe. Import your own PNGs with Ctrl+I or open a PSD from File.
3. Save your layout as a .luihud project. Use Simulate for a local preview and F9 for generated Lua. Only open trusted projects and scripts.
4. Export to a new folder. Test results in your own authorized environment before relying on them.

This release starts with a plain canvas. Generic shapes and locally rendered text replace game artwork. The preview is approximate. Supply your own licensed artwork. The optional native element browser requires a locally supplied NativeWidgets.tsv beside the executable, with tab-separated name, ID and source columns. No stock asset database, game templates, sample HUDs, screenshots, game fonts or game installation files are included. Compatibility identifiers in the editor and its Lua helpers remain.

## Build from source

On Windows, install the .NET 10 SDK and .NET Framework 4.7.2 or newer. Extract Support/Source.zip. From its root, run

    dotnet build LuiGUI/LuiGUI.csproj -c Release

The executable and config appear in LuiGUI/bin/Release/net472. Library binaries are included in LuiGUI/lib. See THIRD-PARTY.txt and Licenses for library details. No game files or network downloads are required to compile the editor.

## Copyright and license

Original LuiGUI copyright © 2019 Ardivee. Original modifications copyright © 2026 ZMRev.
Modified 2026-12-22 and 2026-12-31. See CHANGELOG.md.

You may redistribute and modify this program under the GNU General Public License version 3 or, at your option, any later version. It is provided without warranty, including any implied warranty of merchantability or fitness for a particular purpose. See LICENSE in the source or LICENSE.txt in the release. Third-party components retain their own notices.

[Original project](https://github.com/ardivee/LuiGUI) · [ZMRev fork](https://github.com/ZMREV/LuiGUI2.0)

This unofficial project is independent of Ardivee, Activision and its studios. Trademarks belong to their respective owners. You are responsible for the rights to any content you import.
