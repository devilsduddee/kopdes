# Spec Teknis: +62 Apocalypse

- **Versi:** 1.1
- **Tanggal:** 2026-12-04
- **Status:** Review (Gate 3)
- **Sumber Input:** [04-prd.md](file:///d:/PM/docs/62-apocalypse/04-prd.md) (v1.2), [03-scope.md](file:///d:/PM/docs/62-apocalypse/03-scope.md), [05-design.md](file:///d:/PM/docs/62-apocalypse/05-design.md) (v1.2), [project-context.md](file:///d:/PM/docs/62-apocalypse/project-context.md), `profile.md` (§9)
- **Skill digunakan:** `spec-writer`

---

## TL;DR

Dokumen ini menerjemahkan kebutuhan **+62 Apocalypse** menjadi blueprint teknis siap eksekusi untuk **Unity `2022.3.62f3`** dan **Blender + Mixamo** bagi tim 4 orang (*2 Design, 2 Coding*). Arsitektur dibuat modular dan ramah AI coding: semua 3 jenis zombie + 1 Easter Egg memakai **1 script AI (`ZombieController`) + `ScriptableObject` konfigurasi**, pergerakan memakai **`Rigidbody` + `Collider`** bawaan Unity, dan navigasi memakai **2 scene (`MainMenu`, `Game`)** via `SceneManager`. Bagian tersulit adalah mencegah tabrakan file `.unity` di VCS bawaan Unity dan memastikan rig *blocky* Blender kompatibel dengan Mixamo; keduanya dikunci lewat struktur folder terpisah dan kontrak antar-script di dokumen ini. Keputusan yang dibutuhkan di Gate 3: persetujuan spesifikasi sebelum membuat `07-vibe-rules.md` dan paket `handoff/`.

---

## 1. Ringkasan Teknis

- **Tujuan Produk:** Game 3D TPS *wave-survival* (Wave 1–10 tamat) berlatar kebun sawit perbatasan yang memenuhi 6 syarat wajib Ujian Praktikum GK PTA 26/27 dengan 100% aset 3D buatan sendiri di Blender.
- **Fitur MVP Tercover:** `MainMenu` & `Game` (`SceneManager`), Player Tentara TPS (`Rigidbody`, `Collider`, Keyboard/Mouse, senjata api cooldown, HP reset per wave, permadeath), 3 Zombie (Petani/Egrek, Warga/Pisau Dapur, Tentara Armor/Baton Stick), 1 Easter Egg (lari cepat meledak damage kecil), Wave 1–10, Score, HUD, dan `Animator` (Mixamo).
- **Tech Stack (Terkunci dari Brief & Konteks):**
  - **Game Engine:** Unity `2022.3.62f3` (C#, Built-in Render Pipeline atau URP standar `[PERTANYAAN]` — lihat §14).
  - **3D Modeling & Texturing:** Blender (ekspor `.fbx`, tekstur `.png`).
  - **Animasi:** Mixamo (ekspor `.fbx` tanpa skin / *With Skin* untuk base humanoid, diikat ke Unity `Animator`).
  - **UI & Komponen Bawaan:** Unity UI (`Canvas`), `TextMeshPro`, `Physics` (`Rigidbody`, `Collider`), `SceneManagement`.
  - **Kolaborasi:** Version control / Git bawaan Unity.

---

## 2. Aktor

| Aktor | Deskripsi | Hak Akses / Interaksi Utama |
|---|---|---|
| **Player / Penguji** | Mahasiswa penguji atau Dosen/Aslab GK yang menjalankan game | Navigasi `MainMenu`, gerak TPS (`WASD`), bidik & tembak (`Mouse`), melihat HUD, mengulang saat `Game Over` / `Victory`. |
| **Wave & AI System** *(Aktor Sistem)* | Sub-sistem internal Unity (`WaveManager`, `ZombieController`) | Spawn zombie bertahap Wave 1–10, menggerakkan zombie ke arah player, memicu ledakan Easter Egg, dan memicu HP reset saat naik wave. |

---

## 3. Use Case Diagram (User Diagram)

```mermaid
flowchart LR
    P(["Player / Penguji"])
    SYS_AI(["Wave & AI System"])

    subgraph GAME["Sistem Game +62 Apocalypse (Unity 2022.3.62f3)"]
        UC1("Navigasi Main Menu")
        UC2("Mulai / Ulang Permainan")
        UC3("Gerak & Bidik TPS")
        UC4("Tembak Zombie dengan Senjata Api")
        UC5("Terima Hit & Reset HP per Wave")
        UC6("Spawn Wave 1-10 & Easter Egg")
        UC7("Hitung Score & Kondisi Tamat/Kalah")
    end

    P --- UC1
    P --- UC2
    P --- UC3
    P --- UC4
    P --- UC5
    UC2 -. include .-> UC6
    UC4 -. include .-> UC7
    UC5 -. include .-> UC7
    SYS_AI --- UC6
    SYS_AI --- UC7
```

| ID | Use Case | Aktor | Prasyarat | Hasil | Prioritas |
|---|---|---|---|---|---|
| **UC1** | Navigasi Main Menu | Player / Penguji | Aplikasi dibuka | Melihat judul, lore Zat Zombix, kontrol, atau keluar game | Must |
| **UC2** | Mulai / Ulang Permainan | Player / Penguji | Di `MainMenu`, `Game Over`, atau `Victory` | `SceneManager` memuat `Game`; Wave = 1, Score = 0, HP = Max | Must |
| **UC3** | Gerak & Bidik TPS | Player / Penguji | Scene `Game` aktif (`Playing`) | Player bergerak via `Rigidbody` (`WASD`) & rotasi arah bidik mouse | Must |
| **UC4** | Tembak Zombie dengan Senjata Api | Player / Penguji | Status `Playing`, cooldown tembak siap | Proyektil meluncur, mengenai `Collider` zombie, mengurangi HP zombie | Must |
| **UC5** | Terima Hit & Reset HP per Wave | Player, Wave & AI | Kontak serangan zombie / ledakan Easter Egg atau ganti wave | HP berkurang saat hit; HP pulih 100% saat naik wave; `Game Over` jika HP `<= 0` | Must |
| **UC6** | Spawn Wave 1–10 & Easter Egg | Wave & AI System | Scene `Game` aktif | Memunculkan 3 jenis zombie sesuai tabel wave + Easter Egg kejutan | Must |
| **UC7** | Hitung Score & Kondisi Tamat/Kalah | Player, Wave & AI | Zombie mati atau Wave 10 selesai | Score bertambah di HUD; panel `Victory` tampil setelah Wave 10 bersih | Must |

---

## 4. User Flow

```mermaid
flowchart TD
    A(["Buka Aplikasi"]) --> B["Scene MainMenu: Judul, Lore Zat Zombix, & Kontrol"]
    B --> C{"Pilih Aksi"}
    C -- "Klik KELUAR" --> Z(["Tutup Aplikasi"])
    C -- "Klik MULAI" --> D["SceneManager.LoadScene('Game')"]
    D --> E["Wave 1 Dimulai (HP 100%, Score 0, Kursor Terkunci)"]
    E --> F["Gameplay Loop: Gerak WASD, Bidik & Tembak Zombie"]
    F --> G{"HP Player <= 0?"}
    G -- "Ya" --> H["Panel GAME OVER (Kursor Terbuka, Tampil Score)"]
    H --> I{"Aksi Player"}
    I -- "Klik ULANG" --> D
    I -- "Klik MENU" --> B
    G -- "Tidak" --> J{"Semua Zombie Wave N Mati?"}
    J -- "Belum" --> F
    J -- "Ya" --> K{"Apakah Wave N == 10?"}
    K -- "Belum (Wave < 10)" --> L["Naik ke Wave N+1 + Reset HP Player 100%"] --> F
    K -- "Ya (Wave 10 Selesai)" --> M["Panel VICTORY / TAMAT (Kursor Terbuka, Total Score)"]
    M --> I
```

---

## 5. Activity Diagram (Proses Inti: Combat, Wave & HP Reset)

```mermaid
flowchart TD
    S(["Mulai Wave N"]) --> W1

    subgraph WaveSystem["WaveManager & Spawner"]
        W1["Spawn Zombie sesuai WaveData (3 Tipe + Easter Egg jika jadwalnya)"]
        W2["Catat jumlah zombie hidup"]
        W3{"Jumlah zombie hidup == 0?"}
        W4{"Wave == 10?"}
        W5["Naikkan Wave N+1 & Panggil PlayerHealth.ResetFullHP()"]
        W6["Trigger Victory / Tamat"]
    end

    subgraph PlayerSystem["Player (Tentara TPS)"]
        P1["Gerak Rigidbody (WASD) & Aim Mouse"]
        P2["Klik Kiri -> Tembak Proyektil (Cooldown)"]
        P3["Kurangi HP sesuai Damage"]
        P4{"HP Player <= 0?"}
        P5["Trigger Game Over & Kunci Input"]
    end

    subgraph ZombieSystem["Zombie / Easter Egg AI"]
        Z1["Kejar Player via Rigidbody"]
        Z2{"Dalam Jarak Serang?"}
        Z3{"Tipe Easter Egg?"}
        Z4["Mainkan Animasi Attack & Beri Damage"]
        Z5["Meledak (Damage Kecil + Destroy Diri)"]
        Z6{"HP Zombie <= 0?"}
        Z7["Tambah Score & Kurangi Counter Wave"]
    end

    W1 --> W2 --> P1
    P1 --> P2 --> Z6
    Z1 --> Z2
    Z2 -- "Tidak" --> Z1
    Z2 -- "Ya" --> Z3
    Z3 -- "Bukan" --> Z4 --> P3
    Z3 -- "Ya" --> Z5 --> P3
    Z5 --> Z7
    P3 --> P4
    P4 -- "Ya" --> P5 --> F1(["Selesai: Game Over"])
    P4 -- "Tidak" --> P1
    Z6 -- "Tidak" --> Z1
    Z6 -- "Ya" --> Z7 --> W3
    W3 -- "Belum" --> P1
    W3 -- "Ya" --> W4
    W4 -- "Belum" --> W5 --> W1
    W4 -- "Ya" --> W6 --> F2(["Selesai: Victory"])
```

**Aturan Bisnis dari Activity Diagram:**
1. **Satu Kematian = Satu Pengurangan Counter:** Zombie atau Easter Egg yang meledak hanya boleh memanggil pengurangan counter `WaveManager` **satu kali** (pakai flag `isDead`) agar counter wave tidak turun ganda.
2. **Reset HP Otomatis saat Naik Wave:** `WaveManager` memanggil `PlayerHealth.ResetFullHP()` tepat saat transisi dari Wave `N` ke Wave `N+1` (`N < 10`), dan HUD menampilkan notifikasi singkat `"HP PULIH!"`.
3. **Permadeath Penuh:** Jika `HP <= 0`, seluruh spawn dihentikan, kursor dibuka, dan tombol Ulang me-reload scene `Game` agar semua state bersih kembali ke Wave 1 dan Score `0`.

---

## 6. Sequence Diagram (Alur Tembakan, Damage, & Transisi Wave)

```mermaid
sequenceDiagram
    actor P as Player
    participant PC as PlayerShooting
    participant B as BulletProjectile
    participant Z as ZombieController
    participant WM as WaveManager
    participant PH as PlayerHealth
    participant UI as HUDController

    P->>PC: Klik Kiri Mouse
    alt Cooldown Siap
        PC->>B: Instantiate Peluru (Rigidbody.velocity)
        B->>Z: OnTriggerEnter / OnCollisionEnter (Collider)
        Z->>Z: TakeDamage(bulletDamage)
        alt HP Zombie <= 0 (Baru Mati)
            Z->>WM: OnZombieDied(scoreValue)
            WM->>UI: UpdateScore(totalScore)
            alt Sisa Zombie == 0 dan Wave < 10
                WM->>PH: ResetFullHP()
                PH->>UI: UpdateHP(maxHP) & Tampil Info Reset
                WM->>WM: Mulai Wave N+1
                WM->>UI: UpdateWave(N+1)
            else Sisa Zombie == 0 dan Wave == 10
                WM->>UI: ShowVictoryPanel(totalScore)
            end
        else HP Zombie > 0
            Z->>Z: Lanjut Kejar Player
        end
    else Cooldown Belum Siap
        PC-->>P: Abaikan input tembak
    end
```

---

## 7. Data Model (Konfigurasi In-Memory & `ScriptableObject` Unity)

Game ini berjalan offline tanpa database eksternal. Data disimpan dalam bentuk aset konfigurasi **`ScriptableObject`** (memudahkan tuning angka tanpa mengedit kode!) dan variabel *runtime* di dalam scene:

```mermaid
erDiagram
    WAVE_CONFIG ||--|{ WAVE_ENTRY : "memiliki daftar"
    ZOMBIE_TYPE_DATA ||--o{ WAVE_ENTRY : "digunakan di"
    SESSION_STATE ||--|| WAVE_CONFIG : "mengikuti"

    ZOMBIE_TYPE_DATA {
        string zombieId PK
        string displayName
        float maxHP
        float moveSpeed
        float attackDamage
        float attackRange
        float attackCooldown
        int scoreValue
        bool isExploder
        GameObject prefab
    }

    WAVE_CONFIG {
        int waveNumber PK
        float spawnInterval
        bool spawnEasterEgg
    }

    WAVE_ENTRY {
        string zombieId FK
        int spawnCount
    }

    SESSION_STATE {
        int currentWave
        int currentScore
        int currentPlayerHP
        int maxPlayerHP
        string gameState
    }
```

### Rincian Field Konfigurasi (Terkalibrasi Playtest Unity)
1. **`ZombieDataSO` (4 aset data: Petani, Warga, Tentara Armor, Anomali Pantjoro):**
   - `zombieId`: `"petani" | "warga" | "tentara" | "easter_egg"`
   - `maxHP`: Petani `125`, Warga `75`, Tentara Armor `250`, Anomali Pantjoro `50` *(dengan `isInvulnerable = true`, kebal tembakan)*
   - `moveSpeed`: Petani `3.2`, Warga `4.5`, Tentara Armor `2.3`, Anomali Pantjoro **`10.0`** *(sangat cepat, lebih cepat dari Player `6.2`)*
   - `attackDamage`: Petani `10`, Warga `8`, Tentara Armor `20`, Anomali Pantjoro **`1`** *(pure anomali efek kejut)*
   - `attackRange` & `attackCooldown`: jarak serang melee (misal `1.8m–1.95m`) dan jeda pukul (`1.4s–1.75s`); khusus `isExploder = true` (Anomali Pantjoro) langsung meledak & hancur saat jarak `<= 2.0m`.
   - `scoreValue`: Petani `100`, Warga `100`, Tentara Armor `250`, Anomali Pantjoro `0` *(tidak memberi bonus score karena kebal & meledak sendiri)*
2. **`WaveDataSO` (Daftar 10 Wave: Wave 1–10):**
   - Menyimpan daftar `(ZombieDataSO, count)`, `spawnInterval` (detik antar spawn), dan `spawnEasterEgg = true` di **setiap wave (`Wave 1–10`)** agar Anomali Pantjoro muncul 1x per wave.

---

## 8. State Diagram

### 8.1. State Permainan (`GameState`)

```mermaid
stateDiagram-v2
    [*] --> MainMenu: Buka Aplikasi
    MainMenu --> WaveStarting: Klik MULAI (Load Scene Game)
    WaveStarting --> Playing: Jeda 2 detik selesai / Spawn mulai
    Playing --> WaveStarting: Sisa zombie == 0 dan Wave < 10 (Reset HP Player 100%)
    Playing --> Victory: Sisa zombie == 0 dan Wave == 10
    Playing --> GameOver: HP Player <= 0
    Victory --> WaveStarting: Klik MAIN LAGI (Reload Scene Game)
    Victory --> MainMenu: Klik MENU
    GameOver --> WaveStarting: Klik ULANG (Reload Scene Game)
    GameOver --> MainMenu: Klik MENU
```

### 8.2. State Zombie & Parameter `Animator` (Mixamo)

```mermaid
stateDiagram-v2
    [*] --> Chase: Spawn (isMoving = true)
    Chase --> Attack: Jarak ke Player <= attackRange & bukan Exploder
    Attack --> Chase: Animasi selesai & Player menjauh
    Chase --> Explode: Jarak <= triggerRadius & isExploder == true
    Chase --> Dead: HP <= 0
    Attack --> Dead: HP <= 0
    Explode --> [*]: Beri Damage Kecil + Particle + Destroy
    Dead --> [*]: Tambah Score + Destroy
```

> **Kontrak Parameter `Animator` (Player & Zombie):** Gunakan parameter minimal yang sama agar Mixamo mudah dipasang:
> - `bool isMoving` (transisi `Idle` ↔ `Run/Walk`)
> - `trigger Attack` (memicu klip `Attack/Shoot` pada Player maupun Zombie)

---

## 9. Interface / Script Contract (Kontrak Antar 2 Orang Coding)

Sebagai pengganti REST API (karena game offline), tabel berikut menjadi **kontrak method publik** agar **Coding 1 (Player)** dan **Coding 2 (Zombie/Wave/UI)** bisa bekerja paralel tanpa menebak nama fungsi:

| Script | Owner | Method / Event Publik | Input | Output / Efek | Use Case |
|---|---|---|---|---|---|
| `SceneFlowManager` | Coding 2 | `LoadGameScene()`, `LoadMainMenu()`, `QuitGame()` | - | Memuat scene via `SceneManager.LoadScene(...)` & buka/kunci kursor | UC1, UC2 |
| `PlayerMovementTPS` | Coding 1 | *(Update/FixedUpdate internal)* | Input `WASD` + `Mouse X/Y` | Menggerakkan `Rigidbody` & mengupdate `Animator.SetBool("isMoving", ...)` | UC3 |
| `PlayerCombat` | Coding 1 | *(Update internal)* | `Mouse0` (Klik Kiri) | Spawn `BulletProjectile` ke arah aim, set `Animator.SetTrigger("Attack")` | UC4 |
| `BulletProjectile` | Coding 1 | `OnCollisionEnter` / `OnTriggerEnter` | `Collider other` | Jika `other` bertag `"Zombie"`, panggil `ZombieController.TakeDamage(damage)` lalu hancur | UC4 |
| `PlayerHealth` | Coding 1 | `TakeDamage(int amount)`, `ResetFullHP()` | `int amount` | Kurangi HP / pulihkan `currentHP = maxHP`; update HUD; jika `<= 0` panggil `WaveManager.TriggerGameOver()` | UC5 |
| `ZombieController` | Coding 2 | `Initialize(WaveManager manager)`, `TakeDamage(int amount)` | `WaveManager`, `int amount` | Gerak via `Rigidbody` ke Player, serang/meledak panggil `PlayerHealth.TakeDamage`, saat mati lapor `WaveManager.HandleZombieDied(score)` | UC5, UC6, UC7 |
| `WaveManager` | Coding 2 | `HandleZombieDied(int score)`, `TriggerGameOver()` | `int score` | Tambah Score, cek sisa zombie, reset HP Player saat naik wave, tampilkan `Victory` di Wave 10 atau `GameOver` | UC6, UC7 |
| `HUDController` | Coding 2 | `UpdateHP(int cur, int max)`, `UpdateWave(int wave, int maxWave)`, `UpdateScore(int score)`, `ShowWaveResetBanner()` | nilai HUD | Memperbarui komponen `TextMeshProUGUI` & `Slider` HP Bar | UC5, UC7 |

---

## 10. Struktur Komponen, Pipeline Blender–Mixamo–Unity & Folder Project

### 10.1. Pemetaan Kebutuhan ke Komponen Bawaan Unity (`profile.md` §9)
Jangan membuat sistem custom dari nol jika Unity sudah menyediakan:

| Kebutuhan Fungsi | Komponen / Library Standar Unity | Alasan / Catatan |
|---|---|---|
| Pergerakan Fisik | `Rigidbody` + `CapsuleCollider` / `BoxCollider` | Wajib sesuai syarat brief (#2 & #3). Kunci rotasi X & Z (`Freeze Rotation X, Z`) pada `Rigidbody` Player & Zombie agar karakter tidak terguling saat menabrak pohon/peluru! |
| Kamera TPS | ScriptFollow sederhana + `SphereCast`/`Linecast` anti-tembus dinding | `[ASUMSI]` Lebih ringan & mudah dipahami tim *first-timer* daripada konfigurasi Cinemachine jika belum pernah dipakai, atau boleh pakai `Cinemachine` resmi Unity Package Registry jika tim nyaman `[PERTANYAAN]`. |
| Animasi Karakter | `Animator` + `AnimatorController` + klip `.fbx` Mixamo | Wajib sesuai syarat brief (#6). Set `Rig → Animation Type: Humanoid` di Import Settings Unity untuk semua model karakter & animasi Mixamo! |
| Transisi Scene | `UnityEngine.SceneManagement.SceneManager` | Wajib sesuai syarat brief (#5). Pastikan `MainMenu` dan `Game` terdaftar di `Build Settings`. |
| UI & Teks | Unity `Canvas` + `TextMeshPro` + `Slider` (HP Bar) | Komponen standar bawaan Unity `2022.3.62f3` yang paling stabil & tajam dengan font `Russo One` + `Chakra Petch`. |
| Atmosfer Arena | Built-in `Lighting → Fog` + `Directional Light` + `Point Light` + `ParticleSystem` | Menciptakan nuansa senja berkabut & ledakan Easter Egg tanpa plugin eksternal. |

### 10.2. Pipeline Wajib Blender → Mixamo → Unity (Untuk 2 Design)
1. **Model Karakter (Player, 3 Zombie, Easter Egg):**
   - Buat di Blender dalam pose **T-Pose / A-Pose** menghadap sumbu `-Y` (Blender) dengan ukuran tinggi konsisten (~`1.8 meter` di satuan meter Blender) dan posisi kaki menapak tepat di titik origin `(0, 0, 0)`.
   - Gunakan `Ctrl + A → Apply All Transforms` (Scale = `1, 1, 1`) sebelum ekspor.
   - Ekspor `.fbx` (*Mesh* saja), unggah ke **Mixamo** untuk *Auto-Rig*, lalu unduh:
     - 1 file base ber-skin (`T-Pose.fbx` atau `Idle.fbx` *With Skin*) per karakter, DAN
     - Klip animasi (`Idle`, `Run/Walk`, `Attack`, `Shoot` *Without Skin*) yang bisa dipakai ulang lintas karakter karena semua memakai `Avatar Definition: Humanoid` di Unity!
   - **Senjata (Senjata Api, Egrek, Pisau Dapur, Baton Stick, dan Tabung Gas/Prop Easter Egg):** Ekspor terpisah sebagai prop statis `.fbx`, lalu pasang di Unity sebagai *child object* dari tulang `RightHand` (*Hand Socket*).
2. **Aset World Kebun Sawit (Mendukung 2 Skenario dari `05-design.md`):**
   - **Skenario A (Modular Rakit di Unity - Rekomendasi):** Ekspor per aset satuan (`PohonSawit_Normal.fbx`, `PohonSawit_Mutasi.fbx`, `PosJaga.fbx`, `PagarPerbatasan.fbx`, `KarungZombix.fbx`), pasang `BoxCollider`/`CapsuleCollider` di prefab Unity, lalu susun arena.
   - **Skenario B (Full Map dari Blender):** Jika menyusun layout arena utuh di Blender, **pisahkan setiap objek/grup** (tanah, tiap pohon, pos jaga, dinding pagar) di *Outliner* Blender agar saat diimpor ke Unity tiap pohon bisa diberi `CapsuleCollider` dan pagar diberi `BoxCollider` secara terpisah. *Jangan* memakai 1 `MeshCollider` besar untuk keseluruhan map beserta pohon karena dapat memicu bug fisika `Rigidbody`.

### 10.3. Struktur Folder Project Unity (Root Repo + `Assets/`) & Aturan Anti-Konflik VCS

File dokumentasi `.md` dari workspace PM diletakkan di folder `docs/` pada **root project Unity** (sejajar dengan `Assets/`, **bukan** di dalam `Assets/`). Tujuannya agar Unity tidak mengimpor dokumen sebagai *TextAsset* atau membuat file `.meta`, sekaligus tetap mudah dibaca oleh AI coding agent (`Antigravity`) dan anggota tim di satu repository.

```text
62-Apocalypse-Unity/                # Root folder project Unity 2022.3.62f3 (repo Git/Unity VCS)
├── AGENTS.md                       # Aturan wajib AI coding agent (disalin dari handoff/)
├── README.md                       # Panduan setup, cara run, & instruksi zip submission
├── docs/                           # Dokumentasi PM (.md) — DI LUAR Assets/ agar tidak di-import Unity
│   ├── project-context.md
│   ├── 01-discovery.md
│   ├── 02-opportunity.md
│   ├── 03-scope.md
│   ├── 04-prd.md
│   ├── 05-design.md
│   ├── 06-spec.md
│   └── 07-vibe-rules.md
├── ArtSource/                      # [Opsional] File mentah .blend dari 2 Design (di luar Assets/ agar build ringan)
├── Assets/                         # Semua aset siap pakai & script C# Unity
│   ├── Art/                        # [Area Kerja Design 1 & Design 2]
│   │   ├── Characters/             # FBX Player, 3 Zombie, Easter Egg + Tekstur (.png)
│   │   ├── Weapons/                # FBX Senjata Api, Egrek, Pisau Dapur, Baton
│   │   ├── Environment/            # FBX Pohon Sawit, Pos Jaga, Pagar, Karung Zombix
│   │   └── Animations/             # FBX klip Mixamo + AnimatorController
│   ├── Audio/                      # SFX (jika dipakai di fase SHOULD)
│   ├── Data/                       # ScriptableObject: ZombieDataSO (4) & WaveDataSO (10)
│   ├── Fonts/                      # Russo One & Chakra Petch (.ttf + TMP Font Asset)
│   ├── Prefabs/                    # [Area Integrasi Coding 1 & 2]
│   │   ├── Player.prefab           # Milik Coding 1
│   │   ├── Bullet.prefab           # Milik Coding 1
│   │   ├── Zombies/                # 3 Zombie + 1 EasterEgg prefab (Milik Coding 2)
│   │   └── Environment/            # Prefab prop arena (untuk Skenario A)
│   ├── Scenes/
│   │   ├── MainMenu.unity          # Milik Coding 2
│   │   ├── Game.unity              # HANYA diedit 1 Integrator (Coding 2) saat gabung prefab!
│   │   └── Sandbox/                # Test scene pribadi Coding 1 / Design agar tidak konflik
│   └── Scripts/
│       ├── Player/                 # PlayerMovementTPS, PlayerCombat, PlayerHealth, BulletProjectile (Coding 1)
│       ├── Enemy/                  # ZombieController, ZombieDataSO (Coding 2)
│       ├── Core/                   # WaveManager, WaveDataSO, SceneFlowManager (Coding 2)
│       └── UI/                     # HUDController, MainMenuUI (Coding 2)
├── Packages/                       # Konfigurasi package bawaan Unity (wajib ikut di-commit)
├── ProjectSettings/                # Pengaturan project & Build Settings (wajib ikut di-commit)
├── Library/                        # [DIABAIKAN di .gitignore & DIHAPUS saat .zip submission]
├── Temp/                           # [DIABAIKAN di .gitignore & DIHAPUS saat .zip submission]
├── Logs/                           # [DIABAIKAN di .gitignore & DIHAPUS saat .zip submission]
└── obj/                            # [DIABAIKAN di .gitignore & DIHAPUS saat .zip submission]
```

> **Aturan Keras VCS Bawaan Unity:**
> - **Dilarang mengedit `Game.unity` secara bersamaan.** Coding 1 menguji `Player.prefab` dan `Bullet.prefab` di `Scenes/Sandbox/TestPlayer.unity`, lalu mem-push Prefab-nya saja. Coding 2 (atau Scene Integrator) yang memasukkan Prefab tersebut ke `Game.unity`.
> - Wajib aktifkan `Edit → Project Settings → Editor → Asset Serialization: Force Text` dan `Version Control: Visible Meta Files` di Unity agar file `.meta` dan Prefab terbaca bersih oleh Git/Unity VCS.

---

## 11. Aturan Bisnis, Edge Case, dan Error State

| Skenario / Edge Case | Perilaku yang Diharapkan | Pesan / UI / Penanganan |
|---|---|---|
| **Kursor terkunci saat `Game Over` / `Victory`** | Saat masuk `Game Over` atau `Victory`, `Cursor.lockState = CursorLockMode.None` dan `Cursor.visible = true` dipanggil wajib. | User dapat langsung mengklik tombol `ULANG` / `MENU`. |
| **Peluru sangat cepat menembus zombie (*Tunneling*)** | Gunakan `Collision Detection: Continuous` pada `Rigidbody` peluru, atau panjang *hitbox* peluru yang memadai + cek `Time.timeScale`. | Tidak ada tembakan jarak dekat yang gagal kena zombie. |
| **Zombie membunuh diri ganda / Wave Softlock** | Gunakan flag `bool isDead` pada `ZombieController` agar `HandleZombieDied` hanya dipanggil 1x. Pastikan spawn point berada *di dalam* pagar pembatas arena (`Collider`). | Jumlah zombie hidup selalu akurat mencapai `0` saat semua mati. |
| **Easter Egg meledak membunuh Player sekaligus** | Karena damage Easter Egg diset sangat kecil (**`1` HP** khusus kejutan) dan **kebal tembakan** (`isInvulnerable`), Anomali Pantjoro hanya hilang setelah meledakkan diri dan player hanya mati jika HP memang `1`. | Partikel ledakan api/asap tampil, HP berkurang `1`, game lanjut normal. |
| **Karakter terguling karena `Rigidbody` collision** | Aktifkan `Freeze Rotation X & Z` pada komponen `Rigidbody` Player dan semua Zombie. | Karakter selalu berdiri tegak meski menabrak pohon/zombie lain. |
| **Kamera TPS terhalang pohon sawit** | Gunakan *SphereCast / Linecast* dari kepala Player ke posisi ideal kamera TPS; jika mengenai `Collider` lingkungan, majukan kamera sementara ke titik tabrak. | Karakter Tentara tetap terlihat jelas saat membelakangi pohon/pagar. |
| **Pemain menekan tombol Tembak berkali-kali cepat** | Terapkan *fire rate cooldown* (misal `0.2s–0.3s` per tembakan) agar tidak membanjiri objek peluru. | Tembakan terasa teratur & performa tetap stabil. |
| **Ukuran `.zip` terlalu besar saat kumpul GDrive** | Hapus folder `Library`, `Temp`, `Logs`, `obj`, dan `.git` (jika tidak perlu) dari salinan `.zip` final sesuai instruksi brief (sisakan `Assets`, `Packages`, `ProjectSettings`). | Ukuran `.zip` kecil dan langsung bisa dibuka di Unity `2022.3.62f3`. |

---

## 12. Non-Functional Requirements (Implementasi Teknis)

- **Physics & Input:** Pergerakan wajib memakai `Rigidbody` (`FixedUpdate`) dan deteksi hit menggunakan `Collider` (`OnCollisionEnter`/`OnTriggerEnter`).
- **Build Target & Kompatibilitas:** Proyek dibuat dan diverifikasi berjalan pada **Unity `2022.3.62f3`** (target Standalone PC Windows/Editor Play Mode untuk demo lab).
- **Performa:** Peluru (`BulletProjectile`) wajib memiliki waktu hidup maksimum (*auto-destroy* setelah `3 detik` jika tidak mengenai target) agar tidak menumpuk di memori sepanjang Wave 1–10.

---

## 13. Traceability Matrix (PRD → Spec)

| Requirement PRD | Use Case | Flow / Activity | Script / Komponen Unity | Data / Asset Terkait |
|---|---|---|---|---|
| **FR-01** (2 Scene `SceneManager`) | UC1, UC2 | User Flow (`MainMenu` ↔ `Game`) | `SceneFlowManager`, `MainMenuUI` | `MainMenu.unity`, `Game.unity` |
| **FR-02** (Player TPS `Rigidbody`, `Collider`, Input) | UC3 | Activity (`PlayerSystem`) | `PlayerMovementTPS`, `Rigidbody`, `CapsuleCollider` | `Player.prefab` (Blender Tentara) |
| **FR-03** (Senjata Api Awal) | UC4 | Sequence (`PlayerShooting` → `Bullet`) | `PlayerCombat`, `BulletProjectile` | `Bullet.prefab`, FBX Senjata Api |
| **FR-04** (HP Player, Reset per Wave, Permadeath) | UC5 | Activity (`ResetFullHP`), State (`GameOver`) | `PlayerHealth`, `HUDController` | `SESSION_STATE.currentPlayerHP` |
| **FR-05** (3 Jenis Zombie) | UC6, UC7 | Activity (`ZombieSystem`), State (`ZombieState`) | `ZombieController` | 3 `ZombieDataSO` + Prefab (Petani/Egrek, Warga/Pisau, Tentara Armor/Baton) |
| **FR-06** (1 Easter Egg Peledak Damage Kecil) | UC6, UC5 | Activity (`Tipe Easter Egg -> Explode`) | `ZombieController` (`isExploder = true`) | `ZombieDataSO` Easter Egg + Particle |
| **FR-07** (Wave 1–10 & Tamat) | UC6, UC7 | State (`GameState`), Sequence (`WaveManager`) | `WaveManager` | 10 `WaveDataSO` |
| **FR-08** (Score & HUD) | UC7 | Sequence (`UpdateScore`, `UpdateWave`) | `HUDController`, `TextMeshProUGUI` | `SESSION_STATE.currentScore` |
| **FR-09** (Animasi Mixamo `Animator`) | UC3, UC4, UC6 | State (`Zombie & Animator State`) | `Animator`, `AnimatorController` | Klip Mixamo (`Idle`, `Run`, `Attack`) |
| **FR-10** (Kebun Sawit +62 100% Blender) | UC3, UC6 | Struktur Folder `Art/Environment` | Skenario A (Prefab) / Skenario B (Full Map) | FBX Sawit Mutasi, Pos Jaga, Pagar, Karung Zombix |

---

## 14. Open Questions & Asumsi

- `[ASUMSI]` Penentuan target posisi kamera TPS tidak memakai Cinemachine (cukup script camera follow + anti-clipping `Linecast` agar minim dependensi untuk tim *first-timer*).
- `[ASUMSI]` Pemicu kemunculan Easter Egg muncul otomatis pada Wave 5 dan Wave 8 (diatur mudah via checkbox `spawnEasterEgg` pada `WaveDataSO`).
- `[ASUMSI]` Angka balancing (`maxHP`, `moveSpeed`, `attackDamage`, `scoreValue`, jumlah zombie per wave) adalah baseline awal yang wajib diuji dan disetel ulang lewat Inspector Unity pada `ScriptableObject`.
- `[PERTANYAAN]` Template Unity yang dipakai untuk proyek baru: **3D (Built-in Render Pipeline)** atau **3D (URP)**? *(Rekomendasi: **3D Built-in** karena lebih ringan, material Blender standar langsung terbaca tanpa perlu konversi shader URP, dan kemungkinan sama dengan project praktikum M4–M7).*
- `[PERTANYAAN]` Mana yang dipilih tim sebagai workflow utama arena: **Skenario A (Modular prop di Blender, rakit di Unity)** atau **Skenario B (Susun utuh di Blender)**? *(Rekomendasi: **Skenario A**).*

---

## 15. Out of Scope (Later / Di Luar Spec Ini)

- Sistem *Object Pooling* peluru/zombie yang rumit (pakai `Instantiate` + `Destroy` dengan auto-destroy timer `3s` sudah sangat cukup untuk skala 10 wave).
- Sistem `NavMesh` / `NavMeshAgent` (sengaja tidak dipakai agar tidak bentrok dengan syarat wajib pergerakan `Rigidbody` di brief ujian).
- Penulisan kode C# lengkap di dalam dokumen spec ini (kode aktual dikerjakan di repo terpisah saat eksekusi nanti, dipandu oleh `07-vibe-rules.md` + `handoff/`).

---

## Changelog
| Versi | Tanggal | Perubahan | Alasan |
|---|---|---|---|
| 1.0 | 2026-12-04 | Rilis draf awal spesifikasi teknis Unity & Blender | Hasil Tahap 5 (`spec-writer`) |
| 1.1 | 2026-12-04 | Perluas struktur folder §10.3 ke level root Unity (`docs/`, `AGENTS.md`, `ArtSource/`, `Packages/`, `ProjectSettings/`, serta folder ignore `Library/Temp/Logs/obj`) | Permintaan Lead PM untuk menaruh dokumen `.md` di dalam folder project Unity secara aman |
