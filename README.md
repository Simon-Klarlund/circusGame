# Circus and Cigarettes

A first-person co-op travelling circus game for 1 to 4 players, built in Unity.

## Setup

1. Install [Unity Hub](https://unity.com/download) and, through it, the Unity Editor version in `ProjectSettings/ProjectVersion.txt` (6000.6.11f1).
2. Install [Git LFS](https://git-lfs.com) and run `git lfs install` once.
3. Clone this repo, then in Unity Hub choose **Add > Add project from disk** and select this folder.
4. Open `Assets/Scenes/Greybox.unity` and press Play.

## Play together (milestone 1)

One player clicks **Host spil**. The others type the host's IP address (shown at the bottom of
the menu) and click **Join spil**. The game uses UDP port 7777: on the same network it just
works; over the internet use [Tailscale](https://tailscale.com) or forward UDP 7777 on the
host's router. More in [docs/milestone-1.md](docs/milestone-1.md).
