# Aether Wing

**Aether Wing** adalah proyek akhir Praktikum Grafika Komputer kelas B, Departemen Teknik Informatika, Fakultas Teknologi Elektro dan Informatika Cerdas, Institut Teknologi Sepuluh Nopember (ITS). Proyek Unity 3D ini menggabungkan pertempuran pesawat luar angkasa dan eksplorasi pangkalan orbit.

## Tautan pengumpulan

| Luaran | Tautan atau status |
|---|---|
| Repositori GitHub | [Praktikum Grafika Komputer](https://github.com/MandyTjandra/Praktikum-Grafika-Komputer/blob/main/FINAL%20PROJECT/README.md), tautan dari README praktikum sebelumnya. Konfirmasi lokasi proyek akhir sebelum pengumpulan. |
| Build yang dapat dijalankan | [Unduh build Aether Wing di Google Drive](https://drive.google.com/drive/folders/15HSQLxL2aw1-IZRu9XgMwnRdm7FoRneR?usp=sharing) |
| Video demo 3–5 menit | [Link Video](https://drive.google.com/file/d/1lLc2thQTKFVRhTot66Ph1BMPdfiDLyg3/view?usp=sharing) |

## 1. Identitas dan kontribusi kelompok

**Kelompok Aether Wing · Grafika Komputer B · 2 anggota**

| Nama | NRP | Kontribusi |
|---|---|---|
| Mandy Alphafyn Imanuel Tjandra | `5025241173` | Mode Space Combat: kontrol pesawat dan kamera, sistem senjata dan gelombang musuh, HUD combat, serta pengujian gameplay. |
| Muhammad Nawfal Alfanni Darussalam | `5025241185` | Mode Orbital Hangar: tata letak dan interaksi objek, pencahayaan Day dan Night, material dan VFX hanggar, serta pengujian eksplorasi. |

## 2. Konsep dan tema

Aether Wing mengambil tema fiksi ilmiah di Sector 09. Pemain dapat menjelajahi pangkalan orbital dari sudut pandang orang pertama atau mengemudikan pesawat Star Sparrow untuk menghadapi gelombang musuh.

- **Space Combat** (`SampleScene.unity`). Kendalikan pesawat, gunakan laser atau misil berpemandu, dan bertahan di arena yang dikelilingi asteroid. HUD menampilkan status pesawat, amunisi, peta taktis, dan pemberitahuan `WAVE n` serta `WAVE CLEAR`.
- **Orbital Hangar** (`OrbitalHangar.unity` dan `OrbitalHangar_Night.unity`). Jelajahi hanggar, ubah pencahayaan lokal, operasikan pintu, dan amati kristal energi. Varian Day dan Night Eclipse memperlihatkan suasana hanggar dalam dua kondisi pencahayaan.
- **Main Menu** (`MainMenu.unity`). Menu berbasis Unity UI Toolkit membuka mode combat dan kedua varian hanggar. Pengaturan mencakup volume, sensitivitas mouse, dan inversi pitch.

## 3. Petunjuk kontrol

### Space Combat

| Input | Aksi |
|---|---|
| `W` / `S` | Mengatur pitch pesawat |
| `A` / `D` | Roll atau bank kiri dan kanan |
| `Q` / `E` | Yaw kiri dan kanan |
| `Left Shift` | Mengaktifkan afterburner |
| `Left Ctrl` / `Right Ctrl` | Mengaktifkan airbrake |
| Tahan klik kanan | Membidik dengan presisi dan membantu lock-on misil |
| Klik kiri | Menembakkan senjata aktif |
| `1` / `2` | Memilih laser atau homing missile |
| `R` | Mengisi ulang senjata aktif |
| `V` | Mengganti mode kamera |
| Tahan `C` + gerakkan mouse | Free look pada kamera third-person |
| `B` | Mengaktifkan atau menonaktifkan post-processing |
| `Esc` / `P` | Membuka menu jeda |

### Orbital Hangar

| Input | Aksi |
|---|---|
| `W`, `A`, `S`, `D` | Berjalan |
| `Left Shift` / `Space` | Berlari / melompat |
| Mouse | Mengarahkan pandangan |
| `F` | Berinteraksi dengan objek saat prompt muncul |
| `V` | Mengganti kamera First-Person, Hangar Wide, Crystal Close-Up, dan Sector Overview |
| `B` | Mengaktifkan atau menonaktifkan post-processing |
| `Esc` / `P` | Membuka menu jeda |

## 4. Versi Unity dan cara menjalankan

Proyek menggunakan **Unity 6 versi `6000.3.14f1`** dan **Universal Render Pipeline `17.3.0`**. Paket utama lainnya mencakup Input System `1.19.0` dan glTFast `6.21.0`.

**Menjalankan build.** Unduh build dari tautan di atas, ekstrak jika berbentuk arsip, lalu jalankan executable dari folder hasil ekstraksi. Simpan executable dan folder data pendamping dalam direktori yang sama.

**Menjalankan proyek di Unity Editor.**

1. Pasang Unity Editor `6000.3.14f1` melalui Unity Hub.
2. Clone atau unduh repositori. Di Unity Hub, pilih **Add → Add project from disk**, lalu pilih folder yang berisi `Assets/`, `Packages/`, dan `ProjectSettings/`.
3. Tunggu impor aset dan kompilasi selesai. Buka `Assets/Scenes/MainMenu.unity`, tekan **Play**, lalu pilih **Start**, **Hangar**, atau **Hangar Night**.

Urutan scene build adalah `MainMenu`, `SampleScene`, `OrbitalHangar`, dan `OrbitalHangar_Night`. Sertakan `Assets/`, `Packages/`, `ProjectSettings/`, serta file `.meta` yang diperlukan dalam repositori. Kecualikan folder hasil kerja editor `Library/`, `Temp/`, dan `Logs/`.

## 5. Lighting, material, shader, VFX, dan interaksi

| Komponen | Implementasi |
|---|---|
| **Lighting** | Hanggar Day menggunakan pencahayaan arah yang lebih terang dan hangat. Night Eclipse menggunakan pencahayaan lebih redup dan dingin, dengan lampu lokal dan emisi kristal yang lebih menonjol. Konfigurasi hanggar mencakup baked/mixed GI dan reflection probe. |
| **Post-processing** | Profil volume Day dan Night mengatur tonemapping ACES, penyesuaian warna, bloom, dan vignette. Kamera Crystal Close-Up memakai depth of field. Tombol `B` memudahkan perbandingan dari sudut kamera yang sama. |
| **Material** | Material PBR titanium, basalt, kristal, suar, dan medan energi berada di `Assets/Materials/PBR/`. Tekstur albedo, normal, metallic/smoothness, dan emission memberi karakter visual pada panel, bebatuan, dan permukaan bercahaya. |
| **Shader kustom** | `URP_PlanetAtmosphere.shader` menggunakan Fresnel dan arah cahaya untuk menampilkan tepi atmosfer planet. `URP_WarpPortal.shader` menggunakan koordinat polar untuk menghasilkan spiral dan riak pada portal. |
| **Shader Graph** | Draf awal mencatat `SG_CrystalPulse` untuk pulsa emisi dan Fresnel kristal, serta `SG_EnergyBarrier` untuk scanline dan transisi medan energi. File `.shadergraph` tersebut perlu diverifikasi pada versi yang dikumpulkan dan disertai tangkapan layar graph aktual. |
| **VFX** | Partikel plasma dan jejak ujung sayap memperjelas gerakan pesawat. Warna thruster berubah saat boost. Tumbukan dan ledakan menggunakan efek partikel, sementara debu luar angkasa memberi petunjuk visual mengenai kecepatan. |

Interaksi hanggar menggunakan tombol `F`. Pemain dapat menyalakan dan mematikan **Floodlights**, membuka atau menutup **Blast Door**, memeriksa dan mengganti warna **Aether Energy Crystal**, serta menggunakan **Parked Starfighter** untuk masuk ke mode combat.

## 6. Sumber dan lisensi aset

Aset prosedural yang tercatat di proyek mencakup model misil, planet, asteroid, gerbang, stasiun, dan debris, serta tekstur PBR, shader atmosfer dan portal, dan SFX di `Assets/Sounds/SFX/` yang dihasilkan melalui `MajesticAudioSynth.cs`.

| Aset eksternal atau pendukung | Sumber dan lisensi |
|---|---|
| **Death Row Spaceship** (`Ship_Enemy.glb`) | blacknibolion. Creative Commons Attribution sesuai halaman model. [Sketchfab](https://sketchfab.com/3d-models/death-row-spaceship-712057c4562d413594beb723f6ec6dd6) |
| **Star Sparrow Modular Spaceship** (`Ship_Player.glb`) | Ebal Studios menurut draf. Konfirmasi sumber resmi dan izin distribusi file model sebelum memublikasikan repositori. [Halaman aset](https://sketchfab.com/3d-models/star-sparrow-modular-spaceship-28806b168f8043bbb5c1c922f98452c9) |
| **Striker** dan **Executioner** | Draf mencatat keduanya berasal dari paket Quaternius berlisensi CC0. Konfirmasi bahwa kedua model disertakan dalam versi akhir. [Ultimate Spaceships Pack](https://quaternius.com/packs/ultimatespaceships.html) |
| `Skybox_DeepSpaceNebula.png`, `BGM.mp3`, `Laser.wav`, dan `Die.wav` | Nama pembuat, sumber asli, dan lisensi perlu dilengkapi berdasarkan berkas sumber masing-masing. |

## 7. Screenshot pendukung dan video demo

| Bukti | Gambar yang perlu disertakan |
|---|---|
| Tampilan Gameplay Utama | <img width="1762" height="991" alt="image" src="https://github.com/user-attachments/assets/a6085630-0b26-46ec-81e5-89ddee798a06" /> |
| Hangar | <img width="1762" height="991" alt="image" src="https://github.com/user-attachments/assets/f1d5e0da-c788-4498-b9d6-da64185d7925" /> |
| Combat | <img width="1762" height="991" alt="image" src="https://github.com/user-attachments/assets/8274e327-1dea-4bb4-97db-0d1f7db52a80" /> |


