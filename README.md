# Circus and Cigarettes

A first-person co-op travelling circus game for 1 to 4 players, built in Unity.

## Setup

1. Install [Unity Hub](https://unity.com/download) and, through it, the Unity Editor version in `ProjectSettings/ProjectVersion.txt` (6000.6.11f1).
2. Install [Git LFS](https://git-lfs.com) and run `git lfs install` once.
3. Clone this repo, then in Unity Hub choose **Add > Add project from disk** and select this folder.
4. Open `Assets/Scenes/Greybox.unity` and press Play.

## Unity MCP (optional, for AI agents)

The project includes [MCP for Unity](https://github.com/CoplayDev/unity-mcp) (`com.coplaydev.unity-mcp`,
pinned to v10.3.0), so Claude Code and other MCP clients can read the console, inspect scenes and run
Editor actions in the open project.

1. Install Python 3.10+ and [uv](https://docs.astral.sh/uv/getting-started/installation/).
2. Open the project in Unity. The setup wizard opens; otherwise use **Window > MCP for Unity** and start
   the server (HTTP on `localhost:8080`).
3. Start Claude Code in the repo folder. It picks up `.mcp.json` (server `unityMCP`); approve it once.

It only works with the Editor open on the same machine.

## Play together (milestone 1)

One player clicks **Host spil**. The others type the host's IP address (shown at the bottom of
the menu) and click **Join spil**. The game uses UDP port 7777: on the same network it just
works; over the internet use [Tailscale](https://tailscale.com) or forward UDP 7777 on the
host's router. More in [docs/milestone-1.md](docs/milestone-1.md).
