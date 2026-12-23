# DreamPad
Soundboard desktop Windows eksperimental, dibuat dengan bantuan Skydive untuk proyek DreamPad. Antarmuka memakai gaya neumorphism lembut dengan palet `#FFCAD4`, `#F4ACB7`, `#9D8189`, dan `#FFE5D9`.
## Mulai
1. Di Windows dengan .NET Framework 4.x, jalankan `build.cmd`.
2. Buka `build\DreamPad.exe`.
3. Pilih sound untuk salah satu dari 20 slot. Klik nama slot untuk memutar.
4. Klik Atur tombol, lalu tekan tombol atau kombinasi Ctrl, Alt, dan Shift. Tutup dialog untuk batal; Hapus shortcut menghapus hanya shortcut. Atur shortcut stop untuk menghentikan semua suara lewat tombol khusus.
5. Stop semua menghentikan pemutaran. Penggeser mengatur volume. Hapus mengosongkan slot, bukan menghapus file aslinya.
6. Pengaturan audio memilih output lokal (suara yang kamu dengar), output virtual (VB-CABLE untuk Discord/game), dan input mikrofon. DreamPad mengirim soundboard ke output lokal sekaligus output virtual, lalu meneruskan mic fisik ke output virtual secara otomatis selama aplikasi berjalan sehingga mic + soundboard masuk ke satu microphone virtual. Di Discord/Valorant pilih input `CABLE Output (VB-Audio Virtual Cable)`; biarkan output tetap di speaker/headset. Gunakan headphone agar tidak feedback.
## Shortcut
Shortcut bekerja saat jendela DreamPad aktif. Centang Shortcut global agar bekerja saat aplikasi lain aktif. Global dimulai dalam keadaan mati setiap kali aplikasi dibuka.
Shortcut global didaftarkan ke Windows dan dapat mengambil tombol dari aplikasi lain. Hindari tombol tunggal yang biasa dipakai mengetik. Jika Windows atau aplikasi lain sudah memakai kombinasi itu, status menampilkan slot yang gagal; pilih kombinasi lain.
Sebagian tombol dan kombinasi yang dicadangkan Windows (termasuk tombol Windows) tidak tersedia. Ctrl, Alt, dan Shift hanya dipakai sebagai pengubah bersama tombol lain.
## Suara dan penyimpanan
Pemilih mendukung MP3, WAV, dan WMA; pemutaran bergantung pada codec Windows. Beberapa slot dapat diputar bersamaan. Menekan slot yang sedang diputar akan memulainya lagi. Output lokal dapat dipilih di Pengaturan audio; Default Windows memakai perangkat output bawaan sistem. Output virtual otomatis mendeteksi perangkat bernama `CABLE Input` bila belum dipilih. Jika output tersimpan tidak ditemukan, pemutaran berhenti sampai output dipilih ulang.
Referensi file, shortcut, volume, dan pilihan perangkat disimpan di `%APPDATA%\DreamPad\settings.xml`. File suara tidak disalin ke proyek. Jika file dipindah atau dihapus, pilih ulang file tersebut.
DreamPad memakai DirectShow untuk memutar soundboard ke dua output (lokal + virtual) dan meneruskan input mikrofon ke output virtual. Fitur virtual mic memerlukan driver audio virtual VB-CABLE yang terpasang di Windows; aplikasi VoiceMeeter tidak diperlukan. Pilihan perangkat disimpan, dan mic otomatis aktif kembali saat aplikasi mulai. Tidak ada audio yang dikirim ke repo.
## Proyek
`DreamPad.cs` berisi aplikasi WinForms, pengaturan shortcut, dan penyimpanan; `Theme.cs` berisi tema neumorphism, tombol, panel, checkbox, slider, dan label status; `AudioRouting.cs` berisi interop DirectShow untuk pemutar dan penerusan mic; `AudioSettings.cs` berisi routing output lokal + virtual dan dialog pengaturan audio. `DreamPad.ico` menyediakan ikon aplikasi. `build.cmd` menggunakan compiler .NET Framework bawaan Windows, menghasilkan `build\DreamPad.exe`, lalu mengemas rilis `build\DreamPad-1.2.0-win.zip` berisi exe dan README. Folder `build` tidak disertakan ke Git.
Remote tujuan: `git@github.com:azzambayanhaq/dreampad.git`. Upload dilakukan terpisah setelah perubahan siap ditinjau.
