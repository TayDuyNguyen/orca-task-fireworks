# Task Fireworks

When an agent switches to the `done` state, Task Fireworks plays an effect over the **Orca Desktop for Windows** window. You can keep typing and clicking while the effect runs.

![Santa on a reindeer crossing 19 colorful fireworks](images/preview.webp)

*The default effect lasts 5.8 seconds. The preview images use a dark background so the colors are easy to see. Inside Orca the effect background is transparent.*

## Install

Requires Orca Desktop 1.4.312 or later on 64-bit Windows with .NET Framework 4.x and WPF. Open PowerShell and run:

```powershell
orca plugin install TayDuyNguyen/orca-task-fireworks
```

Orca lists the permissions and prints a confirmation command. If you agree, run it again with the `--approve` flag Orca provides.

## Choose and preview an effect

1. Open **Settings → Plugins → Task Fireworks → Completion effect**.
2. Pick an effect, or **Random** to let the plugin choose one of six effects each time.
3. Press **Ctrl+D** in Orca to preview it right away.

### Reopen completed chats

Hover over the **🚀 in the status bar** (or click it) to list chats currently in the `done` state, newest first. Each row shows the chat name, workspace and time. For chats that finished before the plugin saw the event, the plugin uses Orca's update time. Click a row to switch to that workspace and tab. Once the right tab is open, that completion is marked as read and removed from the list. If the chat finishes a new turn, the notification appears again. The number next to 🚀 shows how many notifications are unread. Drag a row to the right to dismiss it, or click **Clear all** to dismiss every row shown. Click outside the list or press **Esc** to close it.

| Fireworks and Santa | Fireworks festival |
| --- | --- |
| ![Santa among fireworks](images/festival.png) | ![Layered fireworks](images/fireworks.png) |
| **Santa on a reindeer** | **Confetti rain** |
| ![Reindeer running across with a golden star trail](images/santa.png) | ![Colorful confetti falling](images/confetti.png) |
| **Meteor shower** | **Gentle fireworks** |
| ![Meteors with bright tails](images/meteors.png) | ![Five small fireworks](images/gentle.png) |

## How it works

The plugin uses the `agent:read` permission to receive `agent.status.changed` events and `settings:own` to read your choice. If Orca provides the main agent's outcome, the effect plays only when it is `success`. Duplicate completion reports within the same turn are ignored.

When enabled, the Node.js worker uses the .NET Framework C# compiler on your machine to build a WPF drawing program in a temporary folder. That program runs when an effect plays, follows the Orca window and exits after a few seconds. If Orca is minimized, the effect is skipped.
