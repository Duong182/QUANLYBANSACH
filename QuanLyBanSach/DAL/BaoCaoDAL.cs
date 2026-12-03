using System;
using System.Data;
using System.Data.SqlClient;
using QuanLyBanSach.DTO;
using QuanLyNhaSach;   // Chứa lớp KetNoi của TV1

namespace QuanLyBanSach.DAL
{
    public class BaoCaoDAL
    {
        /// <summary>Tổng hợp số hóa đơn, doanh thu, giá vốn trong khoảng thời gian.</summary>
        public BaoCaoDTO LayBaoCaoTongHop(DateTime tuNgay, DateTime denNgay)
        {
            string sql = @"SELECT COUNT(DISTINCT hd.MaHoaDon) AS SoHoaDon,
                                  ISNULL(SUM(ct.SoLuong * ct.DonGiaBan), 0) AS DoanhThu,
                                  ISNULL(SUM(ct.SoLuong * ct.DonGiaMua), 0) AS GiaVon
                           FROM HoaDon hd
                           INNER JOIN ChiTietHoaDon ct ON hd.MaHoaDon = ct.MaHoaDon
                           WHERE hd.NgayLap >= @Tu AND hd.NgayLap < @Den";

            DataTable dt = LayDuLieu(sql, tuNgay, denNgay);
            DataRow r = dt.Rows[0];
            return new BaoCaoDTO
            {
                SoHoaDon = Convert.ToInt32(r["SoHoaDon"]),
                DoanhThu = Convert.ToDecimal(r["DoanhThu"]),
                GiaVon = Convert.ToDecimal(r["GiaVon"])
            };
        }

        /// <summary>Doanh thu và lợi nhuận chia theo từng ngày.</summary>
        public DataTable LayBaoCaoTheoNgay(DateTime tuNgay, DateTime denNgay)
        {
            string sql = @"SELECT CAST(hd.NgayLap AS DATE) AS Ngay,
                                  COUNT(DISTINCT hd.MaHoaDon) AS SoHoaDon,
                                  SUM(ct.SoLuong * ct.DonGiaBan) AS DoanhThu,
                                  SUM(ct.SoLuong * (ct.DonGiaBan - ct.DonGiaMua)) AS LoiNhuan
                           FROM HoaDon hd
                           INNER JOIN ChiTietHoaDon ct ON hd.MaHoaDon = ct.MaHoaDon
                           WHERE hd.NgayLap >= @Tu AND hd.NgayLap < @Den
                           GROUP BY CAST(hd.NgayLap AS DATE)
                           ORDER BY Ngay";

            return LayDuLieu(sql, tuNgay, denNgay);
        }

        /// <summary>Chạy SELECT có 2 tham số ngày. Lọc [tuNgay, hết ngày denNgay].</summary>
        private DataTable LayDuLieu(string sql, DateTime tuNgay, DateTime denNgay)
        {
            using (SqlConnection conn = KetNoi.TaoKetNoi())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@Tu", SqlDbType.DateTime2).Value = tuNgay.Date;
                // < ngày kế tiếp thì lấy đủ cả ngày cuối, kể cả hóa đơn lập sau 00:00
                cmd.Parameters.Add("@Den", SqlDbType.DateTime2).Value = denNgay.Date.AddDays(1);

                DataTable dt = new DataTable();
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
                return dt;
            }
        }
    }
}