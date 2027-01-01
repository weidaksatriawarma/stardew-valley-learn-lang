# Mandarin Capture

Mod SMAPI open source (MIT) untuk belajar Mandarin lewat Stardew Valley 1.6.

Fork dari [Language Switcher](https://github.com/vilalotteria/StardewValleyMod-LanguageSwitcher) oleh vilalotteria (versi 1.0.5, commit `e1e65e6`). Tambahan di sini: simpan kalimat ke CSV untuk Anki. Jangan pasang bersamaan dengan mod aslinya karena tombolnya sama.

Status: versi awal (0.1.0). Daftar kata di menu sudah dicoba di game (Windows, Stardew Valley 1.6.15, SMAPI 4.5.2); tata letaknya masih disempurnakan dan panel dialog NPC belum diverifikasi.

## Tombol

| Tombol | Fungsi |
|---|---|
| `K` | Ganti bahasa game (Mandarin ↔ bahasa semula) |
| `L` | Riwayat dialog; di dalamnya `K` menampilkan terjemahan |
| `F8` | Simpan kalimat NPC terakhir ke `captured.csv` |
| `F9` | Tampilkan/sembunyikan panel Pinyin dan English |
| `F10` | Tampilkan/sembunyikan daftar kata di samping menu |

Arahkan mouse ke teks Mandarin di menu, layar judul, atau pembuatan karakter untuk melihat kartu yang sama. Panel muncul di atas dialog NPC: tiap kata berisi Pinyin, Hanzi, dan arti English, lalu kalimat English dari game. Pinyin dan arti dipilih otomatis dari kamus, jadi kata bermakna ganda bisa salah.

Riwayat dialog hanya ada selama game berjalan. Kalimat yang disimpan dengan `F8` tetap ada di file.

## Build

1. Pasang [SMAPI](https://smapi.io) 4.5.0 atau lebih baru dan jalankan game sekali.
2. Pasang .NET SDK (6 atau lebih baru).
3. Tutup game, lalu jalankan `dotnet build` di folder ini. Mod otomatis disalin ke folder `Mods` game.

## Struktur

```
src/MandarinCapture/
  ModEntry.cs, ModConfig.cs   titik masuk dan konfigurasi
  Dialogue/                   data dialog dan ekspor Anki
  Menus/                      jendela riwayat dan pengaturan
  Integrations/               API mod lain (GMCM)
  i18n/                       teks terjemahan
  manifest.json
```

Zip rilis: `dotnet build -c Release`, hasilnya di `src/MandarinCapture/bin/Release/net6.0/`.

## Impor ke Anki

File ada di `Mods/MandarinCapture/captured.csv`. Kolomnya: Mandarin, bahasa pasangan (misalnya English), nama NPC, Pinyin.

Repo ini tidak menyertakan aset atau teks dari game.

## Kredit

- [Language Switcher](https://github.com/vilalotteria/StardewValleyMod-LanguageSwitcher) oleh vilalotteria (MIT).
- Kamus [CC-CEDICT](https://www.mdbg.net/chinese/dictionary?page=cc-cedict) ([CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/)). Lisensi MIT repo ini tidak berlaku untuk file kamus.
