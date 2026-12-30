# ViPPet

A location-based virtual pet game for Android, made in Unity 6.

You hatch and raise your own Vippet, look after its needs, and take it outside: real parks and playgrounds near you become quests on a live map. Quests lead to motion-controlled minigames, rewards, and a shared leaderboard. You can also chat with your Vippet, which answers through an AI backend.

<!-- TODO: add a short gameplay GIF or 2–3 screenshots here, e.g. ![Map](docs/map.png) -->

## Features

- **Hatch and customize your pet**: an egg-hatching sequence and character creation with several Vippet variants.
- **Needs and care**: hunger, happiness, sleep, social and hygiene drop over time, and happiness and hygiene keep dropping while the app is closed. You feed, play with and clean your Vippet (scrub to clean).
- **Real-world map**: a Mapbox map follows your GPS position. Nearby parks, playgrounds and sports fields, found with the Mapbox Search API, spawn as quest points.
- **Quests**: needs, money, training and competition quests, with difficulty levels and rewards.
- **Motion-controlled minigames**:
  - **Runner**: tilt the phone to steer.
  - **Mining**: shake the phone to swing the pickaxe.
  - **Karate Chop**: aim with the gyroscope.
- **Leaderboard**: minigame scores are stored in Firebase Firestore.
- **Progression**: XP and levels, streaks, achievements, a shop, inventory and equippable items.
- **AI chat**: talk to your Vippet. Its replies know its current state and can suggest actions, such as opening the quest map.
- **Safety built in**: if a chat conversation turns serious, the app shows a help screen with Swedish support lines (112, Mind, Bris, Friends).
- **Onboarding**: step-by-step tutorials for the home screen and the map.

## Tech stack

| Area | Tools |
|---|---|
| Engine | Unity 6 (6000.3.27f2), Universal Render Pipeline |
| Platform | Android (portrait) |
| Maps and places | Mapbox Maps SDK for Unity, Mapbox Search Box API |
| Backend | Firebase Firestore (leaderboard), Python chat backend (separate repo) |
| Input | Unity Input System, accelerometer, gyroscope, GPS, step counting |
| UI | uGUI and UI Toolkit |
| Animation | 2D Animation, Splines, Timeline |

## Project structure

```
Assets/
├── Scenes/
│   ├── Bootstrap.unity              # entry point, loads persistent managers
│   ├── _Main/                       # Main (home), CharacterCreation, MapBoxScene
│   └── Minigames/                   # Minigame1–3, EndGameScene
└── Scripts/
    ├── VippetSystems/               # needs, levels, emotes, item interaction
    ├── CharacterCreation/           # egg hatching, variant selection
    ├── MapScripts/                  # map camera, POI spawning, quest markers
    ├── Quests/                      # quest data (ScriptableObjects) and manager
    ├── MiniGames/                   # Runner, Mining, Karate Chop
    ├── MotionControllers/           # GPS, gyro, tilt, shake, steps
    ├── ShopAndInventory/            # shop, inventory, items, loadout
    ├── AchievmentsAndStreaks/
    ├── VippetHistory/               # AI chat client and pet history
    ├── Services/                    # Firestore database and leaderboard
    ├── LoadAndSave/                 # save and load
    ├── Tutorial/
    ├── FoundationalSystems/         # audio, scene transitions, app start and close
    └── UI Scripts/
```

## Getting started

### Requirements
- Unity **6000.3.27f2** with the Android Build Support module
- An Android phone with GPS, an accelerometer and a gyroscope. The editor works for most screens, but the map and minigames are made for a real device.

### Setup
API keys and config files are **not included in this repo**. You need to add your own:

1. **Clone the repo** and open the project folder in Unity Hub.
2. **Mapbox**: create a free account at [mapbox.com](https://www.mapbox.com), then in Unity open **Mapbox > Setup** and paste your public access token. This creates `Assets/Resources/Mapbox/MapboxConfiguration.txt`.
3. **Firebase**: create a Firebase project with Firestore enabled, register an Android app with package name `com.DigiParks.Vippet`, and put the downloaded `google-services.json` in `Assets/Resources/`. If you leave this out, the leaderboard won't work.
4. **AI chat (optional)**: the chat needs the separate Python backend. Put its API key in `Assets/Resources/Secrets/vippet_api_key.txt`. If you leave this out, the chat shows an error message and the rest of the game works.
5. **Firebase on Mac or Linux**: the Firebase desktop libraries for Mac and Linux are over GitHub's 100 MB file limit, so they're left out. To run Firebase in the editor there, re-import the Firebase Unity SDK (Firestore) from [Google](https://firebase.google.com/download/unity).
6. Open `Assets/Scenes/Bootstrap.unity` and press Play, or build to Android from **File > Build Profiles**.

## Team

<!-- TODO: names, roles and links -->

| Name | Role |
|---|---|
|  |  |

## Credits

- Map data © [Mapbox](https://www.mapbox.com/about/maps/) © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)
- Third-party assets in `Assets/ThirdPartyAssets/` belong to their respective authors.
<!-- TODO: list asset packs, fonts, music and sound sources -->

## License

<!-- TODO: choose a license. Without one, the code is "all rights reserved", which is fine for a showcase. -->
This project was made for showcase purposes. All rights reserved.
