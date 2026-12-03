using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QuanLyBanSach.DTO;
using QuanLyNhaSach;   // Chứa lớp KetNoi của TV1

namespace QuanLyBanSach.DAL
{
    public class HoaDonDAL
    {
        /// <summary>Lấy danh sách sách còn tồn kho để đưa vào ComboBox bán hàng.</summary>
        public DataTable LaySachDeBan()
        {
            string sql = @"SELECT s.MaSach, s.TenSach, s.GiaBia, k.SoLuongTon
                           FROM Sach s
                           INNER JOIN Kho k ON s.MaSach = k.MaSach
                           WHERE k.SoLuongTon > 0
                           ORDER BY s.TenSach";

            using (SqlConnection conn = KetNoi.TaoKetNoi())
            using (SqlDataAdapter da = new SqlDataAdapter(sql, conn))
            {
                DataTable dt = new DataTable();
                da.Fill(dt); // Fill tự mở và đóng kết nối
                return dt;
            }
        }

        /// <summary>
        /// Lập hóa đơn trong MỘT Transaction:
        /// 1) Tìm/tạo khách hàng  2) Sinh mã HD  3) Thêm HoaDon
        /// 4) Thêm ChiTietHoaDon  5) Trừ tồn kho.
        /// Bất kỳ bước nào lỗi thì Rollback toàn bộ. Trả về mã hóa đơn mới.
        /// </summary>
        public string LapHoaDon(HoaDonDTO hd, List<ChiTietHoaDonDTO> dsChiTiet)
        {
            using (SqlConnection conn = KetNoi.TaoKetNoi())
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Tìm khách theo tên, chưa có thì thêm mới
                        int maKhachHang = TimHoacTaoKhachHang(conn, tran, hd.TenKhachHang);

                        // 2. Sinh mã hóa đơn mới (HD003, HD004...)
                        string maHoaDon = SinhMaHoaDon(conn, tran);

                        // 3. Thêm hóa đơn
                        string sqlHD = @"INSERT INTO HoaDon (MaHoaDon, MaKhachHang, NgayLap, TongTien)
                                         VALUES (@MaHoaDon, @MaKhachHang, @NgayLap, @TongTien)";
                        using (SqlCommand cmd = new SqlCommand(sqlHD, conn, tran))
                        {
                            cmd.Parameters.Add("@MaHoaDon", SqlDbType.VarChar, 20).Value = maHoaDon;
                            cmd.Parameters.Add("@MaKhachHang", SqlDbType.Int).Value = maKhachHang;
                            cmd.Parameters.Add("@NgayLap", SqlDbType.DateTime2).Value = hd.NgayLap;
                            cmd.Parameters.Add("@TongTien", SqlDbType.Decimal).Value = hd.TongTien;
                            cmd.ExecuteNonQuery();
                        }

                        foreach (ChiTietHoaDonDTO ct in dsChiTiet)
                        {
                            // 4. Thêm chi tiết. DonGiaMua lấy từ Sach.GiaMua tại thời điểm bán (lưu giá vốn)
                            string sqlCT = @"INSERT INTO ChiTietHoaDon (MaHoaDon, MaSach, SoLuong, DonGiaBan, DonGiaMua)
                                             SELECT @MaHoaDon, MaSach, @SoLuong, @DonGiaBan, GiaMua
                                             FROM Sach WHERE MaSach = @MaSach";
                            using (SqlCommand cmd = new SqlCommand(sqlCT, conn, tran))
                            {
                                cmd.Parameters.Add("@MaHoaDon", SqlDbType.VarChar, 20).Value = maHoaDon;
                                cmd.Parameters.Add("@MaSach", SqlDbType.VarChar, 20).Value = ct.MaSach;
                                cmd.Parameters.Add("@SoLuong", SqlDbType.Int).Value = ct.SoLuong;
                                cmd.Parameters.Add("@DonGiaBan", SqlDbType.Decimal).Value = ct.DonGiaBan;
                                if (cmd.ExecuteNonQuery() == 0)
                                    throw new InvalidOperationException("Không tìm thấy sách: " + ct.TenSach);
                            }

                            // 5. Trừ tồn kho. Điều kiện SoLuongTon >= @SoLuong chống âm kho,
                            //    kể cả khi 2 máy cùng bán một lúc.
                            string sqlKho = @"UPDATE Kho SET SoLuongTon = SoLuongTon - @SoLuong
                                              WHERE MaSach = @MaSach AND SoLuongTon >= @SoLuong";
                            using (SqlCommand cmd = new SqlCommand(sqlKho, conn, tran))
                            {
                                cmd.Parameters.Add("@MaSach", SqlDbType.VarChar, 20).Value = ct.MaSach;
                                cmd.Parameters.Add("@SoLuong", SqlDbType.Int).Value = ct.SoLuong;
                                if (cmd.ExecuteNonQuery() == 0)
                                    throw new InvalidOperationException(
                                        "Sách \"" + ct.TenSach + "\" không đủ tồn kho.");
                            }
                        }

                        tran.Commit();   // Mọi bước thành công, ghi vĩnh viễn
                        return maHoaDon;
                    }
                    catch
                    {
                        tran.Rollback(); // Có lỗi thì hoàn tác tất cả
                        throw;           // Ném lỗi lên BLL để báo người dùng
                    }
                }
            }
        }

        /// <summary>Tìm khách theo tên; chưa có thì thêm mới. Trả về MaKhachHang.</summary>
        private int TimHoacTaoKhachHang(SqlConnection conn, SqlTransaction tran, string tenKhach)
        {
            string sqlTim = "SELECT TOP 1 MaKhachHang FROM KhachHang WHERE TenKhachHang = @Ten";
            using (SqlCommand cmd = new SqlCommand(sqlTim, conn, tran))
            {
                cmd.Parameters.Add("@Ten", SqlDbType.NVarChar, 100).Value = tenKhach;
                object kq = cmd.ExecuteScalar();
                if (kq != null) return Convert.ToInt32(kq);
            }

            string sqlThem = @"INSERT INTO KhachHang (TenKhachHang) VALUES (@Ten);
                               SELECT CAST(SCOPE_IDENTITY() AS INT);";
            using (SqlCommand cmd = new SqlCommand(sqlThem, conn, tran))
            {
                cmd.Parameters.Add("@Ten", SqlDbType.NVarChar, 100).Value = tenKhach;
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        /// <summary>
        /// Sinh mã hóa đơn kế tiếp dạng HD + 3 chữ số (HD003...).
        /// UPDLOCK + HOLDLOCK giữ khóa đến hết Transaction để 2 máy không sinh trùng mã.
        /// </summary>
        private string SinhMaHoaDon(SqlConnection conn, SqlTransaction tran)
        {
            string sql = @"SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(MaHoaDon, 3, 18) AS INT)), 0) + 1
                           FROM HoaDon WITH (UPDLOCK, HOLDLOCK)
                           WHERE MaHoaDon LIKE 'HD[0-9]%'";
            using (SqlCommand cmd = new SqlCommand(sql, conn, tran))
            {
                int soKeTiep = Convert.ToInt32(cmd.ExecuteScalar());
                return "HD" + soKeTiep.ToString("D3");
            }
        }
    }
}