# Restory Bench, Workshop & Audio Fixes Design

Status: design for approval — 2026-12-13

## Intent
Berdasarkan screenshot dan laporan pemain: baut sulit terlihat/dilepas,
alat 3D mengganggu, jam & harga kasir bawaan Blender menampilkan nilai palsu,
tirai merah ganda, dan audio terlalu keras/pecah. Selain itu perangkat dan
semua komponen lepas harus bisa digeser/diputar bebas di mat, posisinya
bertahan saat keluar mode bench, dengan efek jatuh/goyang ringan.

## Goals
- Kepala baut terlihat jelas di permukaan laptop/PC; area klik besar; tahan
  klik lebih singkat.
- Model 3D obeng/kuas/duster tidak ditampilkan; tombol alat tetap berfungsi.
- Jam digital dan angka kasir menampilkan waktu & uang dari `GameState`, bukan
  teks bawaan FBX.
- Tirai merah statis dari `Shutter_Blind` dihapus; hanya tirai animasi yang ada.
- Volume SFX/music diturunkan, ada master limiter sederhana + cooldown agar
  tidak bertumpuk/pecah.
- Perangkat & komponen bisa di-drag bebas di mat, diputar, posisi/rotasi
  bertahan saat keluar/masuk bench, dan saat dilepas komponen jatuh + goyang
  sebentar lalu diam.

## Non-goals
- Tidak memakai physics ragdoll penuh dengan rigidbody untuk setiap komponen.
- Tidak mengubah sistem baut manual berurutan yang sudah ada.
- Tidak mengubah ekonomi/jam 24 jam/antrian Fase 2.
- Tidak memodifikasi `.blend` asli.

## Constraints
- Unity 6000.0.67f1, Built-in RP, C#, UGUI lama.
- Aset FBX `Models/WorkPlace` memuat TextMesh `Digital_Clock/Time` dan
  `Cash_Register/Price` serta `Shutter_Blind` statis.
- Save key `restory_save_v1`; `BUILD_OK`, tes hijau, `AUTOTEST_OK`.

## Approaches
- **Dipilih (1 — targeted + physics ringan):** overlay baut + hit area besar,
  sembunyikan tool 3D, timpa teks clock/kasir, hapus tirai statis, mixing audio,
  dan drag/rotate/persist dengan tween jatuh-goyang. Risiko rendah, memakai
  struktur `ScrewInteraction`/`PartDragController` yang sudah ada.
- **2 — full rigidbody:** semua komponen & perangkat memakai Rigidbody + collider
  dengan gravitasi. Ditolak: konflik dengan drag presisi dan checklist, rawan
  jatuh melewati mat.
- **3 — bertahap:** visual/audio dulu, drag/rotate belakangan. Ditolak karena
  pengguna meminta semuanya sekaligus.

## Decisions
1. `RepairDevice`: buat kepala baut visual (silinder/disc kecil, warna cerah)
   sebagai **anak screw**, mengikuti screw ke mana pun ia digeser; satu-satunya
   target klik adalah collider pada screw itu (radius ±0,03 m). Lubang tetap
   ditandai terpisah. Tahan klik dipersingkat 1,0 dtk → 0,6 dtk (electric 0,3 dtk).
2. `BenchToolView.SetVisible(false)` saat di-build; tombol di `BenchUI`
   tetap memanggil `SelectTool`. Tidak ada model tool di scene.
3. `RoomView`: matikan renderer node `Time` (di bawah `Digital_Clock`), `Price`
   (di bawah `Cash_Register`), dan `Shutter_Blind`; tambah TextMesh pengganti di
   transform yang sama untuk jam (`Clock.TimeText()`) dan uang
   (`Hud.Rp(State.Money)`). `RoomView.State`/`RoomView.Clock` di-inject dari
   `GameDirector.Build()`; `TickBackdrop` memperbarui teks tiap frame.
4. `AudioManager`: `sfxVolume` 0,45, `musicVolume` 0,32; `Sfx` memakai
   `volume = vol * sfxVolume * 0,6`, cooldown 0,06 dtk per path, `Loop` 0,5×.
   Hard cap di `SetSfxVolume`/`SetMusicVolume` juga 0,45/0,32 agar slider pause
   tidak bisa mengembalikan suara berlebih. Tanpa AudioMixer baru.
5. `DevicePlacer` (baru): komponen pada device root; drag kiri memindahkan
   perangkat di bidang mat, drag kanan memutar yaw relatif terhadap rotasi
   dasar. `RepairDevice` menyimpan semua titik (screw, battery, cover, RAM,
   dust, power) dalam **koordinat lokal device**, sehingga `ApplyAll()` ikut
   berpindah/berputar. Posisi/rotasi disimpan di `RepairJob` **hanya untuk
   sesi ini** (Exit/Enter bench), bukan save/load; field `HasPlacement`
   membedakan “belum pernah digeser”.
6. `FreeDrop`: komponen lepas tidak di-snap ke tray/soket. Saat mouse-up,
   posisi dicatat sebagai override; `ApplyAll()` harus menghormati override
   ini dan hanya mengabaikannya bila komponen benar-benar dipasang/dilepas
   lewat soket. Efek jatuh 3 cm + goyang ±6° selama 0,25 dtk lalu diam.
   Semua komponen lepas juga bisa diputar dengan drag kanan (yaw), tersimpan
   bersama posisi. Baut yang dilepas boleh diletakkan bebas di mat.
7. Batas mat memakai ukuran `Mat` FBX yang sudah diketahui: pusat
   `(0, 0.758, 0.18)`, setengah lebar 0,60 m, setengah kedalaman 0,29 m.
   Clamp yang sama dipakai device, baut, dan komponen.

## Yang tersisa untuk implementasi
- Field baru di `RepairJob`/`SaveSystem` untuk posisi & rotasi.
- Update AutoTest & README.
- Verifikasi screenshot dan level audio tidak clipping.
