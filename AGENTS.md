# Project: Jet combat game
- Unity 6.3 LTS, URP, C#, new Input System, Cinemachine
- 1 unit = 1 metre. Aircraft forward = +Z, up = +Y
- Flight uses Rigidbody forces in FixedUpdate (arcade-sim, not full simulation)
- Jet and weapon stats live in ScriptableObjects, never hard-coded
- Folders: Assets/_Game/{Scripts,Prefabs,Models,Data,Scenes,UI,Audio,VFX}
- One responsibility per script. Player and AI share the same flight and weapon code
- Do only the task asked. Do not rewrite working systems without asking
- After changes, check the Unity console and fix all errors
- End each task by telling me how to test it