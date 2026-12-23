# DreamPad
Soundboard desktop Windows eksperimental, dibuat dengan bantuan Skydive untuk proyek DreamPad.
## Mulai
1. Di Windows dengan .NET Framework 4.x, jalankan `build.cmd`.
2. Buka `build\DreamPad.exe`.
3. Pilih sound untuk salah satu dari 20 slot. Klik nama slot untuk memutar.
4. Klik Atur tombol, lalu tekan tombol atau kombinasi Ctrl, Alt, dan Shift. Tutup dialog untuk batal; Hapus shortcut menghapus hanya shortcut.
5. Stop semua menghentikan pemutaran. Penggeser mengatur volume. Hapus mengosongkan slot, bukan menghapus file aslinya.
## Shortcut
Shortcut bekerja saat jendela DreamPad aktif. Centang Shortcut global agar bekerja saat aplikasi lain aktif. Global dimulai dalam keadaan mati setiap kali aplikasi dibuka.
Shortcut global didaftarkan ke Windows dan dapat mengambil tombol dari aplikasi lain. Hindari tombol tunggal yang biasa dipakai mengetik. Jika Windows atau aplikasi lain sudah memakai kombinasi itu, status menampilkan slot yang gagal; pilih kombinasi lain.
Sebagian tombol dan kombinasi yang dicadangkan Windows (termasuk tombol Windows) tidak tersedia. Ctrl, Alt, dan Shift hanya dipakai sebagai pengubah bersama tombol lain.
## Suara dan penyimpanan
Pemilih mendukung MP3, WAV, dan WMA; pemutaran bergantung pada codec Windows. Beberapa slot dapat diputar bersamaan. Menekan slot yang sedang diputar akan memulainya lagi.
Referensi file, shortcut, dan volume disimpan di `%APPDATA%\DreamPad\settings.xml`. File suara tidak disalin ke proyek. Jika file dipindah atau dihapus, pilih ulang file tersebut.
Versi ini memakai perangkat output default Windows. Belum ada routing ke mikrofon virtual atau pemilihan perangkat seperti fitur Soundpad. Tidak ada audio yang dikirim ke repo.
## Proyek
`DreamPad.cs` berisi aplikasi WinForms dan pemutar WPF; `build.cmd` menggunakan compiler .NET Framework bawaan Windows. Hasil build di folder `build` tidak disertakan ke Git.
Remote tujuan: `git@github.com:azzambayanhaq/dreampad.git`. Upload dilakukan terpisah setelah perubahan siap ditinjau.
