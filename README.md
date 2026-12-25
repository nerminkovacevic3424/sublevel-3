# SUBLEVEL 3

First-person survival horror game. Unity 6000.7.1f1, URP.

## Open the project
1. Install Git with Git LFS, and Unity 6000.7.1f1 through Unity Hub.
2. `git clone` this repository. The big files come through Git LFS.
3. In Unity Hub choose Add, then the folder `Horror/My project`. The first start takes a while: Unity builds its `Library` folder again.

## Make the game
- In Unity run `HorrorGame.EditorTools.ReleaseBuilder.Build`; the game lands in `Builds/Release`.
- `python Installer/make.py` makes the installer and the zip. It expects the project in `D:\HorrorShooter`.

## Folders
- `Horror/My project` - the game
- `Docs` - a guide for each phase, and the full story
- `Tools` - scripts that made models, paintings, sounds and voices (Blender 5.2.6 and the voice programs are not included)
- `Installer` - installer script
- `MixamoDownloads` - original model downloads
- `Redesign` - the separate "SUBLEVEL 3 GPT" edition

Keep this repository private: some models may be used in a game but not passed on as separate files.
Company name `DefaultCompany` and product name `Sublevel 3` must stay the same, or old saves are lost.
