# Retro PS1 Toolkit

This folder contains the reusable PS1-style rendering setup for the project.

## Runtime

- `Runtime/PS1StyleProfile.cs` defines a reusable preset for virtual resolution, color steps, dithering, scanlines, vertex snapping, vertex warping, texture wobble, and fog. Vertex warping supports `Passive` and `CameraMotion` modes.
- `Runtime/PS1StyleController.cs` applies a profile to global shader values. Add it to one scene object and assign a profile.
- `Profiles/PS1_Default_PC.asset` is the full desktop preset.
- `Profiles/PS1_CameraMotion_PC.asset` enables vertex warping only while the active/source camera position or rotation changes.
- `Profiles/PS1_Mobile_Safe.asset` keeps the effect lighter for mobile-style quality targets.

## Rendering

- `Shaders/PS1FullScreen.shader` is used by `Materials/M_PS1FullScreen.mat` and the `Retro PS1 Full Screen` feature on `Assets/Settings/PC_Renderer.asset`.
- `Shaders/PS1LowPoly.shader` is for 3D low-poly materials with point-textured UV quantization, vertex snapping, and simple fog.
- `Shaders/PS1TriplanarLit.shader` is a URP world-space triplanar material for rocks, cliffs, floors, modular meshes, and other geometry where UV stretching is visible. It supports base, normal, MOS, and emission maps, footprint filtering for point/no-mipmap textures at grazing angles, plus local multipliers for the existing global PS1 geometry, texture wobble, and fog controls. Texture wobble is gated by `Enable PS1 Texture Wobble` and defaults to off for stable projection; enable it per material when a stronger PS1 shimmer is wanted. See `Materials/M_PS1TriplanarLit.mat` for a starting material.

## Editor Tools

Use `Tools > Otval > Retro PS1 > Configure Selected Textures` to convert selected texture importers to point-filtered, no-mipmap, uncompressed PS1-style settings.

## Demo

Open `Assets/Scenes/PS1StyleDemo.unity` to inspect the configured camera, global volume, profile controller, and example low-poly objects.
