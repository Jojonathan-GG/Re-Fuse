# Restory — Targeted Drag/Interaction Fixes (Approach 1)

Status: design for approval — 2026-12-10

## Intent
Perbaiki masalah yang dilihat pemain tanpa mengganti struktur game: alat 3D yang
miring/terbalik, aset workshop v2 yang bermasalah, alur pembayaran yang gagal di
autotest, antrian pesanan yang belum terus-menerus, dan interaksi baut/pasang
yang masih berupa klik UI.

## Goals
- Alat di meja kerja berdiri tegak; duster menghadap arah yang benar.
- Workshop memakai aset lama (`Models/WorkPlace`); aset v2 hanya tetap dipakai
  untuk baki baut dan alat genggam di bench.
- Pembayaran pertama lolos lagi (`AUTOTEST_OK`).
- Pesanan terus datang sampai toko tutup pukul 20:00; antrean tetap bekerja saat
  mengerjakan perangkat.
- Marker UI baut dihapus. Baut menyala terang saat kursor/tangan menyentuhnya,
  dan tetap bisa dilepas dengan tahan.
- Komponen lepas (baterai, RAM, penutup, baut) bisa di-drag dan dipasang dengan
  drag ke soket, bukan hanya klik.

## Non-goals
- Tidak menulis ulang jendela 2D, dialog typewriter bercabang, kertas
  “HOW TO REASSEMBLE”, rotasi klik-kanan penuh, atau item tersembunyi dari MD
  video (itu masuk fase berikutnya).
- Tidak mengubah ekonomi, hari, atau struktur save selain antrean yang sudah ada.

## Constraints
- Unity 6000.0.67f1, Built-in Render Pipeline, C# / MonoBehaviour.
- Aset v2 FBX sudah terimport; jangan memodifikasi `.blend` asli.
- Build harus tetap `BUILD_OK` dan `AUTOTEST_OK`.

## Approaches
- **Dipilih (1 — targeted + drag):** perbaikan bug + mekanik drag di atas
  `BenchUI`/`RepairDevice` yang ada. Risiko rendah, bisa diverifikasi dengan
  autotest yang sudah ada.
- **2 — full MD rewrite:** menolak untuk sekarang karena mengganti hampir semua
  UI dan alur; terlalu besar dan sulit diverifikasi dalam satu putaran.
- **3 — hybrid:** nomor 1 dulu lalu MD bertahap; pada dasarnya ini berubah jadi
  dua fase terpisah, jadi kami mulai dari nomor 1 saja.

## Decisions / desain
1. `BenchToolView`: konfigurasi rotasi per alat. Obeng/brush/duster memakai
   kemiringan kecil (near-upright), duster dibalik 180° pada sumbu Y.
2. `RoomView`: hapus `AddShopProps()` dan`AddWindowPlant()` dari workshop.
   Bingkai jendela, BG dalam, parallax, haze, dan partikel tetap dipertahankan.
3. `GameDirector`: telusuri kenapa `LeaveBench(false)` terpicu saat autotest
   (diduga input Escape/fokus) dan perbaiki. Clock sudah berjalan saat bench;
   interval kedatangan dipendekkan (±12–22 dtk) dan dijamin berjalan sampai
   pukul 20:00.
4. `BenchUI`: hapus **semua** marker/UI baut, termasuk marker “Pasang baut”.
   Baut menyala terang saat kursor/tangan menyentuhnya. Pelepasan tetap dengan
   tahan + progress kecil di bawah kursor. Pemasangan kembali **manual**:
   seret satu baut dari baki ke lubangnya, satu per satu — tidak auto-install.
5. `DragPart`: komponen baru untuk baterai/RAM/penutup/baut lepas. Seret dengan
   kiri, posisi mengikuti bidang mat, clamp ke mat, lepas di atas soket =
   terpasang; lepas di tempat lain = diletakkan bebas. Checklist memakai state
   model yang sama seperti sebelumnya.
6. Desk mat diwarnai biru grid (bukan putih) lewat material runtime di
   `RoomView`/`BenchView`.
7. `CameraRig`: gerakan kamera toko mengikuti mouse dengan SmoothDamp (geser
   kecil + yaw/pitch beberapa derajat) dan idle sway halus, tidak kaku. Tidak
   mengubah pose Intro/Bench/Computer dari MD2 sekarang.
8. MD2 (BG 2D realtime 24 jam, hari tanpa batas, pose kamera penuh) dicatat
   sebagai fase berikutnya; yang diambil sekarang hanya poin 6–7 dan antrian
   terus-menerus sampai tutup toko.
9. Tes: EditMode untuk state drag/antrian; AutoTest diperbarui untuk
   drag-and-drop baut/komponen dan pembayaran.

## Yang tersisa untuk implementasi
- Instrumentasi `LeaveBench` untuk memastikan penyebab early-exit.
- Update `BuildGame` setup bila ada material/shader baru.
- Rebuild, jalankan autotest, periksa screenshot, commit & push.
