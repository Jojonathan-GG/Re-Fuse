# Game Design Document & Technical Specification (Unity 3D Edition)
**Referensi Utama:** *ReStory: Chill Electronics Repairs*  
**Target Engine:** Unity 3D (2022.3 LTS atau Unity 6) — Universal Render Pipeline (URP)  
**Genre:** Cozy 3D Electronics Repair Simulation / Visual Novel  
**Platform:** PC (Windows / macOS)  
**Setting:** Tokyo, Pertengahan Tahun 2000-an (Estetika Y2K & Retro Anime)

---

## 1. Konsep Inti & Arsitektur Scene Unity 3D
Game ini menggabungkan dua perspektif utama dalam satu *Main Scene* (atau transisi kamera mulus menggunakan **Cinemachine**):
1. **Counter & Narrative View (Front Camera):** Kamera menghadap meja kasir toko untuk berinteraksi dengan pelanggan (sistem dialog VN), menerima perangkat rusak, dan mengakses monitor PC CRT di sudut meja.
2. **Workbench Repair View (Top-Down / Orbit Camera):** Kamera menyorot langsung ke *cutting mat* hijau di meja kerja tempat pemain memutar, membongkar, membersihkan, dan menyolder perangkat elektronik dalam ruang 3D penuh.

---

## 2. Sistem Movement, Kontrol & Kamera (3D Interaction)
Tidak ada pergerakan karakter bebas (*First-Person/Third-Person walking*). Semua kontrol berpusat pada manipulasi kamera dan objek menggunakan *Raycast* dan *Mouse/Input System*:

* **Inspect & 3D Orbit Rotation:**
  * Klik kanan + tahan (*Hold Right Mouse Button*) lalu geser mouse untuk memutar perangkat elektronik secara bebas pada sumbu X dan Y (360° *inspection* untuk mencari baut tersembunyi di bagian belakang atau samping perangkat).
  * *Scroll Wheel* untuk *Zoom In / Zoom Out* saat menyolder komponen mikro pada PCB.
  * Tombol pintas (`Space` atau tombol UI `Flip`) untuk membalik perangkat 180° secara instan (Depan $\leftrightarrow$ Belakang) dengan interpolasi `Quaternion.Slerp`.
* **Drag & Drop / Disassembly (3D Snap System):**
  * Menggunakan `Physics.Raycast` dari kamera ke *Collider* komponen.
  * Komponen yang sudah tidak terkunci baut dapat ditarik keluar mengikuti vektor normal permukaannya (*local up/forward*), lalu otomatis berpindah (*lerp*) ke *Tray* (nampan penyimpanan bagian) di sisi meja.
* **Tool Action (Cursor-Driven):**
  * Saat alat dipilih (misal: Obeng atau Kuas), model 3D alat tersebut muncul menggantikan/mengikuti kursor mouse di ruang 3D (`ScreenToWorldPoint` dengan *offset* ketinggian di atas permukaan objek) dan memainkan animasi saat diklik.

---

## 3. Mekanik Gameplay Inti (Core Mechanics)

### A. Sistem Baut & Pembongkaran Hierarkis (*Dependency Tree*)
* Setiap perangkat adalah *Prefab* yang tersusun atas hierarki *Child GameObjects* (Contoh: `Casing_Back` -> `Battery_Cover` -> `Main_PCB` -> `LCD_Screen` -> `Casing_Front`).
* **Aturan Ketergantungan:** Sebuah *Mesh/Part* memiliki daftar referensi `List<ScrewController> blockingScrews`. Part tidak bisa dilepas sebelum semua baut dalam daftar tersebut berstatus `isRemoved == true`.
* **Animasi Baut:** Saat diklik menggunakan alat **Screwdriver**, baut berputar pada sumbu lokal Y sambil bergerak naik (`transform.Translate`) sebelum masuk ke *Screw Tray* UI/3D.

### B. Sistem Pembersihan Debu & Korosi (*Dynamic Dirt Masking*)
* Menggunakan **Custom URP Shader** dengan dua tekstur: `BaseMap` (bersih) dan `DirtMap` (debu/karat/noda), dikontrol oleh sebuah `RenderTexture` hitam-putih (*Mask Texture*).
* **Mekanik Kuas (*Brush*) & Cairan Pembersih (*IPA Cotton Swab*):**
  * Saat pemain menahan klik kiri dan menggerakkan kuas di atas permukaan *Mesh* kotor, skrip melakukan *Raycast* ke koordinat UV (`RaycastHit.textureCoord`) dan menggambar lingkaran hitam pada `RenderTexture` untuk menghapus lapisan kotoran secara *real-time*.
  * **Perhitungan Persentase:** Skrip membaca piksel `RenderTexture` secara periodik (atau menghitung luas area sapuan) untuk memperbarui status di Notepad (misal: *"Clean Dust: 87% / 100%"*). Jika mencapai $\ge 95\%$, otomatis dianggap 100% bersih.
* **Air Duster (Semprotan Angin):**
  * Mengaktifkan `ParticleSystem` semburan udara + menghilangkan gumpalan debu tebal (*3D Dust Clump Meshes*) dalam radius kerucut (*cone*) secara instan.

### C. Sistem Diagnostik & Soldering (PCB Repair)
* **Multimeter Mode:** Menyentuhkan dua *probe* 3D (merah & hitam) ke titik kontak (*Test Pads*) pada PCB. Layar multimeter menampilkan tegangan/hambatan; komponen rusak akan menghasilkan bunyi *beep* putus-putus atau angka `0.00V`.
* **Desoldering & Soldering:**
  * Komponen rusak (kapasitor kembung, jalur putus, port charger longgar) dilepas dengan mengarahkan ujung **Soldering Iron** (solder panas) ke titik timah selama 1.5 detik (mengisi *radial progress bar* + efek partikel asap tipis).
  * Pemain mengambil *Sparepart* baru dari inventaris, menempelkannya ke *socket* PCB, lalu menyolder ulang titik timahnya hingga muncul efek kilau timah matang (*shiny solder joint mesh*).

### D. Sistem Notepad & Panduan Misi (Live Checklist)
* UI di sisi kanan layar berbentuk buku catatan (*Sticky Notepad*) yang terhubung dengan `RepairManager.cs`.
* Menampilkan daftar tugas dinamis yang tercentang otomatis saat kondisi terpenuhi:
  * `[ ] Unscrew back casing (0/4)`
  * `[ ] Clean motherboard dust (45%)`
  * `[ ] Replace damaged capacitor`
  * `[ ] Reassemble & test power`

### E. Komputer Toko Y2K ("Gozilla Fairfox" OS)
* Saat mengklik monitor PC di meja kerja, kamera melakukan transisi ke layar monitor menggunakan *World Space Canvas* (UI interaktif langsung di layar monitor 3D).
* Fitur di dalam OS:
  * **Browser ("Gozilla Fairfox"):** Toko online untuk membeli *sparepart* (baterai, layar LCD, kapasitor, tombol karet) dengan waktu pengiriman instan atau hari berikutnya.
  * **Email / Forum:** Menerima pesanan reparasi khusus dan petunjuk kerusakan perangkat langka.

---

## 4. Arsitektur Script C# yang Dibutuhkan (Untuk Dibuatkan Claude)

Berikut adalah daftar *script* C# modular yang perlu dibuat:
1. `GameManager.cs`: Mengatur *State Machine* (`DialogueState`, `WorkbenchState`, `ComputerState`, `DaySummaryState`) dan uang/reputasi toko.
2. `CameraRigController.cs`: Mengatur transisi kamera (Cinemachine) dan kontrol rotasi orbit 360° + *zoom* pada meja kerja.
3. `DeviceController.cs`: Master script pada setiap *Prefab* perangkat elektronik; mengecek kondisi kelulusan (*win condition*), status menyala (*Power On Test*), dan menyinkronkan data ke Notepad.
4. `RepairablePart.cs`: Dipasang pada setiap komponen 3D (casing, baterai, PCB); mengatur penguncian baut, animasi lepas/pasang (*Tweening*), dan *highlight* saat di-hover mouse.
5. `ScrewController.cs`: Mengatur animasi rotasi ulir baut saat dilepas/dipasang dan menyimpannya ke *Screw Tray*.
6. `DirtCleanable.cs`: Mengelola `RenderTexture` untuk menghapus debu/karat berdasarkan koordinat UV dari `RaycastHit` dan menghitung persentase kebersihan.
7. `ToolManager.cs`: Mengatur pergantian alat aktif (`Hand`, `Screwdriver`, `Brush`, `AirDuster`, `SolderingIron`, `Multimeter`) beserta pergerakan model 3D alat mengikuti kursor.
8. `NotepadUIController.cs`: Membaca status dari `DeviceController` dan memperbarui daftar *checklist* di layar secara *real-time*.

---

## 5. Daftar Kebutuhan Aset (3D Models, Shaders, UI & Audio)

### A. Aset 3D Environment (Low-Poly Stylized + Baked Lighting)
* **Meja Kerja (*Workbench*):** Meja kayu dengan tekstur hangat, *Cutting Mat* hijau lengkap dengan garis grid ukuran (cm/inch), lampu meja belajar (*articulated desk lamp*) sebagai sumber cahaya utama (*Spot Light* dengan *soft shadows*).
* **Props Meja:** Nampan magnetik untuk baut (*Magnetic Screw Tray*), kotak perkakas, kaleng minuman retro Jepang, tanaman kecil di sudut, dan PC Desktop CRT (monitor tabung, keyboard mekanikal kuning klasik, mouse).
* **Interior Toko:** Rak pajangan belakang berisi konsol dan TV tabung rusak, tirai/pintu geser toko dengan pencahayaan sore/malam Tokyo (*Golden Hour* & *Night Neon*).

### B. Aset 3D Alat Reparasi (*Repair Tools*)
Setiap alat harus memiliki *Pivot Point* tepat di ujung kerjanya (*tip*):
1. **Precision Screwdriver:** Gagang logam bertekstur *knurled*, mata obeng plus (+).
2. **Soft Bristle Brush:** Kuas kayu kecil dengan bulu halus untuk menyapu debu.
3. **Compressed Air Can:** Kaleng semprot angin dengan pipa sedotan merah panjang.
4. **Soldering Iron:** Gagang solder dengan ujung logam membara (material dengan *Emission* oranye kemerahan saat aktif) + dudukan solder.
5. **Digital Multimeter:** Unit multimeter kuning dengan dua *probe* (merah & hitam) yang ujungnya mengikuti kursor.

### C. Aset 3D Perangkat Elektronik (Modular Prefabs)
Setiap perangkat harus dimodelkan secara terpisah per bagian (*multi-part mesh*):
1. **Perangkat 1: "GameBoy-style" Handheld Console (90s/2000s)**
   * *Parts:* Casing Depan, Casing Belakang, Tutup Baterai, 2x Baterai AA, 4x Baut Phillips, PCB Utama, Modul Layar LCD (bisa retak/bergaris), Karet Konduktif Tombol (*Rubber Dome*), Tombol D-Pad & A/B.
2. **Perangkat 2: Portable Cassette Player (Walkman Style)**
   * *Parts:* Casing Transparan/Metalik, 5x Baut Mikro, Mekanisme Motor & Roda Gigi (*Gears*), Karet *Drive Belt* (sering putus/melar), PCB Audio, Kaset Pita.
3. **Perangkat 3: Flip Phone / Feature Phone (Keitai Jepang 2005)**
   * *Parts:* Casing Baterai, Baterai Lithium tipis, Antena tarik, Engsel (*Hinge*), PCB Keypad, Layar Utama, dan Gantungan HP (*Phone Strap*).

### D. Shader & VFX
* **URP Dirt/Rust Mask Shader (Shader Graph):** Shader yang memadukan tekstur bersih dengan tekstur kotoran menggunakan `RenderTexture` mask.
* **VFX Particle Systems:**
  * *Dust Puff:* Partikel debu beterbangan saat disemprot *Air Duster* atau disikat.
  * *Solder Smoke:* Asap tipis naik ke atas saat ujung solder menyentuh timah.
  * *Spark/Success Glow:* Kilauan bintang kecil (*cozy chime*) saat komponen berhasil terpasang sempurna.

### E. Aset 2D UI & Karakter (Anime / Y2K Style)
* **Potret Karakter Pelanggan:** Ilustrasi 2D setengah badan (*bust-up*) dengan 4-5 ekspresi (Netral, Senang, Cemas, Terharu) untuk sistem dialog.
* **UI Y2K OS:** Ikon desktop ala Windows XP/2000, tampilan *browser* "Gozilla Fairfox", dan tekstur kertas bergaris untuk *Notepad*.
* **Font:** Font bergaya tulisan tangan rapi untuk *Notepad* dan font *pixel/retro sans-serif* untuk layar PC.

### F. Aset Audio (SFX & BGM)
* **BGM:** Musik *Lo-Fi Hip Hop / Chill Jazz* bertempo lambat (70-85 BPM) dengan nuansa nostalgia.
* **Foley & SFX:**
  * Suara klik logam halus saat melepas/memasang baut (*ratchet/screw sound*).
  * Suara gesekan kuas (*soft brushing*) yang *looping* sesuai kecepatan gerakan mouse.
  * Suara desis angin bertekanan (*air duster hiss*).
  * Suara desis timah panas (*solder sizzle*).
  * Suara *startup chime* khas konsol retro saat perangkat berhasil dinyalakan.