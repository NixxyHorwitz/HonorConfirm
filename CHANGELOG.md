# Changelog

Format mengikuti [Keep a Changelog](https://keepachangelog.com/id-ID/1.1.0/), penomoran mengikuti [SemVer](https://semver.org/lang/id/).

## [2.0.0-beta.2] - belum dirilis

Lolos semua tes logika. Di dalam game, menolak honor sudah terlihat berhasil. Menerima dengan ketukan belum.

### Diubah
- Jawaban sekarang memakai tombol kamera, <kbd>V</kbd> atau View di controller: ketuk untuk terima, tahan untuk tolak. Fungsi kameranya dimatikan selama pertanyaan tampil.
- `AcceptKey` dan `RejectKey` boleh sama. Kalau beda, dua-duanya ditahan seperti sebelumnya.

### Diperbaiki
- D-pad kiri dan kanan bentrok dengan satchel, jurnal, granat, dan menu mod lain.
- `PageUp` dan `PageDown` ikut terbaca dari LT dan RT di controller.

## [2.0.0-beta.1] - 2026-12-29

Lolos semua tes logika, tetapi belum dicoba di dalam game. Karena itu statusnya masih beta.

### Ditambahkan
- Kartu pertanyaan dari tekstur asli RDR2: latar sapuan kuas, ikon honor, dan meter honor dengan penunjuk posisi.
- Prompt tombol bawaan RDR2, lengkap dengan lingkaran yang terisi saat tombol ditahan.
- Efek suara dari RDR2 saat pertanyaan muncul, diterima, dan ditolak.
- Font asli RDR2 (`GameFonts`), sakelar suara (`Sounds`), dan lama menahan tombol (`HoldSeconds`).
- Petunjuk tombol di kartu kalau prompt bawaan game tidak tampil.

### Diubah
- Tombol sekarang **ditahan**, bukan ditekan: panah kanan untuk terima, panah kiri untuk tolak.
- Waktu menjawab dari 3 menjadi 5 detik, dan berhenti selama tombol ditahan.
- `AcceptKey` dan `RejectKey` hanya menerima tombol yang tidak dipakai RDR2. `F5` dan `F6` dari v1.0.0 diabaikan.

### Diperbaiki
- Tombol tolak (`F6`) bentrok dengan Photo Mode bawaan RDR2.

## [1.0.0] - 2026-12-27

Sudah dimainkan di RDR2 1.0.1491.50.

### Ditambahkan
- Honor baik dikali 2 dan honor buruk dikali 0,5. Keduanya bisa diatur.
- Konfirmasi sebelum honor diterima, dengan batas waktu 3 detik.
- Antrean kalau beberapa honor datang berurutan.
- Dukungan controller dan honor yang ditulis mod lain.

[2.0.0-beta.1]: https://github.com/NixxyHorwitz/HonorConfirm/compare/v1.0.0...v2.0.0-beta.1
[1.0.0]: https://github.com/NixxyHorwitz/HonorConfirm/releases/tag/v1.0.0
