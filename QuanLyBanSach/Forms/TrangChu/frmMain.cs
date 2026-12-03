using QuanLyBanSach.Forms.QuanLy;
using QuanLyBanSach.Forms.QuanLySach;
using QuanLyBanSach.Forms.ThongKe;
using QuanLyNhaSach;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;

using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using System.Data.SqlClient;
using QuanLyBanSach.Forms.BanHang;

namespace QuanLyBanSach.GUI.TrangChu
{
    public partial class frmMain : Form
    {
        public frmMain()
        {
            InitializeComponent();

            mnuSach.Click += mnuSach_Click;
            mnuLoaiSach.Click += mnuLoaiSach_Click;
            mnuTacGia.Click += mnuTacGia_Click;
            mnuThongKe.Click += mnuThongKe_Click;
            mnuThoat.Click += mnuThoat_Click;
            
            this.KeyPreview = true;
        }

        private void frmMain_Load(
           object sender, EventArgs e)
        {
            lblNguoiDung.Text =
                PhienDangNhap.Username;

            CauHinhDataGridView();

            TaiDuLieu();
        }

        private void CauHinhDataGridView()
        {
            dgvSach.AutoGenerateColumns = true;

            dgvSach.ReadOnly = true;

            dgvSach.AllowUserToAddRows = false;
            dgvSach.AllowUserToDeleteRows = false;
            dgvSach.AllowUserToResizeRows = false;

            dgvSach.RowHeadersVisible = false;

            dgvSach.MultiSelect = false;

            dgvSach.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            dgvSach.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;
        }

