USE QuanLyNhaSach;
GO

-- 1. Thêm cột GiaMua cho bảng Sach (chỉ thêm nếu chưa có)
IF COL_LENGTH(N'dbo.Sach', N'GiaMua') IS NULL
    ALTER TABLE dbo.Sach
    ADD GiaMua decimal(18, 2) NOT NULL
        CONSTRAINT DF_Sach_GiaMua DEFAULT 0;
GO

-- 2. Giá mua mẫu (chỉ cập nhật sách chưa có giá mua)
UPDATE dbo.Sach
SET GiaMua = CASE MaSach
        WHEN 'S001' THEN 85000
        WHEN 'S002' THEN 60000
        WHEN 'S003' THEN 70000
        WHEN 'S004' THEN 100000
        ELSE GiaMua END
WHERE GiaMua = 0;
GO

-- 3. Bảng Kho (tồn kho)
IF OBJECT_ID(N'dbo.Kho', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Kho
    (
        MaSach     varchar(20) NOT NULL CONSTRAINT PK_Kho PRIMARY KEY,
        SoLuongTon int NOT NULL CONSTRAINT DF_Kho_SoLuongTon DEFAULT 0,
        CONSTRAINT FK_Kho_Sach FOREIGN KEY (MaSach) REFERENCES dbo.Sach (MaSach),
        CONSTRAINT CK_Kho_SoLuongTon CHECK (SoLuongTon >= 0)
    );
END
GO

-- 4. Tồn kho mẫu (S004 chỉ còn 5 để test chặn vượt tồn)
INSERT INTO dbo.Kho (MaSach, SoLuongTon)
SELECT s.MaSach, CASE WHEN s.MaSach = 'S004' THEN 5 ELSE 50 END
FROM dbo.Sach s
WHERE NOT EXISTS (SELECT 1 FROM dbo.Kho k WHERE k.MaSach = s.MaSach);
GO

-- 5. Bảng ChiTietHoaDon (phần của TV4)
IF OBJECT_ID(N'dbo.ChiTietHoaDon', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChiTietHoaDon
    (
        MaHoaDon  varchar(20)    NOT NULL,
        MaSach    varchar(20)    NOT NULL,
        SoLuong   int            NOT NULL,
        DonGiaBan decimal(18, 2) NOT NULL,
        DonGiaMua decimal(18, 2) NOT NULL CONSTRAINT DF_CTHD_DonGiaMua DEFAULT 0,
        CONSTRAINT PK_ChiTietHoaDon PRIMARY KEY (MaHoaDon, MaSach),
        CONSTRAINT FK_CTHD_HoaDon FOREIGN KEY (MaHoaDon) REFERENCES dbo.HoaDon (MaHoaDon),
        CONSTRAINT FK_CTHD_Sach FOREIGN KEY (MaSach) REFERENCES dbo.Sach (MaSach),
        CONSTRAINT CK_CTHD_SoLuong CHECK (SoLuong > 0)
    );
END
GO

-- 6. Chi tiết mẫu cho 2 hóa đơn có sẵn (khớp TongTien của HD001, HD002)
IF NOT EXISTS (SELECT 1 FROM dbo.ChiTietHoaDon)
BEGIN
    INSERT INTO dbo.ChiTietHoaDon (MaHoaDon, MaSach, SoLuong, DonGiaBan, DonGiaMua)
    VALUES ('HD001', 'S001', 1, 120000, 85000),
           ('HD002', 'S002', 1,  89000, 60000),
           ('HD002', 'S003', 1, 105000, 70000);
END
GO