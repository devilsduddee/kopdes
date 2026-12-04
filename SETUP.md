# Panduan Setup Repo Unity & Submission: +62 Apocalypse

Ikuti panduan ini berurutan pada **Hari ke-1** agar tim 4 orang (2 Design + 2 Coding) bisa langsung kerja paralel tanpa konflik file atau salah versi Unity.

---

## 1. Persiapan Versi Unity (Wajib Sama Semua Laptop)
1. Install **Unity Hub**.
2. Install Editor versi **tepat `2022.3.62f3`** (sesuai syarat brief Ujian Praktikum GK). *Jangan memakai versi Unity 6 atau 2023 agar file project & `.meta` tidak rusak.*
3. Buat project baru bernama `62-Apocalypse-Unity` menggunakan template **3D (Built-in Render Pipeline)** *(rekomendasi: lebih ringan dan material Blender langsung terbaca; catat di `README.md` jika tim memutuskan pakai 3D URP)*.

---

## 2. Menyalin Paket Handoff & Dokumen PM ke Repo Unity (Dipilah Biar Nggak Penuh)
Salin **hanya file yang dibutuhkan untuk eksekusi Unity** dari `d:\PM\docs\62-apocalypse\` ke **root folder** project Unity kamu (sejajar dengan `Assets/`, **BUKAN di dalam `Assets/`**):

### A. Masuk ke Root Repo Unity (`62-Apocalypse-Unity/`)
1. Salin `handoff/AGENTS.md` → `AGENTS.md` (di root repo Unity)
2. Salin `handoff/README.md` → `README.md` (di root repo Unity)
3. Salin `handoff/.gitignore` → `.gitignore` (di root repo Unity)
4. Salin `handoff/SETUP.md` → `SETUP.md` (opsional di root repo Unity sebagai panduan tim)
5. Buat folder `docs/` di root repo Unity, dan masukkan **cukup 4 dokumen eksekusi saja**:
   - `04-prd.md`
   - `05-design.md`
   - `06-spec.md`
   - `07-vibe-rules.md`
   *(Catatan: `01-discovery.md`, `02-opportunity.md`, `03-scope.md`, dan `project-context.md` **tidak perlu masuk repo Unity** — simpan di workspace PM untuk bahan menyusun Dokumentasi Projek PDF).*
6. Buat folder `DevLog/` di root repo Unity untuk mengumpulkan **screenshot bukti langkah pembuatan** per anggota.

### B. Khusus Pegangan Tim Blender (Tidak Wajib Masuk Repo Unity)
- Berikan `handoff/BLENDER-MIXAMO-CHECKLIST.md` + salinan `05-design.md` ke 2 orang Design.
- File mentah `.blend` cukup disimpan di folder kerja Design / Google Drive tim Design (atau di `ArtSource/` di luar `Assets/` jika ingin di-backup). Yang wajib masuk ke repo Unity (`Assets/Art/`) **hanya hasil ekspor `.fbx` + tekstur `.png`**.

> **Peringatan:** Pastikan **TIDAK ADA** file `.md`, `.blend`, atau gambar screenshot `DevLog/` di dalam folder `Assets/` agar Unity tidak membuat `.meta` untuk dokumen dan ukuran build tetap kecil.

---

## 3. Pengaturan Wajib Unity Editor (Sebelum Commit Pertama)
Lakukan langkah ini pada 1 laptop sebelum di-push pertama kali ke Git / Unity Version Control:

1. **Aktifkan Serialisasi Aman VCS:**
   - Buka `Edit → Project Settings → Editor`.
   - Set **Version Control Mode** → `Visible Meta Files`.
   - Set **Asset Serialization Mode** → `Force Text`.
2. **Buat Struktur Folder Dasar di `Assets/`:**
   - `Art/Characters`, `Art/Weapons`, `Art/Environment`, `Art/Animations`
   - `Data`, `Fonts`, `Prefabs/Zombies`, `Prefabs/Environment`
   - `Scenes/Sandbox`, `Scripts/Player`, `Scripts/Enemy`, `Scripts/Core`, `Scripts/UI`
3. **Install TextMeshPro & Font:**
   - Buka `Window → TextMeshPro → Import TMP Essential Resources` (klik Import).
   - Unduh font **Russo One** dan **Chakra Petch** (Google Fonts `.ttf`), taruh di `Assets/Fonts/`, lalu buat *TMP Font Asset* (`Klik kanan font → Create → TextMeshPro → Font Asset`).
4. **Daftarkan Scene di Build Settings:**
   - Buat 2 scene awal di `Assets/Scenes/`: `MainMenu.unity` dan `Game.unity`.
   - Buka `File → Build Settings`, masukkan **`MainMenu` di index `0`** dan **`Game` di index `1`**.
5. **Setup Tag Wajib:**
   - Di Inspector (`Tag → Add Tag...`), buat minimal tag: `Player`, `Zombie`, `Bullet`, `Environment`.

---

## 4. Smoke Test & Aturan Wajib Screenshot Bukti Sendiri
1. **Tes VCS 4 Orang:** Semua anggota *clone/pull* repo, lalu buat 1 file dummy di folder masing-masing (`Scenes/Sandbox/Test_Nama.unity` atau `Art/...`) dan uji *pull/push* tanpa menyentuh `Game.unity`.
2. **Tes Blender → Mixamo → Unity:** 2 Design membuat 1 prototipe karakter *blocky* T-Pose, unggah ke Mixamo, unduh `Idle` + `Run`, impor ke Unity (`Rig: Humanoid`), dan pastikan animasi jalan di `Animator`.
3. **Wajib Screenshot (SS) Setiap Langkah ke `DevLog/`:**
   Agar terlihat jelas di **Dokumentasi Projek (PDF)** bahwa seluruh aset & kode dibuat sendiri (bukan ambil dari internet):
   - **2 Design:** SS tampilan *Edit Mode/Wireframe* Blender, SS saat *texturing*, dan SS saat *auto-rig* di Mixamo (simpan misal `DevLog/01-design-petani-blender.png`).
   - **2 Coding:** SS Inspector `Rigidbody` & `Collider`, SS *Animator Controller*, SS `Build Settings` (`MainMenu` + `Game`), SS test scene `Sandbox`, dan SS gameplay tiap milestone (`Wave 1`, `Easter Egg`, `Wave 10 Victory`, `Game Over`).

---

## 5. Cara Mengumpulkan Tugas ke Google Drive (Submission Ujian GK)
1. Pastikan seluruh 6 syarat wajib ujian sudah lolos uji dari `MainMenu` sampai `Victory Wave 10` & `Game Over`.
2. **Salin** seluruh folder `62-Apocalypse-Unity` ke folder sementara baru (misal `62-Apocalypse-Submission/`), **JANGAN hapus langsung dari repo kerja utama**.
3. Di dalam folder salinan tersebut, **HAPUS folder berikut** agar ukuran `.zip` kecil (sesuai instruksi brief):
   - `Library/`
   - `Temp/`
   - `Logs/`
   - `obj/`
   - *(Opsional: `DevLog/` dan `ArtSource/` boleh tetap disertakan sebagai bukti tambahan atau dipindah ke lampiran PDF jika ukuran `.zip` perlu lebih kecil; yang penting `Assets/`, `Packages/`, dan `ProjectSettings/` **JANGAN dihapus**!)*
4. Kompres folder salinan menjadi `.zip`.
5. Upload `.zip` dan **Dokumentasi Projek (PDF)** ke Google Drive dengan akses **"Siapa saja yang memiliki link"**, lalu submit link-nya ke course GK.