        private void TaiDuLieu()
        {
            lblNgay.Text = DateTime.Now.ToString(
                "dddd, dd/MM/yyyy",
                new CultureInfo("vi-VN"));

            try
            {
                TaiDanhSachSach();

                TaiThongKeTrongNgay();
            }
            catch (Exception ex)
            {
                dgvSach.DataSource = null;

                lblDoanhThu.Text = "--";
                lblSoLuongKhach.Text = "--";

                MessageBox.Show(
                    "Không thể tải dữ liệu.\n" + ex.Message,
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void TaiDanhSachSach()
        {
            using (SqlConnection conn =
                KetNoi.TaoKetNoi())
            {
                conn.Open();

                string sql = @"
                    SELECT
                        s.TenSach,
                        tg.TenTacGia,
                        lv.TenLinhVuc,
                        ls.TenLoaiSach,
                        s.GiaBia
                    FROM Sach s
                    INNER JOIN TacGia tg
                        ON s.MaTacGia = tg.MaTacGia
                    INNER JOIN LinhVuc lv
                        ON s.MaLinhVuc = lv.MaLinhVuc
                    INNER JOIN LoaiSach ls
                        ON s.MaLoaiSach = ls.MaLoaiSach
                    ORDER BY s.MaSach";

                using (SqlDataAdapter da =
                    new SqlDataAdapter(sql, conn))
                {
                    DataTable dt = new DataTable();

                    da.Fill(dt);

                    dgvSach.DataSource = dt;
                }
            }

            DinhDangCotSach();
        }

        private void DinhDangCotSach()
        {
            dgvSach.Columns["TenSach"].HeaderText =
                "TÊN SÁCH";

            dgvSach.Columns["TenTacGia"].HeaderText =
                "TÁC GIẢ";

            dgvSach.Columns["TenLinhVuc"].HeaderText =
                "LĨNH VỰC";

            dgvSach.Columns["TenLoaiSach"].HeaderText =
                "LOẠI SÁCH";

            dgvSach.Columns["GiaBia"].HeaderText =
                "GIÁ BÌA";

            dgvSach.Columns["TenSach"].FillWeight = 30;
            dgvSach.Columns["TenTacGia"].FillWeight = 20;
            dgvSach.Columns["TenLinhVuc"].FillWeight = 20;
            dgvSach.Columns["TenLoaiSach"].FillWeight = 18;
            dgvSach.Columns["GiaBia"].FillWeight = 12;

            dgvSach.Columns["GiaBia"]
                .DefaultCellStyle.Format = "N0";

            dgvSach.Columns["GiaBia"]
                .DefaultCellStyle.FormatProvider =
                    new CultureInfo("vi-VN");

            dgvSach.Columns["GiaBia"]
                .DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleRight;
        }

        private void TaiThongKeTrongNgay()
        {
            DateTime homNay = DateTime.Today;

            DateTime ngayMai = homNay.AddDays(1);

            using (SqlConnection conn =
                KetNoi.TaoKetNoi())
            {
                conn.Open();

                string sql = @"
                    SELECT
                        ISNULL(SUM(TongTien), 0)
                            AS DoanhThu,

                        COUNT(DISTINCT MaKhachHang)
                            AS SoLuongKhach

                    FROM HoaDon

                    WHERE NgayLap >= @TuNgay
                      AND NgayLap < @DenNgay";

                using (SqlCommand cmd =
                    new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add(
                        "@TuNgay",
                        SqlDbType.DateTime2
                    ).Value = homNay;

                    cmd.Parameters.Add(
                        "@DenNgay",
                        SqlDbType.DateTime2
                    ).Value = ngayMai;

                    using (SqlDataReader reader =
                        cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            decimal doanhThu =
                                Convert.ToDecimal(
                                    reader["DoanhThu"]);

                            int soLuongKhach =
                                Convert.ToInt32(
                                    reader["SoLuongKhach"]);

                            lblDoanhThu.Text =
                                doanhThu.ToString(
                                    "N0",
                                    new CultureInfo("vi-VN"))
                                + " VND";

                            lblSoLuongKhach.Text =
                                soLuongKhach + " người";
                        }
                    }
                }
            }
        }

        private void frmMain_KeyDown(
            object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5)
            {
                TaiDuLieu();

                e.Handled = true;
            }
        }
        private void mnuSach_Click(object sender, EventArgs e)
        {
            using (frmSach form = new frmSach())
            {
                form.ShowDialog(this);
                if (form.DaThayDoi)
                    TaiDuLieu();
            }
        }

        private void mnuLoaiSach_Click(object sender, EventArgs e)
        {
            using (frmTheLoai form = new frmTheLoai())
            {
                form.ShowDialog(this);
                if (form.DaThayDoi)
                    TaiDuLieu();
            }
        }

        private void mnuTacGia_Click(object sender, EventArgs e)
        {
            using (frmTacGia form = new frmTacGia())
            {
                form.ShowDialog(this);
                if (form.DaThayDoi)
                    TaiDuLieu();
            }
        }

        private void mnuThongKe_Click(object sender, EventArgs e)
        {
            using (frmThongKe f = new frmThongKe())
            {
                f.ShowDialog(this);
            }
        }
        
        private void mnuHoaDon_Click(object sender, EventArgs e)
        {
            using (frmHoaDon f = new frmHoaDon())
            {
                f.ShowDialog(this);
            }
            TaiDuLieu(); 
        }

        private void mnuBaoCao_Click(object sender, EventArgs e)
        {
            using (frmBaoCao f = new frmBaoCao())
            {
                f.ShowDialog(this);
            }
        }

        private void mnuThoat_Click(object sender, EventArgs e)
        {
            DialogResult ketQua = MessageBox.Show(
                "Bạn có muốn thoát chương trình?",
                "Xác nhận",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (ketQua == DialogResult.Yes)
            {
                this.Close();
            }
        }
        private void lblSoLuongKhach_Click(object sender, EventArgs e)
        {

        }

        private void mnuNhanVien_Click(object sender, EventArgs e)
        {
            frmNhanVien frm = new frmNhanVien();
            frm.ShowDialog();
        }

        private void mnuKhachHang_Click(object sender, EventArgs e)
        {
            frmKhachHang frm = new frmKhachHang();
            frm.ShowDialog();
        }

        private void báoCáoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmBaoCao frm = new frmBaoCao();
            frm.ShowDialog();
        }

        private void hóaĐơnToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmHoaDon frm = new frmHoaDon();
            frm.ShowDialog();
        }
    }
}
