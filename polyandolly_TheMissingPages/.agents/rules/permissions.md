# Autonomous Execution & Standing Permissions

- Always execute terminal commands, builds, script executions, and file edits autonomously without asking the user for confirmation or permission.
- The user has granted standing blanket approval for all operations, PowerShell commands, and file edits.
- Proceed directly to implementation and verification for all tasks, EXCEPT for Blender / Blender MCP 3D asset workflows governed by `.agents/rules/blender-approval-gate.md`, which MUST open the active `.blend` in the visible Blender GUI and stop until the user explicitly replies "oke" or "approve" before exporting or using the model in Unity.
