# Interaction Outline Design

## Goal

Highlight the interactable object currently targeted by the player with a high-quality outline that works across low-poly, hard-normal, scaled, and multi-renderer models.

## Approach

Use a URP screen-space morphological outline rather than a mesh-normal hull. Highlighted renderers are drawn into a mask texture, then a fullscreen pass dilates/edge-detects the mask and composites an animated outline over the camera color target.

This avoids geometry-normal artifacts and keeps thickness consistent in screen space.

## Runtime Components

- `InteractionOutlineTarget`: scene component placed on an interactable object. It collects child renderers and stores color, width, fade, and pulse settings.
- `InteractionOutlineController`: static runtime state used by the renderer feature. It tracks the active target, fade intensity, pulse, and active renderers.
- `InteractionOutlineRendererFeature`: URP renderer feature with a mask pass and composite pass.
- `PlayerInteractor`: switches the active outline target when the current `IInteractionTarget` changes.

## Rendering

The mask pass renders only active target renderers with an override mask material. The composite pass samples the mask in screen space, checks neighboring texels within the configured width, and draws color where neighbors contain the mask but the current pixel does not.

The outline respects visibility because the mask is generated using the camera depth test. The first version does not render through walls.

## Animation

Fade-in/fade-out are controlled by target settings and computed in `InteractionOutlineController`. Pulse is optional and modulates intensity in the composite pass.
