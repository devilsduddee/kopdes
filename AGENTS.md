# AGENTS.md — Aturan Coding Agent: +62 Apocalypse (Unity 2022.3.62f3)

> File ini berada di root repository Unity `62-Apocalypse-Unity`. Baca **sebelum** membuat atau mengubah script/aset apa pun.

## 1. Sumber Kebenaran Wajib Dibaca
Sebelum mengerjakan fitur apa pun, baca dokumen di folder `docs/` (berada di root, sejajar `Assets/`):
1. `docs/04-prd.md` (aturan perilaku game, lore Zat Zombix, Wave 1–10, HP reset per wave, permadeath).
2. `docs/05-design.md` (arah visual kebun sawit, palet warna, font `Russo One` & `Chakra Petch`, Skenario A/B arena).
3. `docs/06-spec.md` (kontrak method antar-script, State & Data Model `ScriptableObject`, struktur folder, edge cases).
4. `docs/07-vibe-rules.md` (batasan implementasi & kepatuhan Ujian Praktikum GK).

**Aturan keras:** Dilarang mengarang fitur di luar `docs/04-prd.md` (JANGAN menambahkan *reload*, batas amunisi, ganti senjata, shop, atau cutscene 3D).

---

## 2. Kepatuhan Engine & Syarat Wajib Ujian Praktikum GK
- **Versi Engine:** **Unity `2022.3.62f3`** (C# 9 / .NET Standard 2.1).
  - **DILARANG** memakai API khusus Unity 6 (misal `Rigidbody.linearVelocity` -> wajib pakai `Rigidbody.velocity`).
- **6 Syarat Wajib Proyek (JANGAN PERNAH DILANGGAR/DIHAPUS):**
  1. **Aset 3D 100% Buatan Blender Tim:** Dilarang mengimpor model 3D dari Asset Store atau internet.
  2. **Pergerakan `Rigidbody`:** Player dan Zombie wajib bergerak memakai komponen `Rigidbody` di `FixedUpdate()`, dengan `Freeze Rotation X & Z`. JANGAN ganti dengan `CharacterController` atau `NavMeshAgent`.
  3. **`Collider`:** Player, Zombie, Peluru, dan prop arena wajib memiliki `Collider`.
  4. **Input Keyboard & Mouse:** Gunakan Legacy Input (`Input.GetAxis`, `Input.GetKey`, `Input.GetMouseButton`) untuk `WASD`, aim mouse, dan tembak klik kiri.
  5. **`SceneManager` >= 2 Scene:** Gunakan `UnityEngine.SceneManagement.SceneManager.LoadScene(...)` antara `MainMenu` dan `Game`.
  6. **Minimal 2 Animasi via `Animator` (Mixamo):** Player & Zombie wajib menggunakan `Animator` (`Avatar: Humanoid`) dengan parameter minimal `bool isMoving` dan `trigger Attack`.

---

## 3. Arsitektur & Kualitas Kode C#
- **1 File = 1 Tanggung Jawab, Maksimal 400 Baris (< 500 baris keras).** Pecah script jika melebihi batas.
- **Patuhi Kontrak Script (`docs/06-spec.md` §9):**
  - `Assets/Scripts/Player/`: `PlayerMovementTPS`, `PlayerCombat`, `PlayerHealth`, `BulletProjectile`
  - `Assets/Scripts/Enemy/`: `ZombieController`, `ZombieDataSO`
  - `Assets/Scripts/Core/`: `WaveManager`, `WaveDataSO`, `SceneFlowManager`
  - `Assets/Scripts/UI/`: `HUDController`, `MainMenuUI`
- **Gunakan Komponen Standar Unity Saja:** `Canvas`, `TextMeshProUGUI`, `Slider`, `ScriptableObject`, `ParticleSystem`, `Lighting.Fog`. Jangan membuat custom UI framework atau custom physics engine.
- **Wajib Pakai `[SerializeField]`:** Ekspos parameter tuning (HP, speed, damage, fireRate, referensi UI/prefab) via `[SerializeField] private ...` agar tim bisa tuning di Inspector tanpa mengubah script.
- **Anti-Bug Wajib di Setiap Script Kritis:**
  - `WaveManager` wajib memanggil `PlayerHealth.ResetFullHP()` setiap transisi Wave `N → N+1` (`N < 10`).
  - `ZombieController` wajib punya `bool isDead` guard agar kematian / ledakan Easter Egg hanya mengurangi counter wave **1 kali**.
  - `BulletProjectile` wajib punya `Destroy(gameObject, 3f)` dan `CollisionDetectionMode.Continuous` pada `Rigidbody`.
  - Layar `GameOver`, `Victory`, dan `MainMenu` wajib memanggil `Cursor.lockState = CursorLockMode.None; Cursor.visible = true;`.

---

## 4. Aturan Folder, Scene, Bukti Screenshot & Keamanan Git / VCS
1. **Jangan taruh file `.md`, `.blend`, atau screenshot di dalam `Assets/`.** Semua `.md` ada di `docs/` (root), `.blend` di `ArtSource/` (root), dan screenshot progress di `DevLog/` (root).
2. **Wajib Screenshot (SS) Otomatis Tiap Langkah ke `DevLog/`:** Setiap mengerjakan fitur atau setup scene di Unity (World, MainMenu, Player, Zombie, Wave, HUD), agent **wajib mengeksekusi dan meng-capture screenshot proses secara bertahap per langkah** (jangan langsung lompat ke hasil akhir tanpa bukti proses) dan menyimpannya ke `DevLog/`.
   - **Prioritaskan Full Window Unity Editor** (Hierarchy, Scene/Game View, Inspector, Project) saat jendela Unity Editor tersedia di layar; jika minimized/tidak tersedia, gunakan fallback render kamera dan laporkan kondisinya ke user.
   - Setelah capture selesai, agent wajib memverifikasi langsung file PNG di `DevLog/` untuk memastikan tampilan tiap tahap benar.
3. **Isolasi Anti-Conflict Scene:** Jangan mengedit `Assets/Scenes/Game.unity` secara langsung jika tidak diminta eksplisit untuk integrasi. Gunakan scene di `Assets/Scenes/Sandbox/` atau edit Prefab terkait (`Player.prefab`, `Bullet.prefab`, `Zombies/*.prefab`).
4. **Dilarang Menulis/Mengubah `Library/`, `Temp/`, `Logs/`, `obj/`.**
5. **Git / VCS Safety:** **DILARANG KERAS** menjalankan `git push`, `git reset --hard`, atau perintah destructive VCS ke remote tanpa persetujuan eksplisit user.
