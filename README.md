<div align="center">

# HonorConfirm

**Mod Red Dead Redemption 2 yang bertanya dulu sebelum honor lu berubah.**

Honor baik dihitung 2×, honor buruk cuma 0,5×, dan setiap perubahan bisa lu terima atau tolak.

[![Rilis](https://img.shields.io/github/v/release/NixxyHorwitz/HonorConfirm?include_prereleases&color=b01212&label=rilis)](https://github.com/NixxyHorwitz/HonorConfirm/releases)
[![Tes](https://github.com/NixxyHorwitz/HonorConfirm/actions/workflows/test.yml/badge.svg)](https://github.com/NixxyHorwitz/HonorConfirm/actions/workflows/test.yml)
[![RDR2](https://img.shields.io/badge/RDR2-1.0.1491.50-1c1c1c)](#kebutuhan)
[![Lisensi](https://img.shields.io/github/license/NixxyHorwitz/HonorConfirm?color=8a7a55&label=lisensi)](LICENSE)

[**Unduh**](https://github.com/NixxyHorwitz/HonorConfirm/releases) · [Cara install](#cara-install) · [Cara pakai](#cara-pakai) · [Pengaturan](#pengaturan) · [Masalah umum](#masalah-umum) · [English](docs/README.en.md)

<img src="docs/ask-good.png" width="640" alt="Kartu pertanyaan: Terima honor +10?">

</div>

## Kenapa HonorConfirm?

Di RDR2, salah tembak atau kuda yang menabrak orang langsung memotong honor. Dengan mod ini, perubahan honor ditahan dulu. Lu punya 5 detik untuk memutuskan apakah honornya masuk atau tidak.

## Fitur

- **Pengali honor.** Baik 2×, buruk 0,5×. Dua-duanya bisa diatur.
- **Konfirmasi setiap perubahan.** Honor baru ditulis setelah lu menerima atau waktunya habis.
- **Tampilan ala RDR2.** Kartu, meter honor, prompt tombol, font, dan suaranya memakai aset yang sudah ada di game.
- **Pratinjau di meter.** Penunjuk memperlihatkan posisi honor lu kalau perubahan itu diterima.
- **Antrean.** Beberapa kejadian berurutan ditanyakan satu per satu, dengan waktu penuh untuk masing-masing.
- **Aman untuk save.** Honor dari save yang baru dimuat tidak ikut ditanya atau dikalikan, dan batas honor bawaan game tetap berlaku.
- **Keyboard dan controller.**

| Honor buruk | Diterima | Ditolak |
|---|---|---|
| ![Honor buruk, dua lagi menunggu](docs/ask-bad.png) | ![Honor diterima](docs/accepted.png) | ![Honor ditolak](docs/rejected.png) |

<sub>Gambar di halaman ini adalah simulasi dari kode kartu yang sama, bukan screenshot game. Font-nya pengganti yang mirip.</sub>

## Status versi

| Versi | Status | Isi |
|---|---|---|
| [v2.0.0-beta.1](https://github.com/NixxyHorwitz/HonorConfirm/releases/tag/v2.0.0-beta.1) | Beta. Lolos tes logika, **belum dicoba di dalam game** | Tampilan RDR2, tombol tahan, suara, 5 detik |
| [v1.0.0](https://github.com/NixxyHorwitz/HonorConfirm/releases/tag/v1.0.0) | Stabil. Sudah dimainkan di 1.0.1491.50 | Tampilan kotak sederhana, `F5`/`F6`, 3 detik |

Halaman ini menjelaskan v2. Di v1.0.0, tombol tolak `F6` bentrok dengan Photo Mode, jadi sebaiknya ganti `RejectKey` di file `.ini`.

## Kebutuhan

- Red Dead Redemption 2 untuk PC, versi **1.0.1491.50**, **Story Mode**.
- [ScriptHookRDR2](http://www.dev-c.com/rdr2/scripthookrdr2/) dari Alexander Blade.
- [ScriptHookRDR2DotNet-V2](https://github.com/Halen84/ScriptHookRDR2DotNet-V2/releases) **2.2.0**.
- [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) atau lebih baru.

> [!WARNING]
> Mod ini dibuat untuk Story Mode. Jangan masuk ke Red Dead Online dengan mod terpasang.

## Cara install

1. Pasang ScriptHookRDR2 dan ScriptHookRDR2DotNet-V2 ke folder game, yaitu folder yang berisi `RDR2.exe`.
2. Unduh file `.zip` dari [halaman rilis](https://github.com/NixxyHorwitz/HonorConfirm/releases).
3. Ekstrak ke folder game. Hasilnya seperti ini:

   ```text
   Red Dead Redemption 2\
   ├─ RDR2.exe
   └─ scripts\
      ├─ HonorConfirm.dll
      └─ HonorConfirm.ini
   ```

4. Jalankan game dan muat save Story Mode.

**Naik dari v1.0.0:** timpa kedua file. File `.ini` lama masih berisi `F5` dan `F6`, yang diabaikan di v2.

**Menghapus mod:** hapus file `HonorConfirm.*` dari folder `scripts`. Honor yang sudah tersimpan tidak berubah.

## Cara pakai

Main seperti biasa. Saat honor berubah, kartu muncul di bagian bawah layar.

| Aksi | Keyboard | Controller |
|---|---|---|
| Terima | Ketuk <kbd>V</kbd> | Ketuk View (Back) |
| Tolak | Tahan <kbd>V</kbd> | Tahan View (Back) |
| Diamkan | Diterima otomatis setelah 5 detik | Sama |

Hitungan mundur berhenti selama tombol ditahan. Itu tombol ganti kamera. Fungsi kameranya dimatikan selama pertanyaan tampil.

Di v2.0.0-beta.1 tombolnya masih panah atau D-pad kanan untuk terima dan kiri untuk tolak, dua-duanya ditahan.

## Pengaturan

Semua ada di `scripts\HonorConfirm.ini`. Perubahan berlaku setelah game dibuka ulang, atau tekan <kbd>Insert</kbd> di dalam game.

| Nama | Bawaan | Isi |
|---|---|---|
| `GoodMultiplier` | `2.0` | Pengali honor baik, 0–100 |
| `BadMultiplier` | `0.5` | Pengali honor buruk, 0–100 |
| `ConfirmSeconds` | `5` | Waktu menjawab dalam detik, 0.5–60 |
| `OnTimeout` | `Accept` | Kalau waktu habis: `Accept` atau `Reject` |
| `AcceptKey` | `V` | Tombol terima di keyboard |
| `RejectKey` | `V` | Tombol tolak di keyboard |
| `HoldSeconds` | `0.4` | Lama tombol ditahan dalam detik, 0.3–3 |
| `Controller` | `1` | `0` untuk mematikan jawaban lewat controller |
| `Sounds` | `1` | Efek suara |
| `GameFonts` | `1` | Font asli RDR2 |
| `HandleOtherMods` | `1` | Tahan juga honor yang ditulis mod lain |
| `AllowOtherGameVersion` | `0` | Paksa jalan di versi game lain. Berisiko, lihat [Masalah umum](#masalah-umum) |

Pilihan tombol: `V`, `Right`, `Left`, `Up`, `Down`, `PageUp`, `PageDown`, `Enter`, `Delete`. Kalau `AcceptKey` dan `RejectKey` sama, ketuk berarti terima dan tahan berarti tolak. Kalau beda, dua-duanya ditahan. Controller selalu memakai View.

Hasil pengali dibulatkan menjauhi nol, jadi −5 menjadi −3 dan −1 tetap −1.

## Masalah umum

<details>
<summary><b>Kartunya tidak pernah muncul</b></summary>

Buka `scripts\HonorConfirm.log`.
- **File-nya tidak ada:** mod belum dimuat. Periksa ScriptHookRDR2 dan ScriptHookRDR2DotNet-V2.
- **Ada tulisan "Mod dimatikan":** versi game lu bukan 1.0.1491.50.
</details>

<details>
<summary><b>Muncul tulisan <code>&lt;FONT ...&gt;</code> di layar</b></summary>

Ubah `GameFonts=0` di `HonorConfirm.ini`.
</details>

<details>
<summary><b>Notifikasi "+" atau "−" sudah muncul sebelum gue menjawab</b></summary>

Itu notifikasi bawaan RDR2. Honornya tetap ditahan sampai lu menjawab. Notifikasinya dibiarkan karena menghapusnya bisa ikut menghapus notifikasi lain.
</details>

<details>
<summary><b>Bisa dipakai di versi game lain?</b></summary>

Secara bawaan tidak. Lokasi data honor di memori bisa berbeda di tiap versi, dan menulis ke tempat yang salah bisa merusak save. `AllowOtherGameVersion=1` melewati pengaman ini. Cadangkan save lu dulu.
</details>

<details>
<summary><b>Keluar atau memuat save saat pertanyaan masih tampil</b></summary>

Honor yang belum dijawab dibatalkan.
</details>

Masih bermasalah? [Buat laporan](https://github.com/NixxyHorwitz/HonorConfirm/issues/new/choose) dan sertakan isi `HonorConfirm.log`.

## Cara kerja

1. Setiap frame, mod membaca nilai honor dan statistik jumlah kejadian honor milik game.
2. Kalau keduanya berubah, itu kejadian honor sungguhan. Nilainya langsung dikembalikan dan masuk antrean.
3. Setelah diterima, nilai yang sudah dikalikan ditulis ke game.
4. Perubahan tanpa kejadian dianggap dari mod lain. Lompatan lebih dari 40 poin dibiarkan karena biasanya berasal dari trainer.

| File | Isi |
|---|---|
| [`HonorEngine.cs`](src/HonorEngine.cs) | Aturan honor, antrean, dan hitungan mundur. Tidak bergantung pada game |
| [`HoldInput.cs`](src/HoldInput.cs) | Logika menahan tombol |
| [`HonorCard.cs`](src/HonorCard.cs) | Tata letak dan animasi kartu |
| [`GamePrompts.cs`](src/GamePrompts.cs) | Prompt tombol bawaan RDR2 |
| [`GameCanvas.cs`](src/GameCanvas.cs) | Menggambar tekstur dan teks |
| [`HonorConfirmScript.cs`](src/HonorConfirmScript.cs) | Penghubung semua bagian ke game |

## Build sendiri

Tidak perlu Visual Studio, cukup compiler C# bawaan Windows.

```powershell
git clone https://github.com/NixxyHorwitz/HonorConfirm.git
cd HonorConfirm
powershell -ExecutionPolicy Bypass -File .\build.ps1 -GameDir "D:\Games\Red Dead Redemption 2"
```

Hasilnya ada di folder `build`. Untuk menjalankan tes logika saja tanpa game, pakai `-TestsOnly`.

## Kredit

- [Alexander Blade](http://www.dev-c.com/rdr2/scripthookrdr2/) untuk ScriptHookRDR2.
- [Halen84](https://github.com/Halen84), Saltyq, dan crosire untuk ScriptHookRDR2DotNet-V2.
- [alloc8or](https://github.com/alloc8or/rdr3-nativedb-data) dan [femga](https://github.com/femga/rdr3_discoveries) untuk dokumentasi native, tekstur, dan input RDR2.

## Lisensi

Kode berlisensi [MIT](LICENSE). Mod ini buatan penggemar dan tidak terkait dengan Rockstar Games atau Take-Two Interactive. Red Dead Redemption 2 beserta tekstur, font, dan suaranya adalah milik mereka. Paket mod tidak berisi file game. Gambar contoh di `docs/` memuat tekstur game dan tidak termasuk dalam lisensi MIT.
