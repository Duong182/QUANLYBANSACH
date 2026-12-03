using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Linq;
using QuanLyBanSach.DAL;
using QuanLyBanSach.DTO;

namespace QuanLyBanSach.BLL
{
    public class HoaDonBLL
    {
        private readonly HoaDonDAL dal = new HoaDonDAL();

        public DataTable LaySachDeBan() { return dal.LaySachDeBan(); }

        /// <summary>Thêm sách vào giỏ. Nếu sách đã có trong giỏ thì cộng dồn số lượng.</summary>
        public bool ThemVaoGio(BindingList<ChiTietHoaDonDTO> gio, string maSach, string tenSach,
                               decimal donGia, int tonKho, int soLuong, out string thongBao)
        {
            thongBao = "";
            if (string.IsNullOrWhiteSpace(maSach)) { thongBao = "Vui lòng chọn sách."; return false; }
            if (soLuong <= 0) { thongBao = "Số lượng phải lớn hơn 0."; return false; }

            ChiTietHoaDonDTO daCo = gio.FirstOrDefault(x => x.MaSach == maSach);
            int soLuongDaCo = daCo != null ? daCo.SoLuong : 0;
            int tongSauKhiThem = soLuong + soLuongDaCo;

            // Kiểm tra tồn kho (DAL còn kiểm tra lần nữa lúc lưu để chắc chắn)
            if (tongSauKhiThem > tonKho)
            {
                thongBao = "Không đủ tồn kho. Tồn hiện tại: " + tonKho
                           + ", trong giỏ đã có: " + soLuongDaCo;
                return false;
            }

            if (daCo != null)
            {
                daCo.SoLuong = tongSauKhiThem;
                gio.ResetBindings(); // Báo cho DataGridView vẽ lại
            }
            else
            {
                gio.Add(new ChiTietHoaDonDTO
                {
                    MaSach = maSach,
                    TenSach = tenSach,
                    SoLuong = soLuong,
                    DonGiaBan = donGia
                });
            }
            return true;
        }

        public decimal TinhTongTien(IEnumerable<ChiTietHoaDonDTO> gio)
        {
            return gio.Sum(x => x.ThanhTien);
        }

        /// <summary>Kiểm tra nghiệp vụ rồi lập hóa đơn (DAL xử lý Transaction).</summary>
        public bool LapHoaDon(string tenKhach, DateTime ngayLap,
                              List<ChiTietHoaDonDTO> dsChiTiet,
                              out string maHoaDon, out string thongBao)
        {
            maHoaDon = "";
            thongBao = "";
            if (dsChiTiet == null || dsChiTiet.Count == 0)
            {
                thongBao = "Hóa đơn chưa có sách nào.";
                return false;
            }
            try
            {
                HoaDonDTO hd = new HoaDonDTO
                {
                    NgayLap = ngayLap,
                    TenKhachHang = string.IsNullOrWhiteSpace(tenKhach) ? "Khách lẻ" : tenKhach.Trim(),
                    TongTien = TinhTongTien(dsChiTiet)
                };
                maHoaDon = dal.LapHoaDon(hd, dsChiTiet);
                return true;
            }
            catch (Exception ex)
            {
                thongBao = ex.Message; // Gồm cả lỗi "không đủ tồn kho" từ DAL
                return false;
            }
        }
    }
}