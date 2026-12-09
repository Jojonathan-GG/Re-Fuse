# Restory — Desain Game (Vertical Slice)

Tanggal: 2026-12-07
Status: disetujui (Rupiah)

## 1. Tujuan

Membuat game simulasi servis elektronik santai bernama **Restory** memakai aset 3D/audio/ilustrasi yang sudah ada, di **Unity 6 (6000.0.67f1)**, dalam bentuk *vertical slice* yang benar-benar bisa dimainkan dari awal sampai akhir hari ke-2, lalu berlanjut dengan pekerjaan acak.

Yang membuatnya khas: sudut pandang tetap dari meja kerja, dua mode kamera (Toko dan Meja), bongkar-pasang perangkat yang taktil (baut, tutup, baterai, debu), cerita lewat pelanggan, dan ekonomi lisensi ala ReStory — semua dibungkus suasana toko elektronik di kota kecil Indonesia era 2000-an.

## 2. Temuan aset (dasar keputusan)

- **15 file .blend**: `WorkPlace` adalah satu ruangan toko lengkap (meja, cutting mat, CRT, rak, tirai, lampu, kamera 28mm) — langsung dipakai sebagai set utama. `Laptop` (246 objek, 30 baut bernama), `DustyLaptop` (+debu), `PC`/`DustyPC` (325 objek, 31–36 baut), plus alat: obeng listrik, solder, duster, sikat, cash register, tirai.
- **BG**: dua ilustrasi jalan bergaya Bali (pagi & sore), bukan Tokyo. Maka latar cerita diubah menjadi kota kecil Indonesia, 2004. Ilustrasi dipasang di luar jendela toko.
- **Karakter**: `Laura.png` (potret penuh) dan `LauraExpression.png` (potret ekspresi). Pelanggan lain memakai siluet/placeholder graybox.
- **Audio**: 80+ SFX terorganisasi + 4 musik loop (siang, malam, menu, jingle). Semua dipetakan ke kejadian.
- **Font/ikon UI belum ada** → memakai font sistem (Segoe Script untuk catatan tangan, Consolas untuk browser) dan ikon teks sederhana. Ini graybox yang disengaja.
- **Godot tidak terpasang; Unity 6 + lisensi + Windows Build Support tersedia.** Blender 4.5 tersedia untuk ekspor FBX.

## 3. Lingkup

### Termasuk (vertical slice)
1. Layar judul, lanjutkan simpanan, transisi "Hari N".
2. Mode Toko: ruangan 3D, kamera dapat menoleh sedikit, hover + klik objek (meja, komputer, tirai, kasir, kotak kiriman, papan tugas).
3. Mode Meja: kamera turun ke cutting mat, perangkat bisa diputar/di-zoom, alat mengikuti kursor.
4. Pekerjaan **laptop** (Hari 1): 8 baut tutup → buka tutup → lepas baterai mati → pasang baterai baru → tutup → kencangkan baut → uji nyala → dibayar.
5. Pekerjaan **PC** (Hari 2): 2 baut panel → buka panel → bersihkan debu (air duster + sikat) → reseat RAM → pasang kembali → uji nyala → dibayar.
6. Pelanggan: Laura (Hari 1) dan Pak Wira (Hari 2, potret graybox), dialog visual novel, bayaran + tip.
7. Jam & hari: 10:00–20:00 (8 menit nyata), tirai turun dan musik malam setelah 18:00, ringkasan akhir hari, simpan otomatis.
8. Ekonomi: uang, lisensi (laptop dimiliki; PC dibeli), toko online bergaya OS 2000-an (Marketplace / Suku Cadang / Alat & Lisensi), keranjang, pengiriman tiba besok pagi.
9. Inventori sederhana (baterai, RAM, pasta termal, duster) + pembelian alat (obeng listrik mempercepat baut).
10. Pekerjaan acak tanpa akhir setelah Hari 2 (laptop/PC, kerusakan baterai/debu/RAM) agar slice bisa dimainkan terus.
11. Simpan/muat via PlayerPrefs; pengaturan volume; jeda (Esc).

### Tidak termasuk (disengaja, graybox/nanti)
- Ponsel flip, konsol, radio, CRT sebagai perangkat yang bisa dibongkar (hanya properti ruangan).
- Mini-game mengecat, mini-game pencarian komponen, sistem solder mendalam, reputasi bintang dinamis.
- Banyak pelanggan & alur cerita utama penuh; potret karakter selain Laura.
- Build Linux/mobile, lokalisasi Inggris, cloud save.

## 4. Alur pemain

```
Judul → Hari 1 (10:00)
  Toko: baca catatan → buka tirai → Laura datang (bel pintu) → dialog → terima laptop
  Meja: bongkar → ganti baterai → pasang → Uji Nyala → sukses
  Toko: Laura berterima kasih → klik kasir → Rp350.000 + tip Rp50.000
  Komputer: beli Lisensi PC + pasta termal → checkout (kirim besok)
  Waktu berjalan → 18:00 tirai turun, lampu & musik malam → 20:00 ringkasan → simpan
Hari 2 (10:00)
  Parcel tiba di meja → klik → lisensi & barang masuk inventori
  Pak Wira datang (PC berdebu, sering mati) → terima
  Meja: buka panel → semprot debu → sikat → reseat RAM → pasang → Uji Nyala → sukses
  Klik kasir → Rp600.000 + tip → bebas: belanja, pekerjaan acak, tutup toko
```

## 5. Mekanik inti (detail)

### Mode Toko
- Kamera tetap di posisi dekat kamera asli WorkPlace, **digeser sedikit ke belakang dan FOV dilebarkan (≈42° vertikal)** agar CRT, kasir, dan cutting mat bisa diklik; yaw ±6° mengikuti mouse dekat tepi layar / drag kanan, dengan easing.
- `Delivery_Boxes` asli berada di luar frustum (NDC x≈1,62). Saat kiriman tiba, **parcel graybox muncul di atas meja dalam frame** (dekat notebook); parcel itu yang diklik. `Todo_Paper` diganti kartu kertas HUD di kanan bawah.
- Raycast dari kamera ke mesh ruangan. Objek penting dikenali dari nama node: `Cutting_Mat`, `Retro_PC`, `Shutter_Blind`, `Cash_Register`, parcel kiriman.
- Hover: kursor tangan, tooltip nama, dan highlight tipis (warna material dinaikkan sementara lalu dipulihkan).
- Klik meja → transisi kamera 0,6 detik ke Mode Meja. Klik komputer → browser. Klik tirai → animasi buka/tutup + SFX. Klik parcel → ambil barang. Klik kasir → tagih pembayaran (lihat §5).
- Jendela: bidang BG (pagi/sore) di luar tirai; malam → warna digelapkan + lampu kota. Tirai 3D dianimasikan turun.

### Mode Meja
- Kamera kedua di atas cutting mat. Transisi cubic 0,6 dtk; UI toko memudar, UI meja muncul.
- Kontrol: drag kiri pada perangkat = putar; drag kanan = geser; scroll = zoom (dibatasi); Esc/X = kembali; Spasi = hint.
- Alat: Tangan, Obeng Presisi, Obeng Listrik (jika dibeli), Air Duster, Sikat. Alat aktif ditampilkan sebagai model 3D kecil yang mengikuti kursor di bidang meja (billboard/posisi proyeksi).
- Air duster punya muatan (100 unit, habis 1 unit/detik semprot); isi ulang dibeli di toko.
- Baut: tahan klik dengan obeng → progress 0→1 (obeng presisi 1,6 dtk; listrik 0,6 dtk) + putaran visual + SFX loop; lepas → baut terbang ke nampan (SFX magnet/drop). Tooltip + progress ring di sekitar kursor.
- Tutup/panel: setelah semua bautnya lepas, klik → slide + fade keluar. Baterai/RAM: klik dengan tangan → terangkat, lalu klik slot untuk memasang pengganti.
- Debu: nilai `dirty` per area; air duster menurunkan debu (partikel + loop SFX), sikat membersihkan sisa. Objek debu (`Dust_*`) memudar sesuai nilai.
- Uji Nyala: tombol muncul setelah perangkat tertutup. Cek semua bagian wajib terpasang + tidak ada fault tersisa. Sukses → `power_on` + `startup_chime`; gagal → `post_error_beeps` + pesan petunjuk (tanpa hukuman).
- Checklist kanan: daftar langkah dengan centang; hint menyorot bagian tersembunyi berikutnya (biaya bonus tip −Rp20.000).

### Data pekerjaan
```csharp
class RepairJob { string device; string fault; string customerId; int reward; int tip; bool hintUsed; }
```
Fault yang diimplementasi: `battery_dead` (laptop), `dust_clog` + `ram_loose` (PC). Setiap fault punya daftar langkah dan bagian target.

### Ekonomi
- **Mata uang: Rupiah (Rp)**, bukan yen, agar cocok dengan latar Indonesia. Nilai memakai skala ×100 dari angka di panduan: mulai **Rp1.200.000**, servis laptop Rp350.000 + tip Rp50.000, servis PC Rp600.000 + tip Rp80.000.
- Harga: Lisensi PC Rp450.000; baterai laptop Rp90.000; RAM Rp120.000; pasta termal Rp35.000; isi ulang duster Rp25.000; obeng listrik Rp250.000; lisensi flip phone (terkunci, "segera hadir").
- Diskon hint Rp20.000 per pemakaian.
- Barang yang dibeli tiba besok pagi di parcel di meja. **Lisensi langsung aktif saat dibeli** (dokumen fisik menyusul di parcel sebagai properti kosmetik).
- **PC license gate:** Pak Wira hanya datang bila lisensi PC sudah dimiliki. Bila belum, ia muncul, minta maaf, dan menjadwalkan ulang besok; tidak ada soft-lock. Pemain tetap bisa melanjutkan pekerjaan laptop/acak.
- **Konsumabel:** baterai terpakai untuk fault `battery_dead` (stok di inventori; jika habis, pelanggan menyediakan baterai dengan potongan bayaran Rp90.000). Air duster punya muatan 100 (cukup untuk 2–3 pekerjaan); isi ulang memulihkan penuh. Pasta termal opsional untuk pekerjaan PC: menambah tip Rp20.000, tidak wajib. RAM hanya di-reseat; RAM pengganti dipakai untuk fault acak `ram_dead` nanti (di luar slice inti).
- **Kasir:** pembayaran tidak otomatis. Setelah pekerjaan selesai, uang "menggantung" di kasir; pemain mengklik kasir → drawer_open + coins + cha_ching + animasi +Rp melayang. Bila tidak ada pembayaran, muncul pesan "Kasir kosong".

### Akhir hari
- Pemain bisa menekan tombol **"Tutup Toko"** di HUD kapan saja (konfirmasi), atau hari berakhir otomatis pukul 20:00.
- Ringkasan menampilkan pendapatan, pengeluaran, pekerjaan selesai, reputasi; lalu simpan otomatis dan kartu "Hari N".
- Karena jam berhenti di mode Meja/browser/dialog, tombol Tutup Toko mencegah pemain terjebak menunggu.

### Waktu
- 1 detik nyata = 1,25 menit game; 10:00→20:00 = 8 menit nyata.
- Jam berhenti saat dialog, browser, inventori, dan mode Meja (agar santai); berjalan di Mode Toko.
- 18:00: tirai otomatis turun, ambience malam, musik siang → malam. 20:00: ringkasan + simpan.

### Pekerjaan tanpa akhir (setelah Hari 2)
- Bila tidak ada pekerjaan aktif dan toko buka, pelanggan acak datang tiap 75–110 detik (bel pintu + dialog 2 baris). Pemain bisa terima atau tolak.
- Perangkat acak: laptop atau PC (PC hanya bila lisensi dimiliki). Fault acak dari set yang sudah diimplementasi. Bagian yang kurang disediakan pelanggan dengan potongan bayaran.
- Jam dan siklus hari tetap berjalan; "Tutup Toko" selalu tersedia.

## 6. UI & gaya

- Palet: kayu hangat, krem kertas, biru cutting mat, aksen merah bata. Font: Segoe Script (catatan/toko), Consolas (browser/angka), Segoe UI (dialog).
- HUD kanan atas: `Hari 1 · Kamis`, jam digital, uang, tombol Tutup Toko. Animasi +Rp melayang.
- Browser: jendela OS abu-abu dengan title bar biru, tab, grid kartu, tombol Add to cart, keranjang, saldo.
- Dialog: kotak kertas di bawah, **potret dada dari 8 ekspresi `LauraExpression.png` yang dipotong** di kiri, nama, teks diketik, klik untuk lanjut; pilihan sesekali. Ekspresi dipetakan: netral, senyum, khawatir, kaget, malu, sedih, berpikir, ramah.
- Panel meja: kartu petunjuk kiri atas, checklist kanan, tool tray bawah, tombol X kanan atas.
- Notifikasi pojok kiri bawah, tooltip mengikuti kursor.
- Transisi: fade hitam + kartu judul hari.

## 7. Teknis

- **Unity 6, Built-in Render Pipeline, C#**, satu scene `Main.unity` dengan satu GameObject `Bootstrap`. Semua UI, kamera, lampu, dan objek gameplay dibangun runtime lewat kode; model dimuat dari `Resources/Models/*.fbx`.
- **Ekspor Blender → FBX** (apply modifiers, Y-up, skala 1) untuk: WorkPlace, Laptop, DustyLaptop, PC, DustyPC, Tool, ElectricScrew, DusterActuator, BigBrush, TinyBrush, Curtain, CashRegister, RetroPC, Soldering. File .blend asli tidak diubah.
- **Autoload/manager**: `GameState` (uang, hari, jam, lisensi, inventori, pekerjaan), `AudioManager` (bus Music/SFX/Ambience via AudioMixer atau volume group), `SaveSystem` (PlayerPrefs JSON), `UIManager`, `ShopController`, `BenchController`, `BrowserController`, `DialogueController`, `ClockController`.
- **Input**: legacy Input Manager (mouse + keyboard). Tidak memakai package Input System agar build sederhana.
- **Material**: FBX embedded material; skrip post-import memetakan nama material ke warna dari palet bila warna FBX tidak sesuai. Material debu dibuat transparan.
- **Audio**: WAV/OGG diimpor sebagai AudioClip; loop diset di kode; musik crossfade 1,5 dtk.
- **Build**: skrip Editor `BuildGame.cs` membuat scene, mengatur PlayerSettings (1600×900, windowed, Windows x64), dan build ke `Build/Restory.exe`.
- **Verifikasi**: build batchmode tanpa error → jalankan build dengan argumen `-autotest` yang menelusuri state (toko → dialog → meja → baut → uji nyala → browser → hari 2 → PC) sambil menyimpan screenshot ke `Screenshots/`; screenshot diperiksa dan visual diperbaiki. Log ditulis ke `Logs/autotest.log`.

## 8. Struktur folder

```
E:\blender\Asset-...\Asset\Restory\
  Assets\
    Editor\BuildGame.cs
    Scripts\  (managers, gameplay, UI)
    Resources\Models\*.fbx
    Resources\UI\*.png
    Resources\Audio\...\*.wav|ogg
    Scenes\Main.unity
  Build\Restory.exe
  Screenshots\
  README.md
```

## 9. Risiko & mitigasi

| Risiko | Mitigasi |
|---|---|
| FBX dari Blender kehilangan warna/material | Uji impor dini; fallback pemetaan warna per nama material; preview screenshot. |
| Nama node berubah saat impor | FBX mempertahankan nama; validasi runtime dan log nama yang tidak ditemukan. |
| Kamera/posisi jendela tidak pas | Posisi BG dihitung dari koordinat Blender (x, z, −y) lalu dikoreksi lewat screenshot. |
| Animasi objek tidak terbawa | Tidak bergantung pada animasi Blender; semua gerak (tutup, baut, tirai) dianimasikan kode. |
| Waktu pengerjaan melebihi sesi | Prioritaskan alur Hari 1 end-to-end lebih dulu, lalu Hari 2, lalu pekerjaan acak. Setiap tahap punya build yang bisa dimainkan. |

## 10. Keputusan yang saya ambil (bisa dikoreksi)

- Latar cerita Indonesia 2004 (mengikuti aset BG Bali), bukan Tokyo.
- **Mata uang Rupiah** dengan angka skala ×100; format `Rp 1.200.000`.
- Nama pelanggan: Laura (dari aset) dan Pak Wira (graybox).
- Memakai Unity 6 sesuai pilihan Anda; bukan Godot.
- Bahasa UI: Indonesia.
- Jam berhenti saat mode Meja agar tidak ada tekanan waktu; tombol Tutup Toko selalu tersedia.
- Pelanggan kedua memakai potret siluet graybox sampai ada ilustrasi baru.
- Kamera toko digeser sedikit ke belakang + FOV 42°; parcel kiriman muncul di meja agar bisa diklik.
- Lisensi PC langsung aktif saat dibeli; Pak Wira menunggu sampai lisensi dimiliki (tanpa soft-lock).
- Pembayaran dilakukan dengan mengklik kasir setelah pekerjaan selesai.
- Air duster memakai muatan; pasta termal opsional (bonus tip); baterai habis pakai.
