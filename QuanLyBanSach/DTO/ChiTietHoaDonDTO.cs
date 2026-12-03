namespace QuanLyBanSach.DTO
{
    /// <summary>Một dòng sách trong hóa đơn đang lập (giỏ hàng).</summary>
    public class ChiTietHoaDonDTO
    {
        public string MaSach { get; set; }
        public string TenSach { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGiaBan { get; set; }

        // Thành tiền tính tự động, không lưu DB
        public decimal ThanhTien { get { return SoLuong * DonGiaBan; } }
    }
}