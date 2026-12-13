# Restory Fase 2 — Re:Fuse Loop (MD2) Design

Status: design for builder check — 2026-12-10

## Intent
Mengubah Restory dari “hari 10:00–20:00 dengan ringkasan” menjadi loop
 reparasi **tanpa akhir** seperti video Re:Fuse: latar kota 2D yang berubah
 siang→sore→malam secara realtime, kamera dengan pose sinematik, dialog
 bercabang yang menentukan harga, dan pesanan yang terus datang.

Pemain yang sudah lelah dengan batas hari harus bisa bermain terus tanpa
 dipaksa melihat layar ringkasan; progres berjalan lewat hari, uang, lisensi,
 dan reputasi.

## Goals
- Jam 24 jam penuh, 1 menit game = 1 detik nyata, weather/day grade halus.
- BG jendela memakai `bg_morning.png` dan `bg_afternoon.png` dengan crossfade
  siang→sore dan grade malam tanpa aset baru.
- Siluet pejalan kaki bergerak di dua lapis kedalaman; potret pelanggan muncul
  di jendela saat dialog.
- Kamera: pose Intro, Toko, Dialog, Meja, Komputer dengan transisi
  `SmoothDamp`/`Slerp` dan input dikunci saat transisi.
- Dialog: typewriter (sudah ada), pilihan jawaban yang mengubah reward dan
  reputasi, jam berhenti saat dialog.
- Hari tanpa akhir: tidak ada ringkasan wajib; notifikasi perpindahan hari
  berupa toast. Generator prosedural terus menghasilkan pekerjaan valid.
- Antrean maksimal 3, kedatangan mengikuti kurva jam (ramai siang, sepi malam),
  jaring pengaman bila pemain kehabisan pekerjaan.

## Non-goals
- Tidak mengganti mekanik bench/manual screw/drag yang baru selesai.
- Tidak menambah perangkat/fault baru di luar laptop & PC yang sudah ada.
- Tidak membuat hujan, salju, energy system, sewa mingguan, atau achievements.
- Tidak mengubah `.blend` asli; tidak pindah ke URP.

## Constraints
- Unity 6000.0.67f1 LTS, **Built-in Render Pipeline** (shader MD2 URP harus
  diterjemahkan ke CG/HLSL Built-in).
- Aset tersedia: `Resources/UI/bg_morning.png`, `bg_afternoon.png`, potret Laura
  (8 ekspresi + full body), silhouette generik untuk pelanggan lain.
- Semua teks UI Bahasa Indonesia, mata uang Rupiah.
- Save key tetap `restory_save_v1`; harus bisa memuat save lama.
- Build harus `BUILD_OK`, EditMode hijau, `AUTOTEST_OK`.

## Approaches
- **Dipilih (1 — penuh MD2):** rombakan clock/day flow + BG shader + kamera +
  dialog harga + generator endless. Sesuai permintaan, risiko menengah karena
  menyentuh alur hari dan autotest.
- **2 — Hybrid:** hanya BG + kamera + dialog; jam tetap 10–20. Ditolak karena
  bukan “hari tanpa batas”.
- **3 — Bertahap:** BG/kamera dulu, endless belakangan. Ditolak karena pengguna
  memilih opsi penuh.

## Decisions (desain)
1. `GameClock`: `Minute` 0..1439, `Hour` float, event `NewDay`. Kecepatan
   `1f` menit/detik nyata. `Reset()` mulai 10:00 untuk hari pertama, patch
   save lama memetakan `minute` 600..1200 ke hari yang sama. Jam **tidak
   berhenti** di tengah malam: 23:59 → 00:00, `State.Day++`, simpan otomatis,
   toast ringkasan. Tirai dibuka otomatis 06:00 dan ditutup 21:00; jam 00–06
   tidak ada kedatangan, tetapi pekerjaan yang masih dikerjakan boleh
   diselesaikan semalaman.
2. `GameDirector`: hapus `Phase.DayEnd` sebagai penghenti wajib. `OnNewDay()`
   menaikkan `State.Day`, mereset timer harian, menyimpan otomatis, dan
   menampilkan toast ringkasan. `EndDay()`/`NextDay()` tetap ada sebagai hook
   kompatibilitas tapi tidak dipakai alur normal.
3. `RoomView`: ganti material WindowBG ke shader `Restory/CityBackdrop` (Built-in)
   dengan dua tekstur, `_DayToDusk`, `_Night`, `_Brightness`. `DayNightBackdrop`
   menghitung kurva dari jam dan menggerakkan directional light + ambient.
4. Lapisan jendela: BG → siluet pejalan kaki (SpriteRenderer, 2 lapis z) →
   potret pelanggan (Laura/siluet) → bingkai 3D yang sudah ada. Siluet recycle
   saat keluar jendela, jumlah turun malam hari.
5. `CameraRig`: struktur `Pose`, `GoTo(Pose, durasi, ease)`; pose Intro/Toko/
   Dialog/Meja/Komputer. Transisi Shop→Meja memakai jalur melengkung 0,15 m.
   Pan mouse + idle sway yang sudah ada tetap dipakai di pose Toko.
6. `DialogueUI`: sudah typewriter + pilihan; kecepatan 40 karakter/detik.
   Pilihan Laura: **Layani gratis** → Rp 50.000 (tip saja, reputasi +2),
   **Harga normal** → Rp 400.000, **Harga naik** → Rp 500.000 (reputasi −1).
   Pilihan hanya pada dialog Laura hari pertama; pelanggan acak memakai reward
   prosedural. `GameDirector` menetapkan `job.reward` di callback pilihan.
7. `ArrivalSchedule`: λ dinyatakan **pelanggan per jam game**. Kurva:
   00–06 = 0, 06–09 = 0,3, 09–12 = 0,8, 12–14 = 0,5, 14–18 = 0,9,
   18–21 = 0,4, 21–24 = 0,15. Probabilitas per frame =
   `λ * minutesPerRealSecond / 60 * dt`. Jaring pengaman 45 dtk hanya aktif
   saat λ > 0; malam tetap sepi. `endlessTimer`/`nextJobTimer` lama dihapus;
   `TickQueueArrivals` (pekerjaan masuk saat bench) memakai λ yang sama dengan
   faktor 0,35. Antrean maksimal 3 tetap memakai `GameState.EnqueueJob`.
8. `AutoTest`: tetap menjalankan Laura hari 1 dan Pak Wira hari 2, tetapi
   ekspektasi pembayaran Laura mengikuti pilihan normal Rp 400.000; screenshot
   `11_summary`/auto-next-day diganti checkpoint `DAY_WRAP` dan `BG_NIGHT`.
   Hook `EndDay`/`NextDay` boleh tetap ada untuk kompatibilitas tes lama.
9. Shader `Restory/CityBackdrop` dibuat **dari awal** di Built-in CG (tidak ada
   sumber URP di repo): dua tekstur, `_DayToDusk`, `_Night`, `_Brightness`,
   plus additive lamp mask sederhana dari threshold luminance. Crossfade dan
   grade malam dianggap benar bila screenshot jam 12 menyerupai background
   morning, jam 18 afternoon, jam 00 gelap kebiruan dengan lampu tetap cerah.
10. Potret jendela **ditambahkan**, UI `DialogueUI` tetap memakai potret/full
    body. Pose kamera: Intro = dekat jendela kiri FOV 28; Toko = pose saat ini;
    Dialog = Toko maju 0,3 m FOV 34; Meja = overhead saat ini; Komputer = dekat
    CRT FOV 30. Input dikunci hanya untuk klik dunia saat transisi; Esc/pause
    dan tombol UI tetap aktif.

## Builder check
Selesai. Pertanyaan builder mengenai rollover jam, satuan kedatangan, detail
harga, sumber shader, cakupan autotest, dan potret/kamera sudah dijawab di atas;
sisanya menjadi keputusan implementer kecil (warna kurva exact, jarak dolly).

## Yang tersisa untuk implementasi
- Terjemahan shader, kurva warna, kamera, schedule, dan update tes.
- Tidak ada keputusan besar yang tersisa; detail kecil menjadi keputusan
  implementer (mis. warna exact kurva).
