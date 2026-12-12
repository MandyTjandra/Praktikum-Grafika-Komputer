# Aether Wing — Credits, Asset Sources & Licenses

## 1. Group Members & Contributions
*(Verify member list and fill in specific role/contribution split before submission — max 3 members)*

| Member | NRP / ID | Role / Responsibilities |
|---|---|---|
| Mandy Alphafyn Imanuel Tjandra | 5025241173 | *(Fill in specific contribution, e.g. Gameplay / Combat / World Setup / Optimization)* |
| Muhammad Nawfal Alfanni Darussalam | 5025241185 | *(Confirm if same group & fill in specific contribution)* |
| *(Optional Member 3)* | *(NRP)* | *(Optional — remove row if 2 members)* |

---

## 2. Custom Group-Created Assets (Procedural 3D, PBR, Shaders, Audio)

| Asset / Folder | Type | Details / Generator | Created By |
|---|---|---|---|
| `Assets/Assets/Missile_SciFi.glb` | Custom 3D Model | glTF 2.0 (`generator: "Grafkom Missile Generator"`) | Group |
| `Assets/Assets/World/Planet_GasGiant.glb`, `Planet_Ring.glb`, `Planet_Terrestrial.glb`, `Planet_Volcanic.glb` | Custom 3D Planet Models | glTF 2.0 (`generator: "Grafkom SpaceWorld Generator"`) | Group |
| `Assets/Assets/World/Asteroid_Rocky.glb`, `Asteroid_Cratered.glb`, `Asteroid_Crystal.glb` | Custom 3D Asteroid Models | glTF 2.0 (`generator: "Grafkom SpaceWorld Generator"`) | Group |
| `Assets/Assets/World/Space_Gate.glb`, `Space_Station_Hub.glb`, `Space_Debris_Hull.glb` | Custom 3D Sci-Fi Structure & Debris Models | glTF 2.0 (`generator: "Grafkom SpaceWorld Generator"`) | Group |
| `Assets/Textures/PBR/*` (`Tex_Titanium_*`, `Tex_Basalt_*`, `Tex_Crystal_*`, `Tex_Beacon_*`) | Procedural PBR Texture Maps (Albedo, Normal, MetallicSmoothness, Emission) | C# Procedural Texture Generator (`MilestoneProgressSetup.cs`) | Group |
| `Assets/Shaders/SG_CrystalPulse.shadergraph` | URP Lit Shader Graph (Emission Pulse + Fresnel Rim) | Unity Shader Graph (`17.3.0`) | Group |
| `Assets/Shaders/SG_EnergyBarrier.shadergraph` | URP Unlit Transparent Shader Graph (Animated Scanlines + Dissolve + Fresnel) | Unity Shader Graph (`17.3.0`) | Group |
| `Assets/Shaders/URP_PlanetAtmosphere.shader` | Custom URP HLSL Atmosphere Rim Shader | Shader `Grafkom/URP/PlanetAtmosphere` | Group |
| `Assets/Shaders/URP_WarpPortal.shader` | Custom URP HLSL Animated Spiral Portal Shader | Shader `Grafkom/URP/WarpPortal` | Group |
| `Assets/Sounds/SFX/*.wav` (21 stereo SFX clips, 44.1 kHz 16-bit PCM) | Procedural Stereo Sci-Fi Sound Effects | C# Procedural Synth (`MajesticAudioSynth.cs` & `SpaceAudioSetup.cs`) | Group |
| `Assets/Assets/Bullet.png`, `Assets/Assets/World/Particle_StarDust.png` | 2D Projectile & Particle Textures (`79×99`, `64×64`) | Project Textures (plus procedural soft-glow runtime texture) | Group |

---

## 3. External Assets & Licenses

| Asset File | Description | Source | License |
|---|---|---|---|
| `Assets/Assets/Ship_Enemy_Interceptor.glb` | *Striker* — Fast Enemy Interceptor 3D Model | [Quaternius — Ultimate Spaceships Pack](https://quaternius.com/packs/ultimatespaceships.html) (via [quaternius-showcase](https://github.com/trebeljahr/quaternius-showcase)) | **CC0 1.0 (Public Domain)** |
| `Assets/Assets/Ship_Enemy_Heavy.glb` | *Executioner* — Heavy Enemy Gunship / Boss 3D Model | [Quaternius — Ultimate Spaceships Pack](https://quaternius.com/packs/ultimatespaceships.html) (via [quaternius-showcase](https://github.com/trebeljahr/quaternius-showcase)) | **CC0 1.0 (Public Domain)** |
| `Assets/Assets/Ship_Player.glb` | *Star Sparrow Modular Spaceship* — Player Starfighter | [Ebal Studios on Sketchfab](https://sketchfab.com/3d-models/star-sparrow-modular-spaceship-28806b168f8043bbb5c1c922f98452c9) | **[Sketchfab Standard License](https://sketchfab.com/licenses)** |
| `Assets/Assets/Ship_Enemy.glb` | *Death Row Spaceship* — Standard Enemy Fighter | [blacknibow on Sketchfab](https://sketchfab.com/3d-models/death-row-spaceship-712057c4562d413594beb723f6ec6dd6) | **[CC-BY-4.0](http://creativecommons.org/licenses/by/4.0/)** |
| `Assets/Assets/World/Skybox_DeepSpaceNebula.png` | Deep Space Nebula Panoramic Skybox (`4096×2048`) | *(Add source URL or mark Custom Generated)* | *(Add license)* |
| `Assets/Sounds/BGM.mp3` | Background Music (ID3 tag: `LAME in FL Studio 2024`, `2026`) | *(Confirm if original group composition or add source URL)* | *(Add license / Original)* |
| `Assets/Sounds/Laser.wav`, `Assets/Sounds/Die.wav` | Base Laser & Explosion SFX | *(Add source URL, e.g., Freesound / Pixabay / OpenGameArt, or mark Custom)* | *(Add license)* |

---

## 4. Unity Packages Used
- **Unity Editor** `6000.3.14f1`
- **Universal Render Pipeline (URP)** `17.3.0` (`com.unity.render-pipelines.universal`)
- **Shader Graph** `17.3.0` (`com.unity.shadergraph`)
- **Input System** `1.19.0` (`com.unity.inputsystem`)
- **glTFast** `6.21.0` (`com.unity.cloud.gltfast`)
- **Unity UI (uGUI)** `2.0.0` (`com.unity.ugui`)
