# Final Project — Aether Wing (Unity 3D Space Combat & Orbital Hangar)

Proyek akhir mata kuliah **Praktikum Grafika Komputer** (**Grafika Komputer B**) di **Departemen Teknik Informatika, Fakultas Teknologi Elektro dan Informatika Cerdas, Institut Teknologi Sepuluh Nopember (ITS)**.

* **Build Game (Google Drive)**: [Download Executable Build](https://drive.google.com/drive/folders/15HSQLxL2aw1-IZRu9XgMwnRdm7FoRneR?usp=sharing)

---

## Daftar Isi

1. [Identitas & Pembagian Kontribusi Anggota](#1-identitas--pembagian-kontribusi-anggota)
2. [Konsep dan Tema](#2-konsep-dan-tema)
3. [Petunjuk Kontrol](#3-petunjuk-kontrol)
4. [Versi Unity & Cara Menjalankan Proyek](#4-versi-unity--cara-menjalankan-proyek)
5. [Penjelasan Lighting, Material, Shader, VFX, dan Interaksi](#5-penjelasan-lighting-material-shader-vfx-dan-interaksi)
6. [Perbandingan Performa Sebelum–Sesudah Optimasi](#6-perbandingan-performa-sebelumsesudah-optimasi)
7. [Sumber dan Lisensi Aset](#7-sumber-dan-lisensi-aset)

---

## 1. Identitas & Pembagian Kontribusi Anggota

> *(Catatan: Lengkapi/konfirmasi pembagian peran spesifik tiap anggota sesuai pengerjaan kelompok sebelum pengumpulan akhir.)*

| Anggota | NRP | Kelas | Pembagian Kontribusi |
|---|---|---|---|
| **Mandy Alphafyn Imanuel Tjandra** | `5025241173` | B | *(Isi peran spesifik, mis. Gameplay & Combat Systems, World Setup, Optimization / Integration)* |
| **Muhammad Nawfal Alfanni Darussalam** | `5025241185` | B | *(Konfirmasi keanggotaan kelompok & isi peran spesifik, mis. 3D Assets, Hangar Layout, Lighting & Shader)* |
| *(Anggota 3 — opsional)* | *(NRP)* | *(Kelas)* | *(Hapus baris ini jika kelompok berjumlah 2 orang)* |

---

## 2. Konsep dan Tema

**Aether Wing** adalah proyek grafika komputer interaktif berbasis **Unity Universal Render Pipeline (URP)** yang menggabungkan dua mode pengalaman 3D bertema fiksi ilmiah luar angkasa (*sci-fi space combat & orbital base exploration*):

1. **Mode Pertempuran Udara/Luar Angkasa (*Arcade 3D Dogfight* — `SampleScene.unity`)**  
   Pemain mengemudikan starfighter (*Star Sparrow*) di sektor orbit (**Sector 09**) untuk mempertahankan pangkalan dari gelombang pesawat musuh dengan AI dogfight bergaya *Ace Combat* (*FlankToRear*, *AttackRun*, *ExtendAndLoop*, serta *anti-clump separation*). Terdapat 3 arketipe musuh yang skalanya meningkat berdasarkan skor:
   - **Fighter** (`EnemyShip.prefab`)
   - **Interceptor** (`EnemyShip_Interceptor.prefab`, lincah)
   - **Heavy Gunship** (`EnemyShip_Heavy.prefab`, *elite/boss* dengan HP `260` dan skor `350`)

   Arena pertempuran dibatasi oleh `ArenaBoundary` (`mapRadius = 320 m`, `hardKillRadius = 400 m`, `graceTime = 12 s`) dan dikelilingi sabuk asteroid prosedural (`85` objek pada radius `95–290 m`), *Space Station Hub*, *Space Gate* dengan portal warp beranimasi, serta 3 planet ber-atmosfer (*Gas Giant* bercincin, *Terrestrial*, dan *Volcanic*).

2. **Mode Eksplorasi Pangkalan (*Orbital Hangar Showcase* — `OrbitalHangar.unity` & `OrbitalHangar_Night.unity`)**  
   Pemain berjalan secara *First-Person* di dalam hanggar pangkalan orbit yang menampung kristal energi utama (**Aether Energy Crystal**) dan pesawat tempur yang terparkir. Mode ini dirancang khusus untuk mendemonstrasikan pencahayaan Day vs *Night Eclipse*, baked/mixed GI, material PBR, *Shader Graph*, interaksi objek real-time, serta sudut kamera showcase dengan kontrol *Post-Processing* langsung.

3. **Menu Utama (`MainMenu.unity`)**  
   Dibangun menggunakan **Unity UI Toolkit** (`MainMenu.uxml` / `MainMenu.uss`) dengan latar showcase 3D pesawat yang berotasi lembut, rekor skor/wave tertinggi, menu **Settings** (Master/BGM/SFX Volume, Mouse Sensitivity, Invert Pitch), serta akses langsung ke **Start (Combat)**, **Hangar (Day)**, dan **Hangar (Night)**.

---

## 3. Petunjuk Kontrol

### A. Mode Penerbangan / Space Combat (`SampleScene.unity`)

| Input | Aksi |
|---|---|
| `W` / `S` | Pitch (hidung pesawat turun / naik; mendukung *Invert Pitch* di Settings) |
| `A` / `D` | Roll / Bank kiri dan kanan (dilengkapi *bank-turn assist*) |
| `Q` / `E` | Yaw (belok ekor kiri / kanan) |
| `Left Shift` | **Afterburner Boost** (kecepatan tinggi `26 u/s`, menguras energi afterburner; overheat jika habis hingga terisi min. `22%`) |
| `Left Ctrl` / `Right Ctrl` | **Airbrake** (perlambatan ke `4.5 u/s`) |
| `Right Mouse Button` *(Hold)* | **Aim Precision** (menurunkan kecepatan & sensitivitas, zoom FOV ke `44°`, memperlebar sudut & mempercepat lock-on missile) |
| `Left Mouse Button` | Menembakkan senjata aktif |
| `1` / `2` | Ganti senjata (`1`: **Laser** `30` peluru, `2`: **Homing Missile** `4` misil dengan *timed lock-on*) |
| `R` | Reload manual senjata aktif |
| `V` | Ganti mode kamera (`Third-Person` ↔ `Crosshair View` / Nose Cam) |
| `C` *(Hold)* + `Mouse` | **Free Look** kamera bebas (pada mode *Third-Person*) |
| `B` | Toggle **Post-Processing ON/OFF** secara real-time |
| `Esc` / `P` | Pause Menu (Resume, Camera Mode/Reset, Post-Processing, Settings, Controls, Main Menu) |

### B. Mode Eksplorasi Hangar (`OrbitalHangar.unity` & `OrbitalHangar_Night.unity`)

| Input | Aksi |
|---|---|
| `W` / `A` / `S` / `D` | Berjalan (*Walk*, `5.5 u/s`) |
| `Left Shift` | Berlari (*Sprint*, `9.0 u/s`) |
| `Space` | Melompat (*Jump*) |
| `Mouse` | Mengarahkan pandangan (*First-Person Look*) |
| `F` | **Interaksi** dengan objek terdekat dalam jarak `4 m` (Floodlights, Blast Door, Aether Crystal, atau Starfighter untuk langsung meluncurkan misi combat) |
| `V` | Berpindah sudut kamera **Showcase** (`First-Person` → `Hangar Wide` → `Crystal Close-Up` + Depth of Field → `Sector Overview`) |
| `B` | Toggle **Post-Processing ON/OFF** dari sudut kamera yang sama untuk perbandingan visual |
| `Esc` / `P` | Pause Menu (termasuk tombol pindah *Day ↔ Night Hangar*) |

---

## 4. Versi Unity & Cara Menjalankan Proyek

### Spesifikasi Lingkungan
- **Unity Editor**: **`6000.3.14f1`** (Unity 6)
- **Render Pipeline**: **Universal Render Pipeline (URP) `17.3.0`**
- **Package Utama (`Packages/manifest.json`)**:
  - `com.unity.render-pipelines.universal` (`17.3.0`)
  - `com.unity.shadergraph` (`17.3.0`)
  - `com.unity.inputsystem` (`1.19.0`)
  - `com.unity.cloud.gltfast` (`6.21.0`)
  - `com.unity.ugui` (`2.0.0`)

### Cara Menjalankan Proyek

#### Opsi 1: Menjalankan Build Game Langsung (Tanpa Unity Editor)
1. Unduh hasil build game melalui tautan Google Drive: **[Download Build Game (Google Drive)](https://drive.google.com/drive/folders/15HSQLxL2aw1-IZRu9XgMwnRdm7FoRneR?usp=sharing)**.
2. Ekstrak arsip (jika berbentuk `.zip`/`.rar`) dan jalankan file executable utama di dalamnya.

#### Opsi 2: Membuka & Menjalankan dari Unity Editor
1. Pastikan **Unity Hub** dan Unity Editor versi **`6000.3.14f1`** sudah terpasang.
2. Clone repositori ini, lalu pada Unity Hub pilih **Add** → **Add project from disk** dan arahkan ke folder `FINAL PROJECT`.
3. Buka proyek; Unity akan men-generate ulang folder `Library/` secara otomatis berdasarkan `Assets/`, `Packages/`, dan `ProjectSettings/` (proses import awal *glTFast* dan kompilasi shader membutuhkan beberapa saat).
4. Buka scene awal **`Assets/Scenes/MainMenu.unity`** melalui Project window.
5. Tekan tombol **Play** di Unity Editor untuk masuk ke Main Menu, lalu pilih **START** (Combat), **HANGAR** (Day), atau **HANGAR NIGHT**.

### Urutan Build Settings
Scene yang terdaftar di `ProjectSettings/EditorBuildSettings.asset`:
1. `Assets/Scenes/MainMenu.unity`
2. `Assets/Scenes/SampleScene.unity`
3. `Assets/Scenes/OrbitalHangar.unity`
4. `Assets/Scenes/OrbitalHangar_Night.unity`

---

## 5. Penjelasan Lighting, Material, Shader, VFX, dan Interaksi

### A. Lighting & Post-Processing
Konfigurasi rendering menggunakan `PC_RPAsset.asset` dan `PC_Renderer.asset`:
- **Pipeline & Shadow**: HDR aktif, *Shadow Distance* `120 m`, *4 Shadow Cascades*, *Soft Shadows* dengan resolusi shadowmap Main Light & Additional Lights `2048 px`, serta **SRP Batcher** aktif.
- **Screen Space Ambient Occlusion (SSAO)**: Aktif pada `PC_Renderer.asset` (`Intensity: 0.4`, `DirectLightingStrength: 0.25`, `Radius: 0.3`) untuk mempertegas bayangan sudut struktur hangar dan permukaan berpanel.
- **Perbandingan Pencahayaan Siang vs Malam (*Day vs Night Eclipse*)**:
  - **`OrbitalHangar.unity` (Day)** & **`SampleScene.unity`**: *Directional Light* bersuhu warna `5800 K` (putih hangat, intensitas `2.2`, rotasi `(28°, -38°, 0°)`), `Mat_SpaceSkybox` exposure `1.15`, ambient flat `(0.36, 0.42, 0.52)` di hangar / `(0.10, 0.13, 0.22)` di combat, tanpa fog.
  - **`OrbitalHangar_Night.unity` (Night Eclipse)**: *Directional Light* bersuhu warna `8200 K` (biru dingin `(0.58, 0.72, 1.0)`, intensitas `0.55`, rotasi `(22°, 138°, 0°)`), skybox exposure `0.52`, fog `ExponentialSquared` (`density: 0.0012`), serta intensitas lampu lokal outpost diperkuat `1.5×`.
- **Mixed Lighting, Baked GI & Local Lights (`SpaceLightingSettings.asset`)**:
  - `bakedGI = true`, `mixedBakeMode = IndirectOnly`, `lightmapResolution = 20`, `lightmapMaxSize = 1024`, AO aktif, dan `Outpost_ReflectionProbe` (*Baked*, ukuran `60×40×60`) di hanggar.
  - Lampu lokal meliputi: `Outpost_SpotLight_Left` & `Outpost_SpotLight_Right` (Spot Light `60°`, range `75 m`, soft shadow), `Outpost_Baked_FillLight` (Mixed Point Light), `Hangar_BayOverheadLight_Ship`, `Hangar_BayOverheadLight_Crystal`, `Crystal_PointLight`, `Hangar_DoorPointLight`, lampu `Nav_Beacon`, serta `Gate_PortalLight`.
- **Global Volume Post-Processing (`SampleSceneProfile.asset` & `NightEclipseProfile.asset`)**:
  - **Tonemapping**: `ACES`
  - **Color Adjustments**: Post Exposure (`0.34` Day / `0.24` Night), Contrast (`10` / `15`), Saturation (`10` / `14`), dan cool Color Filter pada Night.
  - **Bloom**: *High-quality filtering* (Threshold `1.05` / `0.95`, Intensity `0.28` / `0.40`).
  - **Vignette**: Intensity `0.18` (Day) / `0.26` (Night).
  - **Depth of Field**: Mode `Gaussian` (`Start: 18`, `End: 75`, `MaxRadius: 0.45`), diaktifkan otomatis saat kamera showcase berpindah ke sudut **Crystal Close-Up**.
  - **Dynamic Boost Post-FX** (`PlayerCameraFollow.cs`): Saat *Afterburner Boost*, kamera memodulasi `LensDistortion` (`-0.18`) dan `ChromaticAberration` (`0.24`) secara dinamis bersama efek *FOV Surge* (`60° → 75°`).

### B. Material & Tekstur PBR (`Assets/Materials/PBR/` & `Assets/Textures/PBR/`)
Empat set tekstur PBR (`512×512` & `256×256`) di-generate secara prosedural melalui `MilestoneProgressSetup.cs` (menggunakan *Perlin Noise*, *height-to-normal* Sobel gradient, serta pola geometris panel/paku keling) dan dipetakan ke 5 material utama:
1. **`Mat_PBR_TitaniumMetal.mat`**: Menggunakan `Tex_Titanium_Albedo`, `Tex_Titanium_Normal` (`_BumpScale 0.9`), dan `Tex_Titanium_MetallicSmoothness` (`Metallic 0.88`, `Smoothness 0.72`, tiling `2×2`) untuk lantai dek, dinding, dan rangka struktur hangar.
2. **`Mat_PBR_BasaltRock.mat`**: Menggunakan `Tex_Basalt_Albedo` dan `Tex_Basalt_Normal` (`_BumpScale 1.45`, `Metallic 0.04`, `Smoothness 0.18`) untuk fondasi asteroid dan pedestal batu kristal.
3. **`Mat_PBR_EnergyCrystal.mat`**: Menggunakan `Tex_Crystal_Albedo`, `Tex_Crystal_Normal`, `Tex_Crystal_Emission`, serta Shader Graph `SG_CrystalPulse.shadergraph` (`Smoothness 0.88`, `Metallic 0.22`).
4. **`Mat_PBR_BeaconEmissive.mat`**: Menggunakan `Tex_Beacon_Albedo` & `Tex_Beacon_Emission` (*BakedEmissive*) untuk strip lampu suar, lampu pylon, dan layar konsol.
5. **`Mat_PBR_HangarBarrier.mat`**: Material transparan medan energi gerbang hanggar menggunakan Shader Graph `SG_EnergyBarrier.shadergraph`.

### C. Shader Kustom & Shader Graph (`Assets/Shaders/`)
1. **`SG_CrystalPulse.shadergraph` (URP Lit Shader Graph)**: Menggabungkan peta tekstur PBR (`_BaseMap`, `_BumpMap`, `_EmissionMap`) dengan animasi denyut sinusoidal (`Time × _PulseSpeed`) dan efek *Fresnel Rim* (`_FresnelPower`) untuk menghasilkan kilau kristal energi yang hidup.
2. **`SG_EnergyBarrier.shadergraph` (URP Unlit Transparent Shader Graph)**: Menghasilkan efek forcefield dengan *scrolling scanlines* berbasis UV + `Time × _ScrollSpeed` × `_ScanlineDensity`, pinggiran *Fresnel*, serta kontrol `_DissolveAmount` (`0.0 → 1.0`) yang berpadu saat pintu hangar dibuka/ditutup.
3. **`URP_PlanetAtmosphere.shader` (`Grafkom/URP/PlanetAtmosphere`)**: Shader HLSL transparan additive yang menghitung Fresnel rim `(1 - dot(N, V))^_FresnelPower` dan *day-night terminator mask* dari `_SunDirection` dengan batas minimum sisi malam `_NightSideMin` pada atmosfer ketiga planet.
4. **`URP_WarpPortal.shader` (`Grafkom/URP/WarpPortal`)**: Shader HLSL transparan additive pada cakram *Space Gate* menggunakan koordinat polar (`atan2(p.y, p.x)`, radius `r`) untuk merender 2 lapis lengan spiral berputar (`_ArmCount`, `_SwirlSpeed`), riak energi radial, serta *exponential center glow*.

### D. VFX & Audio Prosedural
- **Thruster & Wingtip Trails (`PlayerThrusterVFX.cs`)**: Sepasang nozzle thruster dengan core HDR yang bertransisi halus dari cyan (`Cruise`) ke merah api (`Boost`), 2 `ParticleSystem` plasma dengan tekstur soft glow prosedural (`64×64`), dan 2 `TrailRenderer` di ujung sayap.
- **Explosion, Impact & Shockwave (`HomingMissile.cs`, `HealthTarget.cs`, `InteractiveObject.cs`)**: Partikel burst additive saat peluru/misil mengenai target, ledakan misil beserta *expanding shockwave ring*, burst partikel saat interaksi kristal/pintu, serta *Perlin-noise camera trauma shake* berbasis jarak.
- **Space Dust (`FX_SpaceDust`)**: Sistem partikel debu luar angkasa dengan `Mat_SpaceDust.mat` untuk memberi persepsi kecepatan terbang.
- **Synthesizer Audio Prosedural (`MajesticAudioSynth.cs`)**: Menghasilkan **21 klip SFX stereo `.wav`** (`44.1 kHz`, 16-bit PCM) secara matematis (engine cruise, boost ignition/loop, brake, missile launch, sub-boom explosion, lock-on progress/complete, reload, hit/hull impact, warning pulse, crystal resonance, door hydraulic, power relay, ship launch, metal footsteps, UI click).

### E. Sistem Interaksi (`PlayerInteractor.cs` & `InteractiveObject.cs`)
Pada mode *Orbital Hangar*, `PlayerInteractor` mendeteksi objek interaktif terdekat (`range = 4.0 m`) dan menampilkan prompt `[F]` di HUD (`CombatHUD.cs`):
1. **Outpost Floodlights (`ToggleLights`)**: Menyalakan/mematikan kedua `Outpost_SpotLight` pada pylon serta mengubah emisi lampu dan layar konsol.
2. **Hangar Blast Door (`ToggleDoor`)**: Menggerakkan dua daun pintu geser titanium secara halus (`doorSlideSpeed = 4.5`) sekaligus menganimasikan properti `_DissolveAmount` pada shader `SG_EnergyBarrier` dan menyalakan `Hangar_DoorPointLight` + partikel burst.
3. **Aether Energy Crystal (`InspectAndCycleColor`)**: Membuka panel info deskripsi objek dan mengganti secara siklik 4 preset warna material, warna HDR emission, kecepatan pulsa shader (`_PulseSpeed`: `2.0 / 3.2 / 4.4 / 5.8`), dan warna `Crystal_PointLight` (*Cyan Plasma*, *Emerald Ion*, *Nebula Violet*, *Solar Amber*).
4. **Parked Starfighter (`LaunchCombatMission`)**: Memungkinkan pemain langsung menaiki pesawat tempur di dek dan meluncur ke scene `SampleScene.unity`.

---

## 6. Perbandingan Performa Sebelum–Sesudah Optimasi

Optimasi pipeline rendering diimplementasikan melalui script editor `SpaceOptimizationSetup.cs` (`Grafkom/13. Apply ShaderGraph & Optimizations` dan `Grafkom/14. Export Optimization Audit Report`):

### Teknik Optimasi yang Diterapkan
1. **GPU Instancing**: Diaktifkan (`enableInstancing = true`) pada seluruh material di `Assets/Materials/` (kecuali `Mat_SpaceSkybox.mat`) untuk mengurangi overhead draw call objek berulang seperti asteroid, debris, dan suar navigasi.
2. **LODGroup Culling + Cross-Fade Dithering**: Penambahan komponen `LODGroup` pada 5 prefab world (`Asteroid_Rocky`, `Asteroid_Cratered`, `Asteroid_Crystal`, `Space_Debris_Hull` pada *screen height* `< 2.5%`, dan `Nav_Beacon` pada `< 1.5%`) disertai `m_EnableLODCrossFade` di `PC_RPAsset`.
3. **Shadow-Caster Reduction**: Menonaktifkan `ShadowCastingMode` pada objek kecil/efek (`Space_Debris_Hull`, partikel VFX, atmosfer planet, dan barrier) untuk memangkas beban render shadow map.
4. **Kompresi Tekstur & Mipmaps**: Memastikan seluruh tekstur PBR di `Assets/Textures/PBR/` mengaktifkan `mipmapEnabled`, `TextureImporterCompression.Compressed`, dan batas `maxTextureSize <= 1024`.
5. **Baked/Mixed GI & SRP Batcher**: Menggunakan `MixedLightingMode.IndirectOnly` dengan lightmap statis (`20 texels/unit`, max `1024 px`) dan **SRP Batcher** aktif pada `PC_RPAsset`.

### Hasil Audit Scene & Perbandingan

Data audit pasca-optimasi di bawah ini tercatat langsung oleh `SpaceOptimizationSetup.ExportOptimizationAudit()` pada scene **`OrbitalHangar.unity`** (`Logs/Grafkom_OptimizationAudit.txt`, `2026-12-12 09:01:35`):

| Parameter / Metrik | Sebelum Optimasi | Sesudah Optimasi (`OrbitalHangar.unity`) |
|---|---|---|
| **GPU Instancing pada Material** | Nonaktif pada material standar baru | Aktif pada seluruh material scene (`39` GPU-instanced renderers di scene) |
| **LODGroup Culling (World Prefabs)** | `0` (seluruh asteroid/debris/beacon selalu dirender penuh) | `4` `LODGroup` aktif di scene (`5` prefab dikonfigurasi culling `1.5%–2.5%`) |
| **Shadow-Casting Renderers** | Semua mesh termasuk debris kecil & efek | `153` dari `158` renderer (`Space_Debris_Hull` & VFX `ShadowCastingMode.Off`) |
| **Kompresi Tekstur PBR & Mipmaps** | Tekstur PNG mentah / belum terstandarisasi batas resolusi | Terkompresi + Mipmaps aktif, maks. `1024 px` |
| **Total Renderers / Vertices / Triangles** | — | `158` renderers / `68,627` vertices / `107,472` triangles *(unbatched mesh sum)* |
| **ParticleSystems / Custom Shaders** | — | `1` ParticleSystem (`FX_SpaceDust`) / `4` custom shaders di `Assets/Shaders/` |
| **Rata-rata FPS & Batches (Unity Stats/Profiler)** | *(Isi hasil pengukuran Unity Profiler sebelum optimasi)* | *(Isi hasil pengukuran Unity Profiler sesudah optimasi)* |

---

## 7. Sumber dan Lisensi Aset

Daftar lengkap aset buatan kelompok maupun aset eksternal beserta lisensinya terdokumentasi di **[CREDITS.md](./CREDITS.md)**:

- **Aset 3D Buatan Kelompok (Procedural glTF Generators)**:
  - `Missile_SciFi.glb` (`Grafkom Missile Generator`)
  - `Planet_GasGiant.glb`, `Planet_Ring.glb`, `Planet_Terrestrial.glb`, `Planet_Volcanic.glb`, `Asteroid_*.glb`, `Space_Gate.glb`, `Space_Station_Hub.glb`, `Space_Debris_Hull.glb` (`Grafkom SpaceWorld Generator`)
- **Tekstur PBR, Shader & Audio Buatan Kelompok**:
  - Tekstur PBR di `Assets/Textures/PBR/` (`MilestoneProgressSetup.cs`)
  - `SG_CrystalPulse.shadergraph`, `SG_EnergyBarrier.shadergraph`, `URP_PlanetAtmosphere.shader`, `URP_WarpPortal.shader`
  - 21 klip SFX stereo di `Assets/Sounds/SFX/` (`MajesticAudioSynth.cs`)
- **Aset 3D Eksternal**:
  - `Ship_Enemy_Interceptor.glb` (*Striker*) & `Ship_Enemy_Heavy.glb` (*Executioner*) — [Quaternius Ultimate Spaceships Pack](https://quaternius.com/packs/ultimatespaceships.html) — **CC0 1.0 (Public Domain)**
  - `Ship_Player.glb` (*Star Sparrow Modular Spaceship*) — [Ebal Studios on Sketchfab](https://sketchfab.com/3d-models/star-sparrow-modular-spaceship-28806b168f8043bbb5c1c922f98452c9) — **Sketchfab Standard License**
  - `Ship_Enemy.glb` (*Death Row Spaceship*) — [blacknibow on Sketchfab](https://sketchfab.com/3d-models/death-row-spaceship-712057c4562d413594beb723f6ec6dd6) — **CC-BY-4.0**
- **Aset Pendukung Lainnya** *(lihat [CREDITS.md](./CREDITS.md) untuk detail sumber/lisensi yang perlu dilengkapi)*:
  - `Assets/Assets/World/Skybox_DeepSpaceNebula.png` (`4096×2048`)
  - `Assets/Sounds/BGM.mp3`, `Assets/Sounds/Laser.wav`, `Assets/Sounds/Die.wav`
