# Checkout at Dawn

Working title for the Unity project in this folder (`indi`).

A 1–4 player online co-op job sim: you run a night hotel for monsters, and your real voice can anger the guests. First-person, low-poly, Windows and Steam Deck.

The full spec is in [`Docs/Indie Steam game design document.pdf`](Docs/Indie%20Steam%20game%20design%20document.pdf).

## Engine

- Installed editor: **Unity 6000.6.0f1** (the design doc asks for Unity 6.3 LTS; 6.3 is not installed on this machine)
- Universal Render Pipeline
- Input System package

Open `C:\Users\User\indi` in Unity Hub with 6000.6.0f1.

## Current milestone

**Playable run** — solo or host/join, 5 nights, cards, shop, events, anger, noise, and voice.

In the editor: **Checkout at Dawn → Generate Hotel**, then open `Assets/_Game/Scenes/Boot.unity` or `Menu.unity` and press Play. Direct hotel play opens the staff-room lobby.

Menu: 1 Solo, 2 Host, 3 Join, 4 Demo nights 1–2, 5 Settings, 6 Quit. A gamepad can move the menu with the D-pad and confirm with A. Solo and host open the walkable staff-room lobby. R or X toggles ready, M or Y tests the mic, I invites when Steam is available, and Enter or A starts the night. A host with other players waits until everyone is ready. Night loop: check guests in, fill requests, avoid each guest’s rule. After dawn, vote a card, shop, then the next night. Paying night 5 rent wins. An early night end, from the solo knockdown limit or a team wipe, still charges that night’s rent and pays no room fees. If the wallet covers the rent, the run continues the same way: cards, shop, and the next night, or a win when that paid night is the last night. If the wallet cannot cover the rent, the run is lost. An early end does not award night stars. Settings cover video, audio, mic calibration, rebindable keys, accessibility, and language. English is the language in this build. All player-facing strings go through the localization table.

Proximity voice uses Steam voice when Steam is running, and the microphone otherwise. Saves stay in local JSON and also write to Steam Cloud when Steam is available.

The design doc’s 4-client Steam test with 150 ms latency and 2% loss needs two or more PCs and real Steam accounts.

## Rules from the design doc

- Build the hotel from the coordinate table with an editor script. Do not hand-edit scene files.
- Keep gameplay numbers in config / ScriptableObjects, not in code.
- Keep rules (anger, economy, requests, noise) in plain C# with EditMode tests.
- Build milestones in order. Do not start the next until its test passes.
