using System;

namespace QuanLyBanSach.DTO
{
    /// <summary>Thông tin một hóa đơn bán hàng.</summary>
    public class HoaDonDTO
    {
        public string MaHoaDon { get; set; }       // Mã dạng HD001 (varchar)
        public int MaKhachHang { get; set; }       // Khóa ngoại tới bảng KhachHang
        public string TenKhachHang { get; set; }   // Dùng khi lập hóa đơn để tìm hoặc tạo khách
        public DateTime NgayLap { get; set; }
        public decimal TongTien { get; set; }
    }
}