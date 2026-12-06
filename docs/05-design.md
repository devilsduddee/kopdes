# 05 - Design Direction (World, Character Style & UI/HUD): +62 Apocalypse

- **Versi:** 1.2
- **Tanggal:** 2026-12-04
- **Status:** Review
- **Sumber Input:** [04-prd.md](file:///d:/PM/docs/62-apocalypse/04-prd.md), [03-scope.md](file:///d:/PM/docs/62-apocalypse/03-scope.md), [project-context.md](file:///d:/PM/docs/62-apocalypse/project-context.md), serta arahan Lead PM (fokus gambaran *world* dan *style* karakter apokaliptik)
- **Skill digunakan:** `ui-ux-pro-max` *(Catatan: `design-md` tidak dipakai karena project ini tidak memakai aset Stitch)*

---

## 1. TL;DR

Dokumen ini merumuskan panduan visual **+62 Apocalypse** untuk tim 2 Design (Blender) dan 2 Coding (Unity): dunia permainan berlatar **kebun sawit perbatasan yang suram dan bermutasi** pada waktu senja berkabut, dipadukan dengan gaya karakter **blocky simple bertekstur kotor/apokaliptik** agar tetap seram sekaligus kompatibel dengan *auto-rigging* Mixamo. Untuk antarmuka (`MainMenu` & HUD TPS), riset `ui-ux-pro-max` merekomendasikan tipografi tebal bergaya aksi (**Russo One** + **Chakra Petch**) serta HUD gelap berkontras tinggi (`>= 4.5:1`) yang diadaptasi ke palet hijau militer, kuning peringatan perbatasan, dan merah bahaya. Tahap berikutnya membutuhkan konfirmasi arah visual ini sebelum kita menyusun diagram teknis di `06-spec.md`.

---

## 2. Konteks dan Alasan (Hasil Riset `ui-ux-pro-max` & Adaptasi)

Berdasarkan pencarian `ui-ux-pro-max` (`--design-system`, `--domain color`, `--domain typography`, `--domain ux`):
- **Pattern & Style:** Untuk game 3D aksi/survival (`3D & Hyperrealism` pada skala *stylized blocky*), UI harus menjaga ruang pandang tengah layar tetap bersih agar pemain fokus pada aksi TPS, menggunakan tipografi tegas (**Russo One** untuk judul/angka HUD & **Chakra Petch** untuk label/teks informasi — keduanya font Google gratis yang mudah diimpor ke Unity *TextMeshPro*).
- **Adaptasi Palet Warna:** `ui-ux-pro-max` mengembalikan palet dasar gaming gelap (`#0F0F23`, `#E2E8F0`, `#EF4444`) dengan aksen neon ungu (`#7C3AED`) untuk nuansa sci-fi/esports. Karena **+62 Apocalypse** berlatar kebun sawit perbatasan Indonesia yang berlumpur dan suram, kita mempertahankan **struktur kontras tinggi dan warna bahaya `#EF4444`**, lalu mengadaptasi warna aksennya menjadi **Hijau Militer/Sawit** dan **Kuning Peringatan Karantina** agar selaras dengan dunia game.
- **Aturan UX Prioritas:** Kontras teks HUD terhadap latar kebun sawit wajib `>= 4.5:1` (pakai panel backdrop semi-transparan gelap di belakang HP, Wave, dan Score agar angka tidak menyatu dengan daun/tanah).

---

## 3. Detail: Gambaran World (Kebun Sawit Perbatasan)

### 3.1. Atmosfer & Pencahayaan (Nuansa Apocalypse +62)
Agar terasa mencekam tanpa membebani 2 orang Design untuk memodelkan kota besar atau efek berat:
- **Waktu & Cuaca:** **Senja Menjelang Malam / Mendung Kelabu** — matahari rendah berwarna jingga pucat/kotor (*Directional Light* intensitas sedang, bayangan agak panjang).
- **Kabut Apokaliptik (*Unity Fog*):** Aktifkan kabut tipis berwarna hijau-abu gelap (`#1E2620`) di pengaturan *Lighting* Unity. Selain menciptakan suasana horor hutan sawit, kabut menyembunyikan area kosong di luar pagar batas arena secara alami.
- **Titik Fokus Cahaya:** 1–2 *Point Light* berwarna kuning hangat redup dipasang di **Pos Jaga Perbatasan** (lokasi start Player), memberi kontras antara zona aman awal dan rimba sawit yang gelap.

### 3.2. Tata Letak Arena (Map Top-Down Konseptual)
Arena dirancang berbentuk **persegi luas tertutup (`100m × 100m`)** — cukup lega untuk berlari menghindar di mode TPS dan menata banyak pohon sawit/properti, namun tetap terhubung ke 4 titik spawn di sisi luar kebun.

```mermaid
flowchart TB
    subgraph ARENA["Arena Kebun Sawit Perbatasan (Pagar Kawat & Patok Batas Collider)"]
        direction TB
        S1["Titik Spawn Utara<br/>(Celah Semak Sawit)"]
        S2["Titik Spawn Barat<br/>(Tumpukan Kayu Sawit)"]
        S3["Titik Spawn Timur<br/>(Sisi Jalan Tanah)"]
        S4["Titik Spawn Selatan<br/>(Belakang Kebun)"]

        POS["Pos Jaga Perbatasan +62<br/>(Area Spawn Awal Player + Point Light)"]
        P1["Sebaran Pohon Sawit Mutasi<br/>(Cover & Rintangan Statis)"]
        P2["Drum Karatan / Tumpukan Ban / Karung Pasir<br/>(Properti Lokal Pendukung)"]

        S1 -.-> P1
        S2 -.-> POS
        S3 -.-> P2
        S4 -.-> P1
    end
```

### 3.3. Daftar Aset Lingkungan Blender (100% Buatan Sendiri, Blocky Bertekstur)
Semua aset lingkungan berupa **objek statis** (tanpa tulang/animasi) dengan tekstur *pixelated/painted* berkesan lapuk, berlumut, dan berkarat:
1. **Pohon Sawit Bermutasi (2 Varian Utama):**
   - *Varian Normal/Layu:* Batang *blocky* bersusun/bersisik cokelat tua + pelepah daun hijau tua kusam.
   - *Varian Sumber Mutasi:* Batang memiliki **retakan & urat getah menyala (hijau toksik/ungu gelap)** sebagai pengingat visual penyebab wabah petani.
2. **Pos Jaga Perbatasan (Landmark Utama):**
   - Pondok jaga sederhana dari papan kayu/seng berkarat, atap miring, dan plang tulisan lokal seperti `"POS PERBATASAN RI - ZONA KARANTINA"` (tekstur 2D di Blender/Unity).
3. **Pagar & Pembatas Arena:**
   - Patok beton berlumut + pagar kawat/kayu palang + gulungan kawat/karung pasir yang membentuk dinding *Collider* keliling arena.
4. **Tanah & Properti Kecil (Opsional Pemoles):**
   - Permukaan tanah berlumpur/rumput liar bertekstur tidak rata secara visual (warna campur cokelat tanah & lumut hijau tua), ditambah 1–2 properti khas seperti drum minyak berkarat, gerobak sawit rusak, dan **tumpukan karung pupuk subsidi bertuliskan `"PUPUK +62 (ZAT ZOMBIX)"`** di dekat Pos Jaga / pangkal pohon sawit mutasi sebagai *visual storytelling* asal wabah tanpa perlu cutscene 3D.

### 3.4. Dua Skenario Pembuatan World (Unity Assembly vs Blender Full-Map)
Karena tim masih menentukan alur terbaik antara merakit arena di Unity atau langsung menyusun keseluruhan world di Blender, berikut dua skenario yang disiapkan:

| Aspek | Skenario A: **Modular di Blender, Rakit di Unity** *(Rekomendasi)* | Skenario B: **Susun Utuh di Blender, Ekspor 1 Map ke Unity** |
|---|---|---|
| **Alur Kerja Design** | Buat prop terpisah (*Pohon Sawit A/B*, *Pos Jaga*, *Segmen Pagar*, *Drum*) lalu ekspor per aset `.fbx`. | Susun tanah, seluruh pohon, pagar, dan pos jaga jadi satu komposisi map di Blender, lalu ekspor ke `.fbx` (atau per grup objek). |
| **Alur Kerja Coding / Unity** | Jadikan tiap prop menjadi **Prefab Unity** dengan `BoxCollider`/`CapsuleCollider` yang rapi, lalu tata di *Scene* atau pakai *Unity Terrain/Plane* + sebar pohon. | Impor map ke Unity, pasang `Collider` pada tiap objek/dinding batas, dan sesuaikan *Transform/Scale* agar proporsional dengan karakter. |
| **Kelebihan** | - Sangat mudah menggeser posisi pohon jika kamera TPS terhalang atau zombie tersangkut.<br>- Ukuran file lebih ringan (instancing prefab).<br>- Mengurangi risiko *MeshCollider* error pada `Rigidbody`. | - Tim Design langsung melihat komposisi visual dunia secara utuh di Blender sebelum masuk Unity.<br>- Di Unity cukup taruh 1 aset map besar, lebih cepat di bagian layout awal. |
| **Risiko & Titik Hati-Hati** | `[RISIKO]` Membutuhkan koordinasi agar posisi akhir di scene Unity tidak bentrok dengan VCS (hanya 1 orang menata map di scene). | `[RISIKO]` Jika posisi pohon terlalu rapat untuk `Rigidbody` atau skala keliru, harus bolak-balik edit di Blender.<br>- **Wajib** pisahkan *child mesh* di ekspor `.fbx` supaya `Collider` tetap per pohon/pagar (hindari 1 *MeshCollider* raksasa untuk seluruh arena). |

---

## 4. Detail: Style Karakter & Senjata (Blocky Apocalypse + Mixamo-Ready)

### 4.1. Aturan Desain Karakter untuk 2 Design (Blender → Mixamo)
Agar tetap *blocky simple* namun terlihat apokaliptik dan **100% lolos auto-rigging Mixamo**:
- **Proporsi Humanoid Standar:** Setiap karakter (Player, 3 Zombie, Easter Egg) dibuat dari **1 base template humanoid *blocky*** dalam pose **T-Pose / A-Pose simetris** (kepala, leher singkat, badan, lengan atas-bawah dengan siku sedikit menekuk/lurus jelas, paha-betis-kaki terpisah). Jangan menempelkan lengan ke badan!
- **Kesan Apocalypse lewat Tekstur & Aksesoris:** Karena bentuknya *blocky*, nuansa kiamat dimunculkan lewat **tekstur kotor** (noda lumpur, darah kering gelap, baju robek, warna kulit zombie hijau pucat/keabuan, mata menyala/kosong) dan **aksesoris kepala/baju/senjata** yang jelas siluetnya dari kamera TPS.
- **Senjata Terpisah:** Senjata api, egrek, pisau dapur, dan baton stick dibuat sebagai **file/mesh terpisah** di Blender (tidak digabung ke mesh tubuh) agar mudah ditempelkan ke tulang tangan kanan (*hand socket*) di Unity.

### 4.2. Panduan Visual 5 Karakter

| Karakter | Peran & Nuansa Visual | Ciri Siluet & Tekstur Pembeda (Dari Belakang/TPS) | Senjata / Efek |
|---|---|---|---|
| **Player: Tentara Perbatasan** | Tegas, siaga, lusuh bertempur | Seragam loreng hijau tua TNI/militer kotor lumpur, **helm tempur atau baret**, rompi pelindung sederhana di dada/punggung | **1 Senjata Api** (senapan taktis *blocky* hitam-abu gelap) |
| **Zombie 1: Petani Sawit** | Korban pertama mutasi sawit | Kulit hijau keabuan dengan noda getah mutasi di lengan/dada, kaos petani robek + celana kerja gelap + **topi caping / topi sawit *blocky*** | **Egrek** (galah panjang melengkung di ujungnya — siluet paling tinggi/unik) |
| **Zombie 2: Warga Sekitar** | Cepat, lincah, panik | Kulit pucat kusam, baju warga harian berantakan (misal kaos oblong sobek / sarung atau celana pendek kotor), postur sedikit lebih ramping | **Pisau Dapur** *blocky* mengilap kusam/bercak merah |
| **Zombie 3: Tentara Terinfeksi** | Berat, keras, berbahaya | Seragam loreng gelap terbakar/sobek, memakai **armor bahu, pelat dada tebal, & helm baja gelap** (tampak jauh lebih gemuk/berkotak dari yang lain) | **Baton Stick** hitam polisi/militer |
| **Easter Egg: Anomali Pantjoro (Pure Anomali)** | Kejutan cepat & komedi +62 (1x tiap wave 1–10) | Sosok anomal bertubuh hijau terang dengan kepala merah polos yang **menggendong/memeluk Tabung Gas Melon 3kg hijau berlabel di dada**, berlari sangat cepat (`10.0`), dan **tanpa HP bar (kebal tembakan)** | **Ledakan Tabung Gas** (partikel api/asap + hilang, **damage kejutan `1 HP`**) |

> `[PERTANYAAN]` Apakah usulan tampilan Easter Egg membawa tabung gas 3kg / petasan cocok dengan selera tim, atau tim design sudah punya ide bentuk kostum rahasia sendiri?

---

## 5. Design Tokens, Palet Warna & Tipografi UI

### 5.1. Palet Warna (Adaptasi `ui-ux-pro-max` ke Tropical Apocalypse)

| Token / Role | Hex | Penggunaan di Game & UI |
|---|---|---|
| `color.background` | `#0F1412` | Latar belakang panel menu, overlay Game Over / Victory, backdrop HUD |
| `color.surface` | `#1A221E` | Kartu info kontrol, container badge Wave & Score |
| `color.primary` | `#4D7C0F` | Warna identitas militer/hutan sawit (tombol sekunder, border aksen) |
| `color.accent` | `#EAB308` | Kuning peringatan karantina/perbatasan — tombol utama (`MULAI BERTAHAN`), teks Wave aktif |
| `color.on-accent` | `#0F1412` | Teks di atas tombol kuning (kontras sangat tinggi) |
| `color.foreground` | `#F8FAFC` | Teks utama judul, angka Score, petunjuk kontrol |
| `color.muted-foreground` | `#94A3B8` | Teks lore/subjudul pendukung |
| `color.danger` | `#EF4444` | HP Bar Player, indikator terkena hit (*damage vignette*), tombol keluar / status Game Over |
| `color.success` | `#22C55E` | Indikator HP penuh saat reset antar-wave & status Victory Wave 10 |

### 5.2. Tipografi (Dari `ui-ux-pro-max` — Google Fonts untuk Unity `TextMeshPro`)
- **Heading / Display:** **Russo One** — Dipakai untuk judul `+62 APOCALYPSE`, angka besar `WAVE 1 / 10`, `SCORE`, `GAME OVER`, dan `VICTORY`.
- **Body / Label:** **Chakra Petch** (Weight 500/600/700) — Dipakai untuk teks cerita singkat, panduan kontrol (`WASD` / `Mouse`), label tombol, dan angka HP.

---

## 6. Tata Letak Layar UI & HUD (Komponen Standar Unity UI / TMP)

Gunakan komponen bawaan **Unity Canvas (`Scale With Screen Size`, 1920×1080 reference)** dan **TextMeshPro** (hindari sistem UI custom yang rumit):

```mermaid
flowchart LR
    MM["Scene: MainMenu<br/>- Judul: +62 APOCALYPSE<br/>- Teks Lore Singkat + Kontrol<br/>- Tombol: MULAI / KELUAR"] -->|SceneManager.LoadScene| HUD["Scene: Game (HUD Aktif)<br/>- Kiri Atas: HP Bar + Angka (100/100)<br/>- Atas Tengah: WAVE X / 10<br/>- Kanan Atas: SCORE<br/>- Tengah Layar: Crosshair Bidik"]
    HUD -->|HP <= 0| GO["Panel Overlay: GAME OVER<br/>- Score Akhir & Wave Tercapai<br/>- Tombol: ULANG DARI WAVE 1 / MENU"]
    HUD -->|Wave 10 Selesai| VIC["Panel Overlay: SELAMAT / TAMAT!<br/>- Total Score Akhir<br/>- Tombol: MAIN LAGI / MENU"]
```

- **Main Menu (`MainMenu.unity`):**
  - Latar belakang bisa berupa gambar tangkapan layar (*screenshot*) kebun sawit atau kamera diam menyorot arena sawit gelap dengan kabut (lebih keren & gratis dari model yang sudah dibuat!).
  - Panel kiri/tengah berisi judul **+62 APOCALYPSE**, 2–3 baris ringkasan cerita (*"Demi menekan biaya produksi, pupuk subsidi di kebun sawit perbatasan terkontaminasi Zat Zombix. Sawit bermutasi, wabah menyebar—bertahanlah hingga Wave 10!"*), daftar tombol kontrol (`WASD`: Gerak, `Mouse`: Bidik, `Klik Kiri`: Tembak), dan tombol besar **MULAI** serta **KELUAR**.
- **HUD In-Game (`Game.unity`):**
  - **Kiri Atas:** Bar HP berwarna merah/hijau di dalam kotak gelap semi-transparan (`rgba(15, 20, 18, 0.8)`), menampilkan ikon hati/palang sederhana + angka `HP: 100 / 100`. Saat naik wave dan HP reset penuh, beri kilatan teks singkat `"WAVE SELESAI! HP PULIH"` selama ~2 detik agar player langsung sadar darahnya kereset.
  - **Atas Tengah:** Badge gelap tegas bertuliskan `WAVE 1 / 10` (warna aksen kuning `#EAB308`).
  - **Kanan Atas:** Angka `SCORE: 0000` dengan font `Russo One`.
  - **Tengah Layar:** Crosshair/titik bidik putih tipis dengan *outline* hitam agar selalu terlihat di latar sawit gelap maupun langit senja.

---

## 7. Checklist UX & Aksesibilitas (`ui-ux-pro-max`)

- [ ] **Kontras Teks HUD >= 4.5:1:** Semua teks HUD memakai warna `#F8FAFC` atau `#EAB308` di atas panel gelap (`#0F1412` opacity 80%) — jangan taruh teks polos langsung di atas dedaunan sawit tanpa backdrop/shadow.
- [ ] **Ukuran Area Klik Nyaman:** Tombol di Main Menu, Game Over, dan Victory minimal tinggi `48px` (pada Canvas 1080p) dengan jarak antar tombol >= `16px`.
- [ ] **Feedback State Jelas:** Tombol memiliki *Hover / Pressed color tint*; saat player terkena hit zombie, tampilkan kilatan vignette merah tipis di pinggir layar (atau teks HP berkedip); saat naik wave, tampilkan notifikasi `WAVE X` + info HP pulih.
- [ ] **No Emoji as UI Icons:** Gunakan shape sederhana atau sprite ikon buatan sendiri/TMP bawaan, bukan karakter emoji.
- [ ] **Kunci Kursor Saat Main & Lepas Saat Menu:** Saat bermain di `Game`, kursor dikunci (`CursorLockMode.Locked` atau terarah); saat `Game Over` / `Victory` muncul, kursor wajib dibuka kembali (`CursorLockMode.None`, `visible = true`) agar pemain bisa klik tombol `Restart` / `Main Menu`! *(Ini jebakan paling sering bikin game Unity gagal diuji saat demo).*

---

## 8. Out of Scope (Tahap Design)

Dokumen `05-design.md` ini **tidak** mencakup:
- Struktur script C#, nama kelas, alur data `Animator` parameter, atau arsitektur prefab/folder Unity (dibahas di `06-spec.md`).
- Pembuatan file tekstur final maupun file `.blend` / `.unity` di workspace PM ini.
- Desain menu *Settings* lanjutan (slider volume, keybinding custom, grafik quality picker).

---

## Changelog
| Versi | Tanggal | Perubahan | Alasan |
|---|---|---|---|
| 1.0 | 2026-12-04 | Rilis draf awal dokumen design | Hasil Tahap 4 (Design) via `ui-ux-pro-max` |
| 1.1 | 2026-12-04 | Tambah bagian **3.4. Dua Skenario Pembuatan World (Unity vs Blender)** | Permintaan Lead PM untuk menyediakan opsi assembly map di Unity vs full layout di Blender |
| 1.2 | 2026-12-04 | Tambahkan detail lore **pupuk pemerintah terkontaminasi Zat Zombix** pada teks `MainMenu` dan usulan prop karung pupuk di kebun sawit | Penambahan alur cerita penyebab mutasi sawit dari Lead PM |
