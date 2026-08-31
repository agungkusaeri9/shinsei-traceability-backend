# Catatan Perubahan (Changelog) - Backend API

Seluruh perubahan penting pada layanan Backend API **Shinsei Traceability System** didokumentasikan dalam file ini.

Format penulisan mengacu pada standar [Keep a Changelog](https://keepachangelog.com/id-ID/1.0.0/) dan [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [0.1.0-alpha] - 2026-08-31

### 🚀 Fitur Baru (Added)

* **Fitur Tipe Rak (`Type`) pada Master Lokasi**:
  * Menambahkan kolom `Type` (`varchar(50)`) pada tabel `locations` dan entitas `Location` (khusus level `RACK`).
  * Menambahkan migrasi database `AddTypeToLocation` beserta auto-update untuk menetapkan tipe `PCB` pada rak bawaan: **RAK A, B, C, K, L**.
  * Menambahkan properti `Type` pada `LocationDto`, `RackDto`, `RackCreateDto`, `RackUpdateDto`, dan `RackFilter`.
  * Menambahkan dukungan filter parameter `Type` pada query `RackService.GetAllAsync` dan `RackService.GetAllWithoutPagination`.

* **Penyimpanan Lokasi pada Transaksi WH Stock In**:
  * Menambahkan kolom `LocationId` dan navigasi relasi `Location` pada entitas `WhStockIn` dan tabel `wh_stock_ins`.
  * Menambahkan field `LocationId` dan `LocationName` pada `WhStockInDto` serta `WhStockInCreateDto`.
  * Menambahkan konfigurasi Entity Framework `WhStockInConfiguration` dan migrasi database terkait.

* **Validasi Master Lokasi saat WH Stock In (`WhStockInService`)**:
  * Menerapkan validasi kecocokan lokasi yang di-scan/dipilih terhadap master lokasi part:
    * **Part Tipe PCB**: Validasi dicocokkan hingga level **RACK**.
    * **Part Tipe Non-PCB**: Validasi dicocokkan hingga level **BIN** (Rack, Shelf, Bin).
  * Menambahkan pesan error deskriptif yang menyertakan informasi master lokasi yang seharusnya jika terjadi ketidaksesuaian lokasi.

* **Pengurutan FIFO Stok Part Batch (`PartBatchService`)**:
  * Menyempurnakan `GetAvailableByPartIdAsync` untuk mengurutkan batch part yang tersedia secara FIFO (`CreatedAt` -> `ExpiredDate` -> `StkNumber`) dan mendukung status `AVAILABLE`.

---

### 🔄 Perubahan (Changed)

* **Pembaruan Desain Cetak PDF QR Lokasi Rak (`LocationService.cs`)**:
  * Format cetak menggunakan layout grid **4 kolom** per baris kertas A4 dengan tinggi card kompak **2.0 cm**.
  * **Layout Khusus PCB**:
    * Kolom Kiri: Menampilkan hierarki teks **Rack** (atas), **Shelf** (tengah), dan **Bin** (bawah).
    * Kolom Kanan: Menampilkan **hanya QR Code** (1.2 x 1.2 cm) tanpa label teks.
  * **Layout Khusus Non-PCB**:
    * Kolom Kiri: Menampilkan **Part Code** (7.5pt Bold) dan **Part Number** (6.5pt).
    * Kolom Kanan: Menampilkan **QR Code** (0.9 x 0.9 cm) beserta **label teks lokasi** di bawahnya (5.0pt Bold).

* **Penyesuaian Service Master & Dashboard**:
  * Menyesuaikan `WarehouseDashboardService` dan `LocationService` agar membaca data lokasi part langsung melalui relasi `Part.PartLocations`.

---

### 🗑️ Dihapus (Removed)

* **Relasi Lokasi pada Part Acceptance**:
  * Menghapus kolom `LocationId` dan relasi `Location` dari entitas `PartAcceptance`, konfigurasi EF Core, dan DTO (`PartAcceptanceDto`, Create/Update DTO).
  * Menghapus aturan validasi `LocationId` pada `PartAcceptanceValidator`.
  * Menerapkan migrasi database `RemoveLocationIdFromPartAcceptance_AddLocationIdToWhStockIn`.

* **Prefix / Suffix Posisi pada QR PDF**:
  * Menghapus teks posisi `FRONT` dan `BACK` dari payload QR maupun teks label lokasi cetak PDF.
