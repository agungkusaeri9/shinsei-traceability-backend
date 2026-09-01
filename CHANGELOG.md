# Catatan Perubahan (Changelog) - Backend API

Seluruh perubahan penting pada layanan Backend API **Shinsei Traceability System** didokumentasikan dalam file ini.

Format penulisan mengacu pada standar [Keep a Changelog](https://keepachangelog.com/id-ID/1.0.0/) dan [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [0.2.0-alpha] - 2026-09-01

### 🚀 Fitur Baru (Added)

* **Dashboard Pelacakan STK 6 Tahapan & Endpoint Paginated Table (`DashboardController.cs`, `DashboardService.cs`)**:
  * Mengintegrasikan dan merampingkan alur pelacakan STK menjadi 6 tahapan utama: **Part Acceptance, Stock In, Material Feeding, SMT, Assembly, Finish Good**.
  * Menambahkan endpoint `GET /api/Dashboard/stk-tracking-table` dengan server-side pagination, search, dan filtering status (`StkTrackingTableFilter`).
  * Mengonsolidasikan layanan dashboard ke dalam `IDashboardService` dan `DashboardService`.
* **Validasi Lokasi & Area Kesiapan Stock In (`AreaService.cs`, `PartHistoryService.cs`)**:
  * Menambahkan `IsWarehouseOrReceivingAreaAsync` pada `IAreaService` dan `AreaService`.
  * Menerapkan validasi `ValidateReadyForStockInAsync` pada `IPartHistoryService` untuk memastikan STK berada di area Receiving atau Warehouse sebelum di-Stock In.
  * Memperbarui `WhStockInService` dan `PartHistoryService.CreateStockInWarehouse` agar target Area di-*resolve* langsung dari master lokasi rak yang di-scan.
* **Pencatatan Riwayat Transaksi Material Feeding (`MaterialFeedingService.cs`)**:
  * Menambahkan pencatatan riwayat `PartHistory` aksi `StockOut` saat material feeding dilakukan.
  * Sanitasi validasi status case-insensitive dan mengatasi serialisasi circular Mapster.
* **Informasi Lokasi Stock In pada STK (`PartBatchDto.cs`, `PartBatchMapper.cs`, `WhStockInConfiguration.cs`)**:
  * Menambahkan properti `StockInLocation` (`rack`, `shelf`, `bin`, `position`) pada `PartBatchDto` yang dipetakan dari transaksi `WhStockIn` terakhir.
  * Memperbaiki konfigurasi relasi Entity Framework Core di `WhStockInConfiguration.cs` dengan menyematkan navigation property `WithMany(pb => pb.WhStockIns)`.
* **Endpoint STK Timelines Tracking (`StksController.cs`, `PartBatchService.cs`, `IPartBatchService.cs`)**:
  * Menambahkan endpoint `GET /api/stks/timelines` (server-side pagination, search, filter stage) dan `GET /api/stks/timelines/{stkNumber}` untuk pelacakan alur tahapan STK.
* **Penyempurnaan Validasi WH Stock In (`WhStockInService.cs`, `WhStockInDto.cs`)**:
  * Mewajibkan input `Shelf` dan `Bin` saat Stock In dan me-resolve target lokasi sampai level `BIN`.
  * Memvalidasi part bertipe PCB berdasarkan kecocokan Rak dan part lainnya berdasarkan kombinasi Rak, Shelf, dan Bin.
* **Penyempurnaan Seeder & Endpoint Reset STK (`ConfigurationsController.cs`)**:
  * Memberikan jeda selisih waktu 2 menit antara timestamp `Part Acceptance` dan `Stock In` pada seeder `seed-warehouse-stk`.
  * Memperluas cakupan penghapusan data pada `POST /api/Configurations/reset-stk` hingga tabel `orders`, `order_items`, `order_and_smt_lots`, dan `material_feedings`.
* **Fitur Hapus Order Item dan Pengembalian STK (`OrderService.cs`)**:
  * Menambahkan method `DeleteOrderItemAsync` untuk menghapus item dari order (berlaku saat order berstatus `CREATED` dan memiliki lebih dari 1 item).
  * Otomatis mengembalikan status `PartBatch` menjadi `AVAILABLE` dan mencatat riwayat transaksi `PartHistory` bertipe `StockIn` agar STK dapat digunakan kembali.
* **Endpoint Seeder Part Acceptance & Stock In (`ConfigurationsController.cs`)**:
  * Menambahkan seeder data `POST /api/Configurations/seed-warehouse-stk` untuk membuat data `PartAcceptance`, `WhStockIn`, dan dua riwayat `PartHistory` (`Acceptance` dan `StockIn`) untuk Warehouse 1 dan Warehouse 2.

---

### 🔄 Perubahan (Changed)

* **Format Pemisah QR Code dan Label Lokasi Rak (`LocationService.cs`)**:
  * Mengubah pemisah teks QR Code dan label hierarki lokasi rak pada export PDF dari tanda hubung (`-`) menjadi garis miring (`/`) (contoh: `RACK/SHELF/BIN`).
* **Penyempurnaan Kalkulasi `LatestHistory` (`PartBatchMapper.cs`)**:
  * Mengubah urutan riwayat part pada DTO mapper dari `OrderByDescending(CreatedAt)` menjadi `OrderByDescending(Id)` agar riwayat transaksi terakhir selalu akurat saat memiliki timestamp yang sama.
* **Null Safety pada `CurrentUserService.cs`**:
  * Menambahkan fallback nilai `1` pada `CurrentUserService.UserId` jika tidak terdapat claim token JWT (misal saat seeder atau integrasi background service).

---

## [0.1.0-alpha] - 2026-08-31

### 🚀 Fitur Baru (Added)

* **Fitur Tipe Rak (`Type`) pada Master Lokasi**:
  * Menambahkan kolom `Type` (`varchar(50)`) pada tabel `locations` dan entitas `Location` (khusus level `RACK`).
  * Menambahkan migrasi database `AddTypeToLocation` beserta auto-update untuk menetapkan tipe `PCB` pada rak bawaan: **RAK A, B, C, K, L**.
  * Menambahkan properti `Type` pada `LocationDto`, `RackDto`, `RackCreateDto`, `RackUpdateDto`, dan `RackFilter`.
  * Menambahkan dukungan filter parameter `Type` pada query `RackService.GetAllAsync` dan `RackService.GetAllWithoutPagination`.

* **Dukungan Area pada Pembuatan dan Pembaruan Master Part (`PartService` & `IPartAreaRepository`)**:
  * Menambahkan method `AssignAreasAsync`, `GetByPartIdAsync`, dan `DeleteByPartIdAsync` pada interface `IPartAreaRepository` dan implementasinya di `PartAreaRepository`.
  * Menginjeksi `IPartAreaRepository` ke dalam `PartService` agar sinkronisasi relasi `PartAreas` dilakukan melalui repository layer (tanpa akses `DbContext` langsung di service).
  * Menambahkan properti `AreaId` dan `AreaIds` pada `PartCreateDto` dan `PartUpdateDto`.
  * Memperbarui query return pada `PartService.UpdateAsync` untuk mengikutsertakan `PartAreas.Area`.

* **Penyimpanan & Resolusi Otomatis Lokasi pada WH Stock In**:
  * Menambahkan kolom `LocationId` dan navigasi relasi `Location` pada entitas `WhStockIn` dan tabel `wh_stock_ins`.
  * Mengganti kebutuhan `LocationId` pada `WhStockInCreateDto` menjadi `Rack` (wajib), `Shelf` (opsional), dan `Bin` (opsional).
  * `WhStockInService` otomatis mencari dan me-resolve ID lokasi di master lokasi berdasarkan kombinasi `Rack`, `Shelf`, dan `Bin` yang di-scan/dikirim oleh mobile client tanpa client harus mengetahui ID internal lokasi.
  * Menambahkan field `LocationId` dan `LocationName` pada response `WhStockInDto`.

* **Validasi Master Lokasi saat WH Stock In (`WhStockInService`)**:
  * Menerapkan validasi kecocokan lokasi yang di-scan/dipilih terhadap master lokasi part:
    * **Part Tipe PCB**: Validasi dicocokkan hingga level **RACK**.
    * **Part Tipe Non-PCB**: Validasi dicocokkan hingga level **BIN** (Rack, Shelf, Bin).
  * Menambahkan pesan error deskriptif yang menyertakan informasi master lokasi yang seharusnya jika terjadi ketidaksesuaian lokasi.

* **Pengurutan FIFO Stok Part Batch (`PartBatchService`)**:
  * Menyempurnakan `GetAvailableByPartIdAsync` untuk mengurutkan batch part yang tersedia secara FIFO (`CreatedAt` -> `ExpiredDate` -> `StkNumber`) dan mendukung status `AVAILABLE`.

* **Status Lifecycle Order & Filter Status (`OrderService`, `MaterialFeedingService`, `SmtFinishService`)**:
  * Menambahkan kolom `Status` (`varchar(50)`) pada tabel `orders` dan entitas `Order` dengan default `'CREATED'`.
  * Menambahkan migrasi database `AddStatusToOrder` beserta backfill status order yang telah berjalan.
  * Status order otomatis bertransisi:
    * `CREATED`: Saat order baru dibuat (baik By Part maupun By Product).
    * `MATERIAL_FEEDING`: Saat order telah dibuatkan proses material feeding.
    * `SMT_COMPLETED`: Saat order telah selesai pada proses SMT Finish.
* **Validasi History StockIn Gudang pada Alokasi STK (`PartBatchService`, `OrderService`)**:
  * Mengintegrasikan `IAreaService.IsWarehouseAreaAsync` untuk memastikan STK yang dialokasikan pada Order (baik Order by Model maupun Order by Part) memiliki riwayat transaksi terakhir `StockIn` di area Warehouse.
  * Mencegah STK yang baru sebatas `Acceptance` (belum di-*Stock In* ke rak gudang) teralokasi ke order produksi.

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
