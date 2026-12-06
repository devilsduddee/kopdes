# PRD — +62 Apocalypse

- **Versi:** 1.2
- **Tanggal:** 2026-12-04
- **Status:** Review (Gate 2)
- **Sumber Input:** [01-discovery.md](file:///d:/PM/docs/62-apocalypse/01-discovery.md), [02-opportunity.md](file:///d:/PM/docs/62-apocalypse/02-opportunity.md), [03-scope.md](file:///d:/PM/docs/62-apocalypse/03-scope.md), [project-context.md](file:///d:/PM/docs/62-apocalypse/project-context.md)
- **Skill digunakan:** `prd-writer`

---

## TL;DR

**+62 Apocalypse** adalah game 3D *Third-Person Shooter (TPS) wave-survival* berlatar kebun sawit perbatasan Indonesia yang dibangun di **Unity `2022.3.62f3`** dengan seluruh model 3D *blocky* buatan sendiri di **Blender** dan animasi **Mixamo** untuk Ujian Praktikum Grafik Komputer (GK) PTA 26/27. Player berperan sebagai tentara penjaga perbatasan yang bertahan dari Wave 1 hingga Wave 10 (tamat) melawan 3 jenis zombie lokal (Petani ber-egrek, Warga ber-pisau dapur, Tentara ber-armor & baton stick) serta 1 Easter Egg pelari cepat peledak. PRD ini mengunci perilaku fungsional yang wajib berjalan 100% sesuai janji brief dosen sebelum masuk ke tahap desain UI dan spesifikasi teknis.

---

## 1. Problem Statement

Tim beranggotakan 4 mahasiswa (*2 Design Blender, 2 Coding Unity*) baru pertama kali membuat game bersama dari nol dan harus memenuhi Ujian Praktikum GK PTA 26/27 sebelum awal Januari 2027. Brief ujian mewajibkan 6 syarat teknis keras (`Rigidbody`, `Collider`, input keyboard/mouse, `SceneManager` >= 2 scene, `Animator` >= 2 animasi, serta seluruh model 3D buatan sendiri di Blender tanpa aset internet), harus berbeda dari project praktikum M4–M7 (arena + Danbo), tema tidak boleh sama dengan kelompok lain, dan seluruh fitur yang dirancang di Dokumentasi PDF harus berhasil diimplementasi. Tanpa dokumen kebutuhan fungsional yang tegas, terukur, dan terpotong scope-nya, tim pemula berisiko mengalami *over-scope* di Blender maupun bug integrasi di Unity sehingga game gagal berjalan utuh saat pengumpulan.

---

## 2. Goals

- Memenuhi **100% dari 6 syarat wajib teknis** Ujian Praktikum GK PTA 26/27 beserta keunikan tema "+62 Apocalypse" (kebun sawit perbatasan) di luar format M4–M7.
- Memastikan **seluruh fitur yang tertulis di PRD / Dokumentasi Projek PDF** dapat diimplementasikan hingga selesai oleh tim 4 orang *first-timer* sebelum deadline.
- Menghadirkan *core gameplay loop* TPS survival yang utuh dari `MainMenu`, bertarung dari Wave 1 sampai Wave 10 (Victory), hingga kondisi kalah (*permadeath* ulang dari awal).

---

## 3. Target Users

Karena project ini merupakan tugas kuliah (bukan produk komersial), pihak yang berinteraksi dan menilai produk adalah:

### Dosen & Asisten Lab Penguji GK (Evaluator)
**Description:** Penguji Ujian Praktikum Grafik Komputer PTA 26/27 yang memeriksa project Unity (`.zip`) dan Dokumentasi Projek (PDF).  
**Need:** Melihat kepatuhan terhadap seluruh 6 syarat wajib, orisinalitas aset 3D Blender, keunikan tema dari project M4–M7, serta bukti bahwa semua fitur yang dijanjikan dalam dokumen benar-benar berjalan saat diuji.  
**Context:** Saat evaluasi/pengumpulan dan sesi pengujian demo ujian setelah libur Natal dan Tahun Baru.

### Tim Pengembang & Tester (4 Mahasiswa: 2 Design, 2 Coding)
**Description:** Pembuat game sekaligus penguji internal (*player tester*) selama pengembangan hingga demo.  
**Need:** Daftar requirement yang spesifik, dapat diuji (*testable*), dan bebas fitur ambigu agar pembagian kerja Blender–Mixamo–Unity berjalan paralel tanpa konflik.  
**Context:** Sepanjang ~4 minggu pengerjaan menggunakan Unity `2022.3.62f3`, Blender, Mixamo, dan VCS bawaan Unity.

---

## 4. User Stories

- **US-01 (Navigasi Game):** Sebagai pemain/penguji, saya ingin masuk lewat Main Menu dan memulai permainan ke arena kebun sawit, serta mengulang atau kembali ke menu setelah menang/kalah, agar alur permainan jelas dari awal sampai selesai.
- **US-02 (Kontrol TPS & Senjata Api):** Sebagai pemain, saya ingin menggerakkan karakter tentara secara TPS menggunakan keyboard dan membidik/menembak dengan mouse menggunakan senjata api sejak awal, agar saya bisa langsung mempertahankan diri dari serangan zombie.
- **US-03 (Variasi Zombie Khas +62):** Sebagai pemain, saya ingin menghadapi 3 jenis zombie berbeda (Petani dengan egrek, Warga dengan pisau dapur, dan Tentara berarmor dengan baton stick) yang memiliki kecepatan, ketahanan, dan damage berbeda, agar pertarungan terasa bervariasi sesuai tema kebun sawit Indonesia.
- **US-04 (Easter Egg Kejutan):** Sebagai pemain/penguji, saya ingin sesekali bertemu karakter easter egg yang berlari cepat lalu meledakkan diri dengan damage kecil, agar permainan memiliki momen kejutan yang unik dan menghibur.
- **US-05 (Progresi Wave 1–10, Score & Permadeath):** Sebagai pemain, saya ingin mendapatkan score tiap membunuh zombie, melihat progresi dari Wave 1 hingga menamatkan Wave 10, dan mengulang dari awal jika HP habis, agar ada tantangan bertahan hidup yang jelas.

---

## 5. Functional Requirements

### FR-01 — Navigasi Scene & Menu Utama (`SceneManager`)
**Requirement:** Sistem MUST memiliki minimal 2 scene terpisah yang dikelola menggunakan `SceneManager`: scene `MainMenu` dan scene `Game`. Pada `MainMenu`, sistem MUST menampilkan judul game (`+62 Apocalypse`), ringkasan singkat latar cerita/kontrol `[SHOULD]` (*pupuk pemerintah untuk menekan biaya produksi terkontaminasi **Zat Zombix**, membuat pohon sawit perbatasan bermutasi dan melukai petani hingga memicu wabah zombie*), tombol `Start / Play` (memuat scene `Game`), dan tombol `Quit`.  
**Related User Story:** US-01  
**Acceptance Criteria:**
- Menekan tombol `Play` di `MainMenu` memindahkan aplikasi ke scene `Game` dengan Wave direset ke `1`, Score `0`, dan HP Player penuh.
- Pada layar `Game Over` maupun `Victory` di scene `Game`, tersedia tombol untuk mengulang dari Wave 1 (`Restart`) dan kembali ke `MainMenu`.

### FR-02 — Kontrol Karakter Tentara TPS (`Rigidbody`, `Collider`, Input Keyboard/Mouse)
**Requirement:** Sistem MUST mengendalikan karakter utama (Tentara) dalam sudut pandang Third-Person (TPS) menggunakan komponen `Rigidbody` dan `Collider`, menerima input Keyboard (`WASD` / tombol arah) untuk bergerak dan Mouse untuk mengarahkan pandang/bidikan serta memicu tembakan. Karakter MUST tidak dapat keluar dari batas arena kebun sawit.  
**Related User Story:** US-02  
**Acceptance Criteria:**
- Karakter bergerak ke 4/8 arah relatif kamera/input menggunakan `Rigidbody` saat tombol gerak ditekan.
- Karakter bertabrakan secara fisik (*collision*) dengan pagar batas arena dan batang pohon sawit menggunakan `Collider` (tidak menembus keluar arena).
- Kamera mengikuti posisi karakter dari sudut pandang TPS tanpa terhalang permanen oleh batas luar arena.

### FR-03 — Senjata Api Awal & Mekanik Menembak
**Requirement:** Sistem MUST menyediakan 1 senjata api yang sudah aktif dimiliki karakter Tentara sejak awal permainan. Menekan tombol klik kiri Mouse MUST menembakkan proyektil/serangan ke arah bidikan dengan jeda antar-tembakan (*fire rate cooldown*), tanpa memerlukan sistem *reload* atau pengumpulan peluru.  
**Related User Story:** US-02  
**Acceptance Criteria:**
- Saat wave dimulai, player dapat langsung menembak tanpa perlu mengambil senjata atau menekan tombol ganti senjata.
- Peluru/serangan yang mengenai `Collider` zombie mengurangi HP zombie tersebut sesuai nilai damage senjata player.

### FR-04 — Sistem HP Player, Reset HP per Wave & Permadeath
**Requirement:** Karakter Tentara MUST memiliki atribut Health Points (HP) yang terlihat pada HUD. Saat terkena serangan jarak dekat dari zombie atau ledakan dari Easter Egg, HP player MUST berkurang sesuai damage penyerang. Setiap kali player berhasil menyelesaikan satu wave dan naik ke wave berikutnya, HP player MUST di-reset penuh kembali ke nilai HP maksimum. Jika HP mencapai `<= 0` di tengah wave, permainan MUST berhenti ke status `Game Over`, dan memilih mengulang MUST me-reset progres kembali ke Wave 1 dan Score `0`.  
**Related User Story:** US-05  
**Acceptance Criteria:**
- HP berkurang secara real-time di HUD setiap kali hit valid diterima oleh player.
- Saat seluruh zombie di Wave `N` habis dan Wave `N+1` dimulai, HP player langsung pulih ke 100% HP maksimum dan terbarui di HUD.
- Saat HP `<= 0`, input gerak/tembak berhenti, spawn zombie berhenti, layar `Game Over` muncul dengan Score akhir, dan restart selalu memulai ulang dari Wave 1.

### FR-05 — Tiga Jenis Zombie Khas Kebun Sawit
**Requirement:** Sistem MUST menghadirkan 3 jenis zombie dengan visual aksesoris/senjata, nilai HP, kecepatan gerak, damage serangan, dan poin score yang berbeda:
1. **Zombie Petani:** Membawa **egrek**, HP rendah–sedang, kecepatan sedang, damage sedang.
2. **Zombie Warga:** Membawa **pisau dapur**, HP paling rendah, kecepatan gerak lebih tinggi (*lincah*), damage kecil–sedang.
3. **Zombie Tentara:** Menggunakan **armor** dan membawa **baton stick**, HP paling tinggi (lebih susah dibunuh), kecepatan lebih lambat, damage besar.  
Semua zombie MUST memiliki `Collider` dan bergerak mengejar/menyerang player ketika berada dalam jangkauan serang.  
**Related User Story:** US-03  
**Acceptance Criteria:**
- Ketiga jenis zombie dapat dibedakan secara visual (tekstur/armor/senjata di tangan) dan perilaku (Zombie Tentara butuh tembakan lebih banyak dibanding Petani & Warga; Zombie Warga bergerak lebih cepat).
- Setiap zombie yang HP-nya mencapai `<= 0` dihancurkan/dinonaktifkan dari arena dan menambah Score player.

### FR-06 — Satu Easter Egg Rahasia: Anomali Pantjoro (Pure Anomali Pelari Peledak)
**Requirement:** Sistem MUST menyertakan 1 karakter Easter Egg rahasia (**Anomali Pantjoro** menggendong/memeluk **Tabung Gas Melon 3kg**) yang muncul **1x di setiap wave (Wave 1–10)** sebagai pure anomali kejutan. Karakter ini berlari jauh lebih cepat daripada 3 zombie reguler, **kebal terhadap tembakan senjata player (tidak memiliki HP bar yang bisa habis / tidak bisa dibunuh)**, lalu meledakkan diri saat mendekati player. Ledakan MUST menghilangkan karakter tersebut dan hanya memberikan damage **1 HP** (sekadar bikin kaget tanpa merusak balancing utama).  
**Related User Story:** US-04  
**Acceptance Criteria:**
- Anomali Pantjoro muncul 1x di **setiap wave (`Wave 1–10`)**, berlari sangat cepat (`10.0 m/s`), dan tembakan peluru player tidak membunuhnya (`isInvulnerable = true`).
- Saat mencapai jarak dekat dengan player, Anomali Pantjoro meledak dengan partikel api/asap, langsung hilang dari arena (mengurangi counter wave 1x agar tidak softlock), dan mengurangi tepat **1 HP** player.

### FR-07 — Sistem Wave 1–10 & Kondisi Menang (Tamat)
**Requirement:** Sistem MUST memunculkan zombie secara bertahap dari Wave 1 hingga Wave 10. Jumlah total zombie per wave MUST meningkat seiring bertambahnya nomor wave (dan memperkenalkan variasi jenis zombie secara progresif). Wave berikutnya MUST hanya dimulai setelah seluruh zombie pada wave aktif berhasil dibunuh, disertai pemulihan penuh HP player (`FR-04`). Setelah seluruh zombie pada Wave 10 dikalahkan, sistem MUST memicu status `Victory / Tamat`.  
**Related User Story:** US-05  
**Acceptance Criteria:**
- Wave 1 dimulai otomatis saat masuk scene `Game` (atau setelah jeda hitung mundur singkat beberapa detik).
- Wave `N+1` tidak muncul sebelum jumlah zombie hidup pada Wave `N` mencapai `0`, dan saat transisi ke Wave `N+1` HP player ter-reset penuh.
- Mengalahkan zombie terakhir pada Wave 10 menampilkan layar `Victory / Tamat` berisi total Score akhir.

### FR-08 — Sistem Score & HUD
**Requirement:** Sistem MUST mencatat Score pemain selama satu sesi permainan. Setiap pembunuhan zombie MUST menambah Score sesuai tipe zombie yang dikalahkan. HUD dalam scene `Game` MUST menampilkan minimal: HP Player, Wave aktif (`Wave X / 10`), dan Score saat ini.  
**Related User Story:** US-05  
**Acceptance Criteria:**
- Score bertambah segera setelah zombie mati dan langsung terlihat berubah di HUD.
- Nilai HP, Wave, dan Score terbaca jelas tanpa menutupi area bidik utama di tengah layar.

### FR-09 — Animasi Karakter (`Animator` + Mixamo)
**Requirement:** Karakter utama dan zombie MUST menggunakan komponen Unity `Animator` dengan minimal 2 klip animasi berbeda yang berasal dari Mixamo (direkomendasikan: `Idle`, `Run/Walk`, dan `Attack/Shoot`), serta bertransisi sesuai status pergerakan atau serangan.  
**Related User Story:** US-02, US-03  
**Acceptance Criteria:**
- Player dan zombie menampilkan perubahan animasi saat diam/berjalan vs menyerang/menembak yang dikontrol oleh parameter `Animator` melalui script.

### FR-10 — Arena Kebun Sawit Perbatasan & Kepatuhan Aset Blender 3D
**Requirement:** Arena permainan MUST menggambarkan lingkungan **kebun/hutan sawit perbatasan negara** (pohon sawit bermutasi, pos jaga/patok batas, pagar pembatas arena) dengan gaya visual *blocky simple* bertekstur. Seluruh aset model 3D (karakter, zombie, senjata api, egrek, pisau dapur, baton stick, easter egg, dan lingkungan) MUST dibuat sendiri di Blender tanpa menggunakan model 3D dari internet.  
**Related User Story:** US-02, US-03  
**Acceptance Criteria:**
- Seluruh file model 3D di folder project Unity berasal dari ekspor Blender buatan tim sendiri (dapat ditunjukkan file `.blend` / sumbernya saat pemeriksaan dosen) dan jelas berbeda dari project M4–M7 (arena + Danbo).

---

## 6. Non-Functional Requirements

- **NFR-01 (Compatibility & Submission Format):** Game MUST berjalan di **Unity `2022.3.62f3`** untuk kontrol Keyboard + Mouse, dan struktur folder project MUST siap dikompres `.zip` tanpa folder `Library`, `Temp`, `Logs`, dan `obj`.
- **NFR-02 (Compliance Aset & Animasi):** 100% model 3D wajib orisinal buatan Blender tim; animasi boleh diambil dari Mixamo sesuai izin eksplisit pada brief ujian GK.
- **NFR-03 (Reliability & Anti-Softlock):** Tidak boleh ada zombie yang terjebak permanen di luar pagar arena sehingga Wave tidak pernah selesai, dan game tidak boleh mengalami *null-reference error* yang menghentikan gameplay dari Wave 1 sampai Wave 10.
- **NFR-04 (Maintainability untuk Tim Pemula):** Script C# MUST mengikuti prinsip tanggung jawab tunggal yang ringkas agar mudah dipahami, di-debug, dan tidak memicu konflik file saat dikerjakan paralel oleh 2 Coding dan 2 Design lewat VCS bawaan Unity.
- **NFR-05 (Performance):** Frame rate tetap stabil dan responsif pada laptop standar mahasiswa/lab saat wave puncak (Wave 10). Target FPS numerik spesifik: `TBD`.

---

## 7. Scope

### In Scope
- 2 Scene utama (`MainMenu`, `Game`) dengan transisi via `SceneManager`.
- Karakter Tentara TPS (`Rigidbody`, `Collider`, 1 senjata api dari awal, peluru cooldown tanpa reload, HP, permadeath ulang Wave 1).
- Arena kebun sawit perbatasan berpagar dengan aset 100% buatan Blender (*blocky* bertekstur).
- 3 Jenis Zombie (Petani + egrek, Warga + pisau dapur, Tentara armor + baton stick) + 1 Easter Egg (lari cepat meledak damage kecil).
- Wave Spawner 1–10 hingga kondisi Victory/Tamat, Score, dan HUD dasar.
- Animasi Mixamo via `Animator` (minimal 2–3 klip dasar).
- `[SHOULD]` Teks cerita singkat latar mutasi sawit di `MainMenu` dan efek partikel/SFX sederhana (jika diizinkan aturan audio course).

### Out of Scope
- Sistem ganti senjata, beli/upgrade senjata, sistem *reload* & batas amunisi, serta drop item *healing*.
- Cutscene animasi 3D pembuka, multi-map, atau area bangunan interior yang bisa dimasuki.
- Sistem multiplayer, leaderboard online, dan save/load progress di tengah wave.
- Perilaku AI *pathfinding* kompleks yang membentur aturan pergerakan `Rigidbody`.

---

## 8. Asumsi & Pertanyaan Terbuka

- `[ASUMSI]` Pemicu Easter Egg diset muncul otomatis di wave tertentu (misal Wave 5 & Wave 8) agar minim tambahan sistem interaksi; dapat diganti pemicu objek tembak jika tim menghendaki.
- `[ASUMSI]` Angka balancing pada lampiran di bawah masih bersifat perkiraan awal dan wajib disesuaikan saat *playtest* di Unity.
- `[PERTANYAAN]` Format resmi **Dokumentasi Projek (PDF)** dari course GK belum keluar — pastikan struktur PRD & Spec ini mudah dipindahkan ke format tersebut saat rilis.
- `[PERTANYAAN]` Apakah pemakaian SFX audio bebas royalti dari internet diperbolehkan oleh dosen/aslab (mengingat brief hanya melarang model 3D dari internet)?

---

## 9. Lampiran (Referensi Awal Tim)

### A. Matriks Kepatuhan 6 Syarat Wajib Brief GK
| No | Syarat Wajib Brief | Pemenuhan di PRD |
|---|---|---|
| 1 | Semua aset 3D buatan sendiri (Blender), bukan internet | `FR-10`, `NFR-02` |
| 2 | Menggunakan `Rigidbody` untuk pergerakan | `FR-02` (dan gerak entitas terkait) |
| 3 | Menggunakan `Collider` | `FR-02`, `FR-03`, `FR-05` |
| 4 | Menggunakan input keyboard/mouse | `FR-02`, `FR-03` |
| 5 | `SceneManager` minimal 2 scene | `FR-01` (`MainMenu` & `Game`) |
| 6 | Minimal 2 animasi + `Animator` (sendiri / Mixamo) | `FR-09` (Mixamo via `Animator`) |

### B. Parameter Entitas & Wave (Hasil Kalibrasi Playtest Unity)

| Entitas | Peran / Senjata | Kecepatan | HP Awal | Damage | Score |
|---|---|---|---|---|---|
| **Player (Tentara)** | Senjata Api Awal | Sedang (`6.2`) | `100` | `25` / tembakan | - |
| **Zombie Petani** | Egrek | Sedang (`3.2`) | `125` (5 hit) | `10` | `+100` |
| **Zombie Warga** | Dodos Sawit | Cepat (`4.5`) | `75` (3 hit) | `8` | `+100` |
| **Zombie Tentara** | Armor + Riot Shield + Baton Stick | Lambat (`2.3`) | `250` (10 hit) | `20` | `+250` |
| **Anomali Pantjoro *(Easter Egg)*** | Tabung Gas Melon 3kg (Pure Anomali) | Sangat Cepat (`10.0`) | **Kebal** *(tidak bisa di-hit kill)* | **`1`** *(kejutan/bikin kaget)* | `0` |

> **Catatan Progresi Wave 1–10:** Wave 1–2 didominasi Zombie Petani & Warga dalam jumlah kecil (`5–6` zombie reguler) agar mudah diuji; Zombie Tentara Berarmor mulai muncul di Wave 3 ke atas; **Anomali Pantjoro** muncul 1x sebagai pure anomali kejutan di **setiap wave (Wave 1–10)**; jumlah zombie reguler meningkat bertahap hingga Wave 10 (`24` zombie reguler + `1` Anomali).

---

## Changelog
| Versi | Tanggal | Perubahan | Alasan |
|---|---|---|---|
| 1.0 | 2026-12-04 | Rilis draf awal PRD | Hasil Tahap 3 (Define) |
| 1.1 | 2026-12-04 | Tambah aturan **HP player di-reset penuh setiap naik wave** pada `FR-04` dan `FR-07` | Request Lead PM agar tingkat kesulitan tetap ramah saat bermain & demo hingga Wave 10 |
| 1.2 | 2026-12-04 | Lengkapi alur lore penyebab mutasi pada `FR-01` (**pupuk pemerintah terkontaminasi Zat Zombix untuk menekan biaya produksi**) | Permintaan Lead PM untuk memperjelas latar cerita "+62 Apocalypse" |
| 1.3 | 2026-12-06 | Kalibrasi HP zombie & penguncian **Anomali Pantjoro** (`Speed 10.0`, **kebal tembakan**, `Damage = 1`, muncul 1x **setiap wave 1–10**) serta senjata Dodos/Riot Shield | Hasil playtest & arahan Lead PM di Unity |
