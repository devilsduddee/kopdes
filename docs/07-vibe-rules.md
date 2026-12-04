# 07 - Vibe Rules & Panduan Eksekusi (Unity + Blender): +62 Apocalypse

- **Versi:** 1.1
- **Tanggal:** 2026-12-04
- **Status:** Review (Siap Handoff)
- **Sumber Input:** [06-spec.md](file:///d:/PM/docs/62-apocalypse/06-spec.md) (v1.1), [05-design.md](file:///d:/PM/docs/62-apocalypse/05-design.md) (v1.2), [04-prd.md](file:///d:/PM/docs/62-apocalypse/04-prd.md) (v1.2), [project-context.md](file:///d:/PM/docs/62-apocalypse/project-context.md), `profile.md` (§9)
- **Skill digunakan:** `vibe-rules`

---

## 1. TL;DR

Dokumen ini menjadi aturan main operasional (*guardrails*) bagi AI coding agent (`Antigravity`) dan tim 4 orang (*2 Design Blender + 2 Coding Unity*) saat mulai membangun **+62 Apocalypse** di repositori Unity `2022.3.62f3` terpisah. Seluruh aturan disesuaikan penuh untuk ekosistem **Unity + Blender + Mixamo**: wajib memenuhi 6 syarat Ujian GK, menjaga arsitektur C# tetap pendek dan modular (< 400 baris per file), melindungi aset dari konflik VCS lewat aturan *Sandbox + Prefab + 1 Scene Integrator*, dan meletakkan dokumen `.md` di folder `docs/` pada root Unity (di luar `Assets/`). Paket siap salin tersedia lengkap di folder `handoff/`.

---

## 2. Konteks dan Alasan

Karena seluruh anggota tim baru pertama kali berkolaborasi membangun game (`first project`) dan akan sangat mengandalkan AI untuk membantu penulisan script Unity serta integrasi aset Blender, kegagalan paling sering terjadi bukan karena kurang ide, melainkan:
1. AI menulis kode menggunakan API Unity versi baru (Unity 6) yang *error* di **Unity `2022.3.62f3`**.
2. AI mengubah arsitektur atau menambahkan fitur di luar `04-prd.md` (misal menambahkan sistem *reload*, *NavMesh* yang bentrok dengan `Rigidbody`, atau *object pooling* rumit).
3. Tim Design mengekspor model `.fbx` dari Blender dengan skala/orientasi acak atau tanpa T-Pose, sehingga gagal dibaca oleh Mixamo dan `Animator`.
4. Dua orang mengedit file `Game.unity` bersamaan di VCS bawaan Unity dan memicu *merge conflict* file scene YAML.

---

## 3. Detail Aturan Vibecoding (Unity `2022.3.62f3` + Blender + Mixamo)

### 3.1. Aturan Wajib Kepatuhan Brief Ujian GK (Tidak Boleh Dilanggar)
- **Versi Engine Terkunci:** Seluruh kode C# dan konfigurasi harus kompatibel dengan **Unity `2022.3.62f3`** (`.NET Standard 2.1` / C# 9). Dilarang memakai fitur khusus Unity 6 (`Rigidbody.linearVelocity`, dll) — gunakan `Rigidbody.velocity` yang berlaku di Unity 2022.3!
- **6 Syarat Teknis Wajib Ada & Berfungsi:**
  1. **Aset 3D 100% Buatan Blender Sendiri:** Dilarang mengunduh model 3D dari Unity Asset Store, Sketchfab, atau internet.
  2. **`Rigidbody` untuk Pergerakan:** Player dan Zombie wajib bergerak menggunakan `Rigidbody` (`FixedUpdate` + `MovePosition` atau `velocity`), dengan `Freeze Rotation X & Z`. Dilarang menggantinya dengan `CharacterController` atau `NavMeshAgent`.
  3. **`Collider`:** Player, Zombie, Peluru, Pohon Sawit, Pos Jaga, dan Pagar Pembatas wajib memakai `Collider` (`CapsuleCollider` / `BoxCollider` / `SphereCollider`).
  4. **Input Keyboard & Mouse:** Gunakan `Input.GetAxis` / `Input.GetKey` (`WASD`) dan `Input.GetMouseButton` / `Mouse X/Y` (Legacy Input Manager bawaan Unity `2022.3` agar langsung jalan tanpa setup Input System baru yang membingungkan pemula `[ASUMSI]`).
  5. **`SceneManager` Minimal 2 Scene:** Wajib ada scene `MainMenu` dan `Game` yang berpindah menggunakan `UnityEngine.SceneManagement.SceneManager.LoadScene(...)`.
  6. **Minimal 2 Animasi via `Animator` (Mixamo):** Player dan Zombie wajib memakai `Animator` (`Avatar: Humanoid`) dengan parameter `isMoving` (`bool`) dan `Attack` (`trigger`) yang menggerakkan klip animasi Mixamo (`Idle`, `Run/Walk`, `Attack/Shoot`).

### 3.2. Aturan Kualitas Kode C# & Struktur Arsitektur
- **Patuh Dokumen & Kontrak:** Dilarang menambah fitur di luar `04-prd.md` (v1.2) — tidak ada sistem *reload*, *ammo*, *shop*, atau *cutscene 3D*. Ikuti nama script dan method publik di `06-spec.md` §9.
- **Ukuran & Tanggung Jawab File:** Satu script C# wajib fokus pada **1 tanggung jawab** dan maksimal **300–400 baris** (`< 500` baris batas keras). Gunakan `[SerializeField]` untuk referensi Inspector agar angka *tuning* bisa diubah tanpa edit kode.
- **Komponen Standar Unity Saja:** Gunakan Unity UI (`Canvas`, `TextMeshProUGUI`, `Slider`), `ScriptableObject` (`ZombieDataSO`, `WaveDataSO`), `ParticleSystem`, dan `Lighting → Fog` bawaan Unity. Jangan membuat sistem UI atau fisika custom dari nol.
- **Jaga Anti-Bug Kritis:**
  - Selalu panggil `Cursor.lockState = CursorLockMode.None; Cursor.visible = true;` saat `Game Over`, `Victory`, atau kembali ke `MainMenu`.
  - Selalu pakai flag `bool isDead` di `ZombieController` agar `WaveManager.HandleZombieDied()` tidak terpanggil ganda.
  - Beri *auto-destroy timer* (`Destroy(gameObject, 3f)`) pada `BulletProjectile`.
  - Saat naik wave (`N → N+1`), wajib panggil `PlayerHealth.ResetFullHP()` sesuai PRD v1.2.

### 3.3. Aturan Kerja Tim 4 Orang, Bukti Screenshot & VCS Bawaan Unity
- **Lokasi File `.md` & Bukti Screenshot:** Semua file dokumentasi ditaruh di folder `docs/` pada **root repo Unity** (sejajar `Assets/`, **di luar** `Assets/`). File `.blend` mentah ditaruh di `ArtSource/` dan hasil **screenshot proses pembuatan (SS)** ditaruh di `DevLog/` (keduanya **di luar `Assets/`**).
- **Wajib Screenshot (SS) Setiap Langkah Pembuatan:** Untuk membuktikan keaslian karya sendiri di **Dokumentasi Projek (PDF)** (syarat wajib tidak mengambil model dari internet), setiap anggota wajib mengambil screenshot di setiap milestone:
  - *Design 1 & 2 (Blender/Mixamo):* SS viewport Blender saat masih *blockout/wireframe*, SS sesudah *texturing/UV*, dan SS hasil *auto-rigging* di Mixamo.
  - *Coding 1 & 2 (Unity):* SS konfigurasi `Rigidbody`/`Collider`, SS node graph `Animator`, SS scene `Sandbox` testing, SS `Build Settings` 2 scene, dan SS gameplay Wave 1–10 / Game Over / Victory.
  - *Antigravity Coding Agent:* Wajib mengeksekusi & meng-capture screenshot tiap langkah pembuatan secara bertahap ke `DevLog/` (utamakan *full window* Unity Editor bila jendela tersedia; fallback render kamera bila minimized) dan memverifikasi hasilnya.
- **Isolasi Kerja:**
  - **Coding 1** bekerja di `Scripts/Player/`, `Prefabs/Player.prefab`, `Prefabs/Bullet.prefab`, dan menguji di `Scenes/Sandbox/`.
  - **Coding 2** bekerja di `Scripts/Enemy/`, `Scripts/Core/`, `Scripts/UI/`, `Prefabs/Zombies/`, `MainMenu.unity`, serta bertindak sebagai **1-satunya Scene Integrator** untuk `Scenes/Game.unity`.
  - **Design 1 & 2** hanya mengirim file `.fbx` + tekstur `.png` ke `Assets/Art/`.
- **Git / VCS Safety:** Dilarang keras menjalankan `git push` atau perintah destruktif VCS secara otomatis tanpa konfirmasi user. Pastikan `Force Text` dan `Visible Meta Files` aktif di Unity Project Settings, serta folder `Library/`, `Temp/`, `Logs/`, `obj/` masuk `.gitignore`.

### 3.4. Isi Paket Handoff (`docs/62-apocalypse/handoff/`)
| File Handoff | Tujuan di Repo Unity Target |
|---|---|
| `handoff/AGENTS.md` | Disalin ke **root repo Unity** (`AGENTS.md`) sebagai aturan wajib Antigravity saat ngoding C#. |
| `handoff/SETUP.md` | Panduan setup langkah demi langkah Unity `2022.3.62f3`, konfigurasi VCS, impor font/aset, dan cara `.zip` submission akhir. |
| `handoff/.gitignore` | Disalin ke **root repo Unity** (`.gitignore`) agar `Library/`, `Temp/`, `Logs/`, `obj/` tidak ikut ter-commit. |
| `handoff/README.md` | Disalin ke **root repo Unity** (`README.md`) sebagai panduan cepat anggota tim & penguji (`profile.md` §9). |
| `handoff/BLENDER-MIXAMO-CHECKLIST.md` | Panduan praktis untuk 2 orang Design agar aset *blocky* lolos *auto-rigging* Mixamo dan aman diimpor ke Unity. |

---

## 4. Asumsi & Risiko Terbuka

- `[ASUMSI]` Proyek Unity menggunakan **Legacy Input Manager** (`Input.GetAxis` / `Input.GetMouseButton`) karena paling simpel untuk pemula dan langsung tersedia di template default Unity `2022.3.62f3`.
- `[PERTANYAAN]` Pilihan akhir template render (**3D Built-in** vs **3D URP**) dan workflow arena (**Skenario A** rakit di Unity vs **Skenario B** full map Blender) tetap perlu dicatat oleh tim di `README.md` / `project-context.md` saat hari pertama membuat project Unity.
- `[RISIKO]` Jika tim lupa mengaktifkan `Visible Meta Files` sebelum commit pertama, prefab dan referensi material di Unity bisa putus saat di-*pull* oleh laptop anggota lain.

---

## 5. Out of Scope

- Penulisan langsung file script `.cs`, prefab `.prefab`, atau scene `.unity` di workspace PM ini (semuanya dibuat di repo project Unity terpisah).
- Konfigurasi CI/CD build otomatis atau integrasi server eksternal.

---

## Changelog
| Versi | Tanggal | Perubahan | Alasan |
|---|---|---|---|
| 1.0 | 2026-12-04 | Rilis awal vibe rules & paket handoff Unity + Blender + Mixamo | Hasil Tahap 6 (`vibe-rules`) |
| 1.1 | 2026-12-04 | Tambahkan aturan wajib **Screenshot (SS) setiap langkah pembuatan** (`DevLog/` di luar `Assets/`) untuk bukti orisinalitas di PDF Ujian GK | Permintaan Lead PM agar proses bikin sendiri terlihat jelas oleh penguji |
