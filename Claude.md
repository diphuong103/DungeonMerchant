# Project Context: 2D Top-Down RPG (Unity)

## Skill Routing Rule
- For ANY game-development, C# scripting, or Unity Editor task, load the `router` skill first and follow the specialized skill it points to (such as `unity-tilemap-2d`, `unity-scriptableobjects`, `rpg`, `save-systems`, `unity-physics`, or `unity-animation`).

## 2D Top-Down Architecture & Physics Rules
- **Movement & Physics**: Always use `Rigidbody2D` with `Gravity Scale = 0` and `Freeze Rotation Z = true`. Move characters via `rb.MovePosition` or `rb.linearVelocity` inside `FixedUpdate()`, while reading inputs in `Update()`.
- **Depth & Sorting (Y-Sort)**: Configure Sprite Renderers to sort by Y-axis (`Transparency Sort Mode = Custom Axis`, `Y = 1`) or dynamic Y-sorting scripts so characters seamlessly walk in front of and behind trees, walls, and NPCs.
- **2D Colliders**: Use `TilemapCollider2D` merged with `CompositeCollider2D` for world boundaries and obstacles to prevent characters from snagging on tile seams.
- **Animations**: Use `Animator` with 2D Blend Trees (`MoveX`, `MoveY`, `LastMoveX`, `LastMoveY`) to handle 4-directional or 8-directional idle, walk, and attack states cleanly.

## RPG Data & Code Conventions
- **Data-Driven Design**: Store Items, Equipment, Weapons, Quests, Stats, and Dialogue trees in `ScriptableObjects` rather than hardcoding values in MonoBehaviours.
- **Decoupled Systems**: Use C# events or ScriptableObject Event Channels for UI updates (HP bars, Inventory slots, Quest logs) so gameplay logic stays independent of UI code.
- **Input**: Use Unity's New Input System (`InputAction`) rather than legacy `Input.GetAxis`.
- **Unity Safety**: Never modify `.meta` files manually. Prefer `[SerializeField] private` over `public` fields for Inspector exposure.
