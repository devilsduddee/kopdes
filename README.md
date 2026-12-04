# +62 Apocalypse — Ujian Praktikum Grafik Komputer PTA 26/27

Game 3D Third-Person Shooter (TPS) *wave-survival* berlatar kebun sawit perbatasan Indonesia yang bermutasi akibat pupuk subsidi terkontaminasi **Zat Zombix**. Dibuat dengan **Unity `2022.3.62f3`**, seluruh model 3D *blocky* dibuat mandiri di **Blender**, dan animasi menggunakan **Mixamo**.

---

## Cara Menjalankan Project
1. Buka **Unity Hub**, klik **Add → Add project from disk**, pilih folder root project ini.
2. Pastikan membuka dengan **Unity Editor `2022.3.62f3`**.
3. Buka scene `Assets/Scenes/MainMenu.unity`, lalu tekan tombol **Play**.
   - **Kontrol:** `W A S D` untuk bergerak, `Mouse` untuk mengarahkan bidikan, `Klik Kiri` untuk menembak.
   - **Objektif:** Bertahan dari **Wave 1 hingga Wave 10** untuk tamat. HP otomatis pulih penuh setiap naik wave; jika HP habis di tengah wave, permainan mengulang dari awal.

---

## Struktur Folder Utama
- `docs/` — Dokumentasi perancangan PM (`.md`), diletakkan di luar `Assets/` agar tidak diimpor Unity.
- `ArtSource/` — File sumber `.blend` buatan tim Design.
- `DevLog/` — Kumpulan screenshot progress pembuatan aset Blender, Mixamo, dan Unity sebagai bukti keaslian karya untuk Dokumentasi PDF.
- `Assets/Art/` — Aset `.fbx`, tekstur `.png`, dan animasi Mixamo.
- `Assets/Data/` — `ScriptableObject` konfigurasi 3 jenis zombie + 1 Easter Egg (`ZombieDataSO`) dan Wave 1–10 (`WaveDataSO`).
- `Assets/Prefabs/` — Prefab Player, Peluru, 3 Zombie, Easter Egg, dan prop Kebun Sawit.
- `Assets/Scenes/` — `MainMenu.unity`, `Game.unity`, dan folder `Sandbox/` untuk testing paralel.
- `Assets/Scripts/` — Script C# modular (`Player/`, `Enemy/`, `Core/`, `UI/`).

---

## Keputusan Teknis Penting
- **Template Render:** 3D Built-in Render Pipeline *(ubah catatan ini jika tim memilih URP)*.
- **Pergerakan & AI:** Menggunakan `Rigidbody` + `Collider` murni (tanpa `NavMeshAgent`) sesuai syarat wajib brief ujian.
- **Animasi:** Menggunakan 1 base proporsi *blocky* humanoid T-Pose agar kompatibel dengan `Avatar: Humanoid` Mixamo pada komponen `Animator`.
- **Pembagian Kerja 4 Orang:**
  - *Design 1:* Karakter Player, Senjata Api, 3 Zombie + Senjata, 1 Easter Egg.
  - *Design 2:* Arena Kebun Sawit Perbatasan (Pohon Sawit Mutasi, Pos Jaga, Pagar, Karung Pupuk Zombix).
  - *Coding 1:* Player TPS (`Rigidbody`, Kamera, Tembak, HP).
  - *Coding 2:* AI Zombie/Easter Egg, `WaveManager` (Wave 1–10), Score, HUD, `SceneManager`, & Scene Integration (`Game.unity`).
