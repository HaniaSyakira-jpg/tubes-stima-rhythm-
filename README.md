# RhythmBot - Robocode Tank Royale

RhythmBot merupakan bot berbasis algoritma greedy yang dibuat untuk permainan Robocode Tank Royale. Bot ini dirancang menggunakan strategi hybrid greedy yang menggabungkan radar lock, predictive aiming, adaptive firepower, serta evasive movement agar mampu bertahan dan menyerang secara efektif baik pada mode duel maupun battle royale.

---

# Penjelasan Singkat Algoritma Greedy

Algoritma greedy merupakan metode penyelesaian masalah dengan memilih keputusan terbaik pada setiap kondisi saat itu juga atau biasa disebut local optimum.

Pada RhythmBot, pendekatan greedy digunakan untuk:
- memilih target musuh,
- menentukan arah movement,
- menentukan besar firepower,
- menentukan kapan dodge,
- dan menentukan kapan radar melakukan sweep atau lock.

Strategi utama yang digunakan adalah Hybrid Greedy Strategy, yaitu kombinasi antara offense dan defense agar bot tetap agresif namun tidak boros energi.

Implementasi greedy pada RhythmBot:
- memilih target berdasarkan jarak dan energi,
- menggunakan predictive aiming untuk meningkatkan akurasi,
- menggunakan adaptive firepower untuk menghemat energi,
- menggunakan dodge movement agar lebih sulit ditembak,
- menggunakan radar sweep saat battle royale.

---

# Requirement Program

Sebelum menjalankan bot, pastikan perangkat sudah memiliki software berikut:

## Software Requirement

- Java 11 atau lebih baru
- .NET SDK 8 atau lebih baru
- Robocode Tank Royale GUI
- Visual Studio Code (opsional)

---

# Instalasi Program

## 1. Install .NET SDK

Download .NET SDK:
https://dotnet.microsoft.com/en-us/download

---

## 2. Download Robocode Tank Royale

Download Robocode Tank Royale GUI:
https://github.com/robocode-dev/tank-royale/releases

---

## 3. Install Bot API

Masuk ke folder project lalu jalankan command berikut:

```powershell
dotnet add package Robocode.TankRoyale.BotApi
```

---

# Cara Menjalankan Program

## 1. Jalankan Robocode GUI

Buka terminal pada folder GUI Robocode lalu jalankan:

```powershell
java -jar robocode-tankroyale-gui-0.xx.x.jar
```

GUI Robocode akan otomatis menjalankan game server.

---

## 2. Masuk ke Folder Bot

Contoh:

```powershell
cd src/main-bot/rhythm-bot
```

---

## 3. Tambahkan SERVER_SECRET

```powershell
$env:SERVER_SECRET="YOUR_SERVER_SECRET"
```

SERVER_SECRET dapat dilihat pada Robocode GUI.

---

## 4. Jalankan Bot

```powershell
dotnet run
```

---

# Struktur Repository

```text
Tubes_NamaKelompok
│
├── src
│   ├── main-bot
│   │   └── rhythm-bot
│   │       ├── RhythmBot.cs
│   │       ├── RhythmBot.json
│   │       └── rhythm-bot.csproj
│
├── doc
│   └── NamaKelompok.pdf
│
└── README.md
```

---

# Fitur RhythmBot

## 1. Radar Lock
Radar akan fokus mengikuti target utama agar posisi musuh terus diperbarui.

## 2. Radar Sweep
Pada mode battle royale, radar akan melakukan sweep secara berkala agar bot dapat mendeteksi musuh lain.

## 3. Predictive Aiming
Bot memprediksi posisi musuh berdasarkan arah dan kecepatan gerak target sebelum menembak.

## 4. Adaptive Firepower
Firepower disesuaikan dengan:
- jarak musuh,
- energi bot,
- dan kondisi arena.

## 5. Evasive Movement
Bot bergerak menyamping dan melakukan dodge movement agar lebih sulit ditembak.

## 6. Wall Smoothing
Movement bot dibuat agar tidak mudah menabrak dinding arena.

---

# Cara Kerja Bot

1. Bot melakukan scan arena menggunakan radar.
2. Bot memilih target terbaik berdasarkan kondisi musuh.
3. Radar akan melakukan lock pada target utama.
4. Gun akan memprediksi posisi musuh menggunakan predictive aiming.
5. Bot menembak menggunakan adaptive firepower.
6. Bot melakukan dodge movement agar sulit terkena peluru.
7. Pada mode battle royale, radar melakukan sweep untuk mencari musuh lain.
8. Jika terkena peluru, bot akan melakukan panic movement dan mengubah arah gerak.

---

# Pengujian Bot

## Pengujian Duel 1 vs 1

Pada pengujian melawan Wen Bot selama 10 ronde, RhythmBot berhasil memperoleh skor lebih tinggi dan memenangkan sebagian besar ronde. Hal ini menunjukkan bahwa radar lock dan predictive aiming bekerja cukup baik pada mode duel.

## Pengujian Battle Royale

Pada pengujian melawan beberapa bot sekaligus, RhythmBot mampu bertahan lebih lama karena menggunakan radar sweep dan panic movement. Bot juga tetap mampu menghasilkan damage yang cukup tinggi.

## Pengujian Penghematan Energi

Penghematan energi dilakukan menggunakan adaptive firepower dan smart fire control. Bot hanya menembak ketika aim sudah cukup tepat sehingga energi tidak banyak terbuang akibat peluru yang meleset.

---

# Author

| Nama | NIM |
|---|---|
| Refin Agus Saputra | 124140126 |
| Hania Syakira | 124140114 |
| Yowen Daniel | 124140120 |

Program Studi Teknik Informatika  
Institut Teknologi Sumatera (ITERA)

---

# Referensi

- https://robocode.dev/
- https://github.com/robocode-dev/tank-royale
- https://dotnet.microsoft.com/
- https://www.nuget.org/packages/Robocode.TankRoyale.BotApi
- https://mitpress.mit.edu/9780262033848/introduction-to-algorithms/