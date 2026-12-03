
using BAI_3;
using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SupermarketMDI
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new frmMain());
        }
    }

    // ================= FORM CHA MDI =================

    public class frmMain : Form
    {
        ToolStripProgressBar progress;
        ToolStripStatusLabel lblStatus;
        CancellationTokenSource cts;

        public frmMain()
        {
            Text = "QUẢN LÝ SIÊU THỊ";
            Size = new Size(1000, 650);
            IsMdiContainer = true;
            WindowState = FormWindowState.Maximized;

            MenuStrip menu = new MenuStrip();

            var heThong = new ToolStripMenuItem("Hệ thống");
            heThong.DropDownItems.Add("Đăng xuất", null,
                (s, e) => Logout());
            heThong.DropDownItems.Add("Thoát", null,
                (s, e) => Close());

            var danhMuc = new ToolStripMenuItem("Danh mục");
            danhMuc.DropDownItems.Add("Quản lý sản phẩm", null,
                (s, e) => OpenForm<frmProductCatalog>());
            danhMuc.DropDownItems.Add("Quản lý nhập xuất", null,
                (s, e) => OpenForm<frmProductCatalog>());

            var baoCao = new ToolStripMenuItem("Báo cáo");
            baoCao.DropDownItems.Add("Thống kê doanh thu", null,
                (s, e) => OpenForm<frmAsyncReport>());

            var cuaSo = new ToolStripMenuItem("Cửa sổ");
            cuaSo.DropDownItems.Add("Cascade", null,
                (s, e) => LayoutMdi(MdiLayout.Cascade));
            cuaSo.DropDownItems.Add("Tile Horizontal", null,
                (s, e) => LayoutMdi(MdiLayout.TileHorizontal));
            cuaSo.DropDownItems.Add("Tile Vertical", null,
                (s, e) => LayoutMdi(MdiLayout.TileVertical));

            menu.Items.AddRange(new ToolStripItem[]
            {
                heThong, danhMuc, baoCao, cuaSo
            });

            MainMenuStrip = menu;
            Controls.Add(menu);

            StatusStrip status = new StatusStrip();

            var user = new ToolStripStatusLabel("Người dùng: Admin");
            lblStatus = new ToolStripStatusLabel("Sẵn sàng");
            var space = new ToolStripStatusLabel() { Spring = true };

            progress = new ToolStripProgressBar();
            progress.Minimum = 0;
            progress.Maximum = 100;
            progress.Visible = false;
            progress.Width = 180;

            status.Items.Add(user);
            status.Items.Add(space);
            status.Items.Add(lblStatus);
            status.Items.Add(progress);

            Controls.Add(status);

            Shown += (s, e) =>
            {
                cts = new CancellationTokenSource();
                _ = SyncData(cts.Token);
            };

            FormClosing += (s, e) => cts?.Cancel();
        }

        void OpenForm<T>() where T : Form, new()
        {
            foreach (Form f in MdiChildren)
            {
                if (f is T)
                {
                    f.Activate();
                    return;
                }
            }

            T form = new T();
            form.MdiParent = this;
            form.Show();
        }

        public void UpdateProgress(int value, bool visible)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() =>
                    UpdateProgress(value, visible)));
                return;
            }

            progress.Visible = visible;
            progress.Value = Math.Max(0, Math.Min(100, value));
        }

        public void UpdateStatus(string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => UpdateStatus(message)));
                return;
            }

            if (!IsDisposed)
                lblStatus.Text = message;
        }

        // Đồng bộ nền mỗi 2 giây
        async Task SyncData(CancellationToken token)
        {
            int count = 0;

            try
            {
                await Task.Run(async () =>
                {
                    while (!token.IsCancellationRequested)
                    {
                        await Task.Delay(2000, token);
                        count++;

                        string message = "Đồng bộ lần " + count +
                            " - " + DateTime.Now.ToString("HH:mm:ss");

                        if (IsDisposed || !IsHandleCreated)
                            break;

                        Invoke(new Action(() =>
                        {
                            if (!IsDisposed)
                                lblStatus.Text = message;
                        }));
                    }
                }, token);
            }
            catch (OperationCanceledException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        void Logout()
        {
            if (MessageBox.Show("Bạn muốn đăng xuất?",
                "Xác nhận", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                foreach (Form f in MdiChildren)
                    f.Close();

                UpdateStatus("Đã đăng xuất");
            }
        }
    }

    // ================= FORM QUẢN LÝ SẢN PHẨM =================

    public class Product
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
    }

    public class frmProductCatalog : Form
    {
        BindingList<Product> products = new BindingList<Product>();

        TextBox txtName = new TextBox();
        TextBox txtPrice = new TextBox();
        NumericUpDown numQuantity = new NumericUpDown();
        DataGridView dgv = new DataGridView();

        Product selected;

        public frmProductCatalog()
        {
            Text = "QUẢN LÝ SẢN PHẨM";
            Size = new Size(800, 500);

            Label title = new Label()
            {
                Text = "DANH MỤC SẢN PHẨM",
                Font = new Font("Arial", 16, FontStyle.Bold),
                Location = new Point(230, 15),
                AutoSize = true
            };
            Controls.Add(title);

            AddLabel("Tên sản phẩm:", 30, 70);
            txtName.SetBounds(150, 67, 200, 25);
            Controls.Add(txtName);

            AddLabel("Đơn giá:", 30, 110);
            txtPrice.SetBounds(150, 107, 200, 25);
            Controls.Add(txtPrice);

            AddLabel("Số lượng:", 400, 70);
            numQuantity.SetBounds(490, 67, 150, 25);
            numQuantity.Maximum = 100000;
            Controls.Add(numQuantity);

            Button add = MakeButton("Thêm", 150, 155);
            Button update = MakeButton("Cập nhật", 280, 155);
            Button delete = MakeButton("Xóa", 410, 155);
            Button clear = MakeButton("Làm mới", 540, 155);

            Controls.AddRange(new Control[]
            {
                add, update, delete, clear
            });

            add.Click += (s, e) => AddProduct();
            update.Click += (s, e) => UpdateProduct();
            delete.Click += (s, e) => DeleteProduct();
            clear.Click += (s, e) => ClearForm();

            dgv.SetBounds(30, 220, 710, 220);
            dgv.AutoGenerateColumns = false;
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            AddColumn("Id", "Mã sản phẩm");
            AddColumn("Name", "Tên sản phẩm");
            AddColumn("Price", "Đơn giá");
            AddColumn("Quantity", "Số lượng");

            dgv.Columns["Price"].DefaultCellStyle.Format = "N0";

            Controls.Add(dgv);
            dgv.DataSource = products;

            products.Add(new Product
            {
                Id = "SP001",
                Name = "Laptop Acer",
                Price = 15000000,
                Quantity = 10
            });

            products.Add(new Product
            {
                Id = "SP002",
                Name = "Điện thoại Samsung",
                Price = 12000000,
                Quantity = 15
            });

            dgv.SelectionChanged += (s, e) => SelectProduct();
        }

        void AddLabel(string text, int x, int y)
        {
            Controls.Add(new Label()
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true
            });
        }

        Button MakeButton(string text, int x, int y)
        {
            return new Button()
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(110, 30)
            };
        }

        void AddColumn(string property, string header)
        {
            dgv.Columns.Add(new DataGridViewTextBoxColumn()
            {
                DataPropertyName = property,
                HeaderText = header,
                Name = property
            });
        }

        string NewId()
        {
            int i = 1;
            string id;

            do
            {
                id = "SP" + i.ToString("000");
                i++;
            }
            while (products.Any(p => p.Id == id));

            return id;
        }

        bool ValidateData()
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Nhập tên sản phẩm!");
                return false;
            }

            if (!decimal.TryParse(txtPrice.Text, out decimal price)
                || price < 0)
            {
                MessageBox.Show("Đơn giá không hợp lệ!");
                return false;
            }

            return true;
        }

        void AddProduct()
        {
            if (!ValidateData()) return;

            products.Add(new Product
            {
                Id = NewId(),
                Name = txtName.Text.Trim(),
                Price = decimal.Parse(txtPrice.Text),
                Quantity = (int)numQuantity.Value
            });

            ClearForm();
            MessageBox.Show("Thêm thành công!");
        }

        void UpdateProduct()
        {
            if (selected == null)
            {
                MessageBox.Show("Chọn sản phẩm cần sửa!");
                return;
            }

            if (!ValidateData()) return;

            selected.Name = txtName.Text.Trim();
            selected.Price = decimal.Parse(txtPrice.Text);
            selected.Quantity = (int)numQuantity.Value;

            dgv.Refresh();
            ClearForm();

            MessageBox.Show("Cập nhật thành công!");
        }

        void DeleteProduct()
        {
            if (selected == null)
            {
                MessageBox.Show("Chọn sản phẩm cần xóa!");
                return;
            }

            if (MessageBox.Show("Bạn có chắc muốn xóa?",
                "Xác nhận", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                products.Remove(selected);
                ClearForm();
            }
        }

        void SelectProduct()
        {
            if (dgv.CurrentRow?.DataBoundItem is not Product p)
                return;

            selected = p;
            txtName.Text = p.Name;
            txtPrice.Text = p.Price.ToString();
            numQuantity.Value = p.Quantity;
        }

        void ClearForm()
        {
            selected = null;
            dgv.ClearSelection();
            txtName.Clear();
            txtPrice.Clear();
            numQuantity.Value = 0;
        }
    }

    // ================= FORM BÁO CÁO ASYNC =================

    public class frmAsyncReport : Form
    {
        Button btnLoad = new Button();
        Label lblResult = new Label();

        public frmAsyncReport()
        {
            Text = "BÁO CÁO DOANH THU";
            Size = new Size(600, 350);

            Label title = new Label()
            {
                Text = "THỐNG KÊ DOANH THU",
                Font = new Font("Arial", 18, FontStyle.Bold),
                Location = new Point(140, 30),
                AutoSize = true
            };
            Controls.Add(title);

            btnLoad.Text = "TẢI BÁO CÁO DOANH THU";
            btnLoad.SetBounds(160, 110, 250, 50);
            Controls.Add(btnLoad);

            lblResult.Text = "Doanh thu: Chưa có dữ liệu";
            lblResult.SetBounds(70, 210, 450, 40);
            lblResult.Font = new Font("Arial", 12, FontStyle.Bold);
            Controls.Add(lblResult);

            btnLoad.Click += async (s, e) => await LoadReport();
        }

        async Task LoadReport()
        {
            frmMain main = MdiParent as frmMain;
            if (main == null) return;

            btnLoad.Enabled = false;
            main.UpdateProgress(0, true);
            lblResult.Text = "Đang tải dữ liệu...";

            try
            {
                decimal revenue = await Task.Run(async () =>
                {
                    decimal total = 0;

                    for (int i = 1; i <= 100; i++)
                    {
                        await Task.Delay(40);
                        total += i * 100000;

                        main.UpdateProgress(i, true);
                    }

                    return total;
                });

                lblResult.Text = "Tổng doanh thu: " +
                    revenue.ToString("N0") + " VNĐ";

                MessageBox.Show("Tải báo cáo thành công!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi: " + ex.Message);
            }
            finally
            {
                main.UpdateProgress(0, false);
                btnLoad.Enabled = true;
            }
        }
    }
}
