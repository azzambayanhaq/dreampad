# DreamPad
Soundboard desktop Windows eksperimental, dibuat dengan bantuan Skydive untuk proyek DreamPad. Antarmuka memakai gaya neumorphism lembut dengan palet `#FFCAD4`, `#F4ACB7`, `#9D8189`, dan `#FFE5D9`.
## Mulai
1. Di Windows dengan .NET Framework 4.x, jalankan `build.cmd`.
2. Buka `build\DreamPad.exe`.
3. Pilih sound untuk salah satu dari 20 slot. Klik nama slot untuk memutar.
4. Klik Atur tombol, lalu tekan tombol atau kombinasi Ctrl, Alt, dan Shift. Tutup dialog untuk batal; Hapus shortcut menghapus hanya shortcut. Atur shortcut stop untuk menghentikan semua suara lewat tombol khusus.
5. Stop semua menghentikan pemutaran. Penggeser mengatur volume. Hapus mengosongkan slot, bukan menghapus file aslinya.
6. Pengaturan audio memilih output suara untuk pemutaran berikutnya dan input mikrofon untuk monitor. Monitor meneruskan input ke output terpilih pada 80%; klik lagi untuk mematikan. Gunakan headphone atau kabel virtual agar tidak feedback.
## Shortcut
Shortcut bekerja saat jendela DreamPad aktif. Centang Shortcut global agar bekerja saat aplikasi lain aktif. Global dimulai dalam keadaan mati setiap kali aplikasi dibuka.
Shortcut global didaftarkan ke Windows dan dapat mengambil tombol dari aplikasi lain. Hindari tombol tunggal yang biasa dipakai mengetik. Jika Windows atau aplikasi lain sudah memakai kombinasi itu, status menampilkan slot yang gagal; pilih kombinasi lain.
Sebagian tombol dan kombinasi yang dicadangkan Windows (termasuk tombol Windows) tidak tersedia. Ctrl, Alt, dan Shift hanya dipakai sebagai pengubah bersama tombol lain.
## Suara dan penyimpanan
Pemilih mendukung MP3, WAV, dan WMA; pemutaran bergantung pada codec Windows. Beberapa slot dapat diputar bersamaan. Menekan slot yang sedang diputar akan memulainya lagi. Output suara dapat dipilih di Pengaturan audio; Default Windows memakai perangkat output bawaan sistem. Jika output tersimpan tidak ditemukan, pemutaran berhenti sampai output dipilih ulang.
Referensi file, shortcut, volume, dan pilihan perangkat disimpan di `%APPDATA%\DreamPad\settings.xml`. File suara tidak disalin ke proyek. Jika file dipindah atau dihapus, pilih ulang file tersebut.
Monitor mikrofon memakai DirectShow untuk menghubungkan input ke output terpilih. Fitur ini bukan routing virtual ke aplikasi lain; untuk mengirim suara DreamPad ke aplikasi seperti voice chat atau streaming, gunakan kabel audio virtual seperti VB-CABLE atau VoiceMeeter. Pilihan perangkat disimpan, tetapi monitor selalu mati saat aplikasi mulai. Tidak ada audio yang dikirim ke repo.
## Proyek
`DreamPad.cs` berisi aplikasi WinForms, pengaturan shortcut, dan penyimpanan; `Theme.cs` berisi tema neumorphism, tombol, panel, checkbox, slider, dan label status; `AudioRouting.cs` berisi interop DirectShow untuk pemutar dan monitor; `AudioSettings.cs` berisi pemutar terpilih dan dialog pengaturan audio. `DreamPad.ico` menyediakan ikon aplikasi. `build.cmd` menggunakan compiler .NET Framework bawaan Windows, menghasilkan `build\DreamPad.exe`, lalu mengemas rilis `build\DreamPad-1.1.0-win.zip` berisi exe dan README. Folder `build` tidak disertakan ke Git.
Remote tujuan: `git@github.com:azzambayanhaq/dreampad.git`. Upload dilakukan terpisah setelah perubahan siap ditinjau.
