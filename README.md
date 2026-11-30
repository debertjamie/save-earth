# save-earth

Daily tracker app for greener lifestyle and carbon reduction

Group Dua Empat  
Ketua Kelompok: Debert Jamie Chanderson - 24/540062/TK/59896  
Anggota 1: Debert Jamie Chanderson - 24/540062/TK/59896  
Anggota 2: Muhammad Falah Aufa Anggara - 24/540500/TK/59995  
Anggota 3: Harum Satiti Astyanti - 24/543492/TK/60398

## Requirements

- Windows 10 atau 11
- .NET 10 SDK
- Database PostgreSQL (Supabase). Opsional, lihat bagian Mode offline

## Run Instructions

1. Salin `SaveEarth/appsettings.example.json` menjadi `SaveEarth/appsettings.local.json`.
2. Isi `ConnectionString` dengan connection string Supabase dalam format Npgsql:
   ```
   Host=HOST-POOLER;Port=5432;Database=postgres;Username=postgres.KODE-PROYEK;Password=PASSWORD;SSL Mode=Require;Trust Server Certificate=true
   ```
3. Jalankan aplikasi dari folder repositori:
   ```
   dotnet run --project SaveEarth
   ```

Saat pertama terhubung, aplikasi membuat semua tabel dan mengisi challenge serta survei bawaan secara otomatis

Connection string juga bisa diberikan lewat environment variable `SAVEEARTH_DB`. Nilai ini dipakai lebih dulu daripada isi file

## Admin Account

1. Isi `AdminPassword` di `appsettings.local.json`, atau lewat environment variable `SAVEEARTH_ADMIN_PASSWORD`
2. Buka aplikasi sekali supaya akun admin dibuat
3. Masuk dengan email `admin@saveearth.com` dan password tersebut. Menu **Admin** akan muncul di sidebar

Kalau `AdminPassword` kosong, akun admin tidak dibuat. Kalau password diganti, akun admin ikut memakai password baru saat aplikasi dibuka berikutnya

## Mode Offline

Kalau connection string tidak diisi atau database tidak bisa dihubungi, aplikasi tetap berjalan dengan data contoh. Di halaman Login tertulis "Mode: Offline · data tidak tersimpan". Akun dan catatan yang dibuat dalam mode ini hilang begitu aplikasi ditutup

## Safety

`appsettings.local.json` berisi password database dan sudah masuk `.gitignore`