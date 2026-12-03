namespace QuanLyBanSach.DTO
{
    /// <summary>Kết quả báo cáo tổng hợp: số hóa đơn, doanh thu, giá vốn, lợi nhuận.</summary>
    public class BaoCaoDTO
    {
        public int SoHoaDon { get; set; }
        public decimal DoanhThu { get; set; }
        public decimal GiaVon { get; set; }
        public decimal LoiNhuan { get { return DoanhThu - GiaVon; } }
    }
}