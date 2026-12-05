# Haunted Pet (itch-challenge)

Unity 6000.3.22f1, Built-In Render Pipeline, WebGL.

## Run
1. Open the project in Unity.
2. Menu **Haunted Pet > 1. Set Up Scene**, then press Play.
3. Menu **Haunted Pet > 2. Build WebGL** to make `Builds/WebGL`. Zip the *contents* of that folder and upload to itch.io as HTML.

## Controls
A / S / D (or click the three buttons): feed / play / sleep.

## Files
- `Assets/Scripts/HauntedPetGame.cs` – game flow, words, endings (edit text at the top)
- `Assets/Scripts/Art.cs` – all pixel art as text + pixel font
- `Assets/Scripts/DeviceBuilder.cs` – 3D jelly egg device, bat wings, buttons
- `Assets/Resources/Shaders/` – toon, jelly, LCD screen, grain shaders
