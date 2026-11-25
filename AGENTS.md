# AGENTS.md

## Scope & Priority
- Current target: Criterion SA checklist (playable beta >= 5 min non-looping, events, behaviors, actions, collisions, score, lives/attempts).
- Ignore out-of-scope GDD extras until SA gameplay works end-to-end.
- Keep responses brief, technical, and low-token.

## Unity 2D & C# Rules
- Use clear, modular C# classes under `Assets/Scripts/`.
- Prefer `SerializeField` over `public` fields for Inspector tuning.
- Guard external references and `GetComponent` calls against null.
- Keep physics (`Rigidbody2D` velocity/forces/raycasts) in `FixedUpdate` and input/UI triggers in `Update`.
- Use C# events (`event Action` / `UnityEvent`) to decouple score, lives, and game-over/win states from UI.
- Avoid `FindObjectOfType` inside `Update` or `FixedUpdate`.

## Token Economy & Workflow
- Work on one small feature per prompt.
- Reference exact files with `@path/to/file.cs` instead of pasting large code blocks.
- Do not generate long prose or tutorials unless asked.