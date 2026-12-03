
using BAI_2;
using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace InventoryManager
{
    public class Product
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string ImagePath { get; set; }
    }

    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new frmInventoryManager());
        }
    }

    public class frmInventoryManager : Form
    {
        BindingList<Product> products = new BindingList<Product>();
        BindingSource source = new BindingSource();

        TextBox txtId = new TextBox();
        TextBox txtName = new TextBox();
        TextBox txtPrice = new TextBox();
        ComboBox cboCategory = new ComboBox();
        NumericUpDown numQuantity = new NumericUpDown();
        TextBox txtImage = new TextBox();
        PictureBox picProductImage = new PictureBox();

        DataGridView dgv = new DataGridView();

        Label lblStatus = new Label();
        Label lblClock = new Label();

        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

        Product selectedProduct;
        string selectedImage = "";

        public frmInventoryManager()
        {
            Text = "PHẦN MỀM QUẢN LÝ KHO";
            Size = new Size(1150, 750);
            StartPosition = FormStartPosition.CenterScreen;

            CreateInterface();
            LoadSampleData();

            products.ListChanged += (s, e) => UpdateStatus();

            timer.Interval = 1000;
            timer.Tick += (s, e) =>
                lblClock.Text = "Thời gian: " + DateTime.Now.ToString("HH:mm:ss dd/MM/yyyy");
            timer.Start();

            UpdateStatus();

            FormClosing += (s, e) =>
            {
                if (MessageBox.Show(
                    "Bạn có chắc chắn muốn thoát?",
                    "Xác nhận",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) == DialogResult.No)
                    e.Cancel = true;
            };
        }

        void CreateInterface()
        {
            MenuStrip menu = new MenuStrip();

            ToolStripMenuItem system = new ToolStripMenuItem("System");
            system.DropDownItems.Add("Open File", null, (s, e) => ImportCSV());
            system.DropDownItems.Add("Save Report", null, (s, e) => ExportCSV());
            system.DropDownItems.Add("Exit", null, (s, e) => Close());

            ToolStripMenuItem tools = new ToolStripMenuItem("Tools");
            tools.DropDownItems.Add("Import CSV", null, (s, e) => ImportCSV());
            tools.DropDownItems.Add("Export CSV", null, (s, e) => ExportCSV());

            menu.Items.Add(system);
            menu.Items.Add(tools);
            MainMenuStrip = menu;
            Controls.Add(menu);

            ToolStrip tool = new ToolStrip();
            tool.Items.Add("📂 Import", null, (s, e) => ImportCSV());
            tool.Items.Add("💾 Export", null, (s, e) => ExportCSV());
            Controls.Add(tool);
            tool.Location = new Point(0, 25);

            GroupBox group = new GroupBox()
            {
                Text = "Thông tin sản phẩm",
                Location = new Point(15, 65),
                Size = new Size(1100, 230)
            };
            Controls.Add(group);

            AddLabel(group, "Mã sản phẩm:", 20, 30);
            txtId.SetBounds(140, 27, 220, 25);
            txtId.ReadOnly = true;
            group.Controls.Add(txtId);

            AddLabel(group, "Tên sản phẩm:", 20, 70);
            txtName.SetBounds(140, 67, 220, 25);
            group.Controls.Add(txtName);

            AddLabel(group, "Loại sản phẩm:", 20, 110);
            cboCategory.SetBounds(140, 107, 220, 25);
            cboCategory.DropDownStyle = ComboBoxStyle.DropDownList;
            cboCategory.Items.AddRange(new object[]
            {
                "Điện thoại", "Laptop", "Phụ kiện", "Gia dụng"
            });
            group.Controls.Add(cboCategory);

            AddLabel(group, "Đơn giá:", 400, 30);
            txtPrice.SetBounds(500, 27, 200, 25);
            group.Controls.Add(txtPrice);

            AddLabel(group, "Số lượng:", 400, 70);
            numQuantity.SetBounds(500, 67, 200, 25);
            numQuantity.Maximum = 100000;
            group.Controls.Add(numQuantity);

            AddLabel(group, "Đường dẫn ảnh:", 400, 110);
            txtImage.SetBounds(500, 107, 200, 25);
            txtImage.ReadOnly = true;
            group.Controls.Add(txtImage);

            picProductImage.SetBounds(780, 25, 180, 130);
            picProductImage.SizeMode = PictureBoxSizeMode.Zoom;
            picProductImage.BorderStyle = BorderStyle.FixedSingle;
            group.Controls.Add(picProductImage);

            Button btnImage = new Button()
            {
                Text = "Chọn ảnh",
                Location = new Point(980, 70),
                Size = new Size(90, 30)
            };
            group.Controls.Add(btnImage);
            btnImage.Click += (s, e) => ChooseImage();

            Button btnAdd = CreateButton("Thêm", 140, 165);
            Button btnUpdate = CreateButton("Cập nhật", 300, 165);
            Button btnDelete = CreateButton("Xóa", 460, 165);
            Button btnClear = CreateButton("Làm mới", 620, 165);

            group.Controls.AddRange(new Control[]
            {
                btnAdd, btnUpdate, btnDelete, btnClear
            });

            btnAdd.Click += (s, e) => AddProduct();
            btnUpdate.Click += (s, e) => UpdateProduct();
            btnDelete.Click += (s, e) => DeleteProduct();
            btnClear.Click += (s, e) => ClearForm();

            dgv.SetBounds(15, 310, 1100, 330);
            dgv.AutoGenerateColumns = false;
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.RowHeadersVisible = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            AddColumn("Id", "Mã");
            AddColumn("Name", "Tên sản phẩm");
            AddColumn("Category", "Loại");
            AddColumn("Price", "Đơn giá");
            AddColumn("Quantity", "Số lượng");
            AddColumn("ImagePath", "Tên file ảnh");

            dgv.Columns["Price"].DefaultCellStyle.Format = "N0";
            Controls.Add(dgv);

            dgv.SelectionChanged += (s, e) => SelectProduct();

            StatusStrip status = new StatusStrip();
            lblStatus.AutoSize = true;
            lblClock.AutoSize = true;

            status.Items.Add(new ToolStripControlHost(lblStatus));
            status.Items.Add(new ToolStripStatusLabel() { Spring = true });
            status.Items.Add(new ToolStripControlHost(lblClock));

            Controls.Add(status);
        }

        void AddLabel(Control parent, string text, int x, int y)
        {
            parent.Controls.Add(new Label()
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true
            });
        }

        Button CreateButton(string text, int x, int y)
        {
            return new Button()
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(130, 30)
            };
        }

        void AddColumn(string property, string header)
        {
            dgv.Columns.Add(new DataGridViewTextBoxColumn()
            {
                DataPropertyName = property,
                Name = property,
                HeaderText = header
            });
        }

        void LoadSampleData()
        {
            products.Add(new Product()
            {
                Id = "SP001",
                Name = "Laptop Acer",
                Category = "Laptop",
                Price = 15000000,
                Quantity = 10,
                ImagePath = ""
            });

            products.Add(new Product()
            {
                Id = "SP002",
                Name = "iPhone 15",
                Category = "Điện thoại",
                Price = 20000000,
                Quantity = 5,
                ImagePath = ""
            });

            source.DataSource = products;
            dgv.DataSource = source;
        }

        string GenerateId()
        {
            int n = 1;
            string id;

            do
            {
                id = "SP" + n.ToString("000");
                n++;
            }
            while (products.Any(p => p.Id == id));

            return id;
        }

        void ChooseImage()
        {
            using OpenFileDialog dialog = new OpenFileDialog();

            dialog.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                selectedImage = dialog.FileName;
                txtImage.Text = selectedImage;

                using Image img = Image.FromFile(selectedImage);
                picProductImage.Image = new Bitmap(img);
            }
        }

        bool ValidateData()
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Tên sản phẩm không được để trống!");
                return false;
            }

            if (cboCategory.SelectedIndex < 0)
            {
                MessageBox.Show("Vui lòng chọn loại sản phẩm!");
                return false;
            }

            if (!decimal.TryParse(txtPrice.Text, out decimal price) || price < 0)
            {
                MessageBox.Show("Đơn giá không hợp lệ!");
                return false;
            }

            return true;
        }

        void AddProduct()
        {
            if (!ValidateData()) return;

            products.Add(new Product()
            {
                Id = GenerateId(),
                Name = txtName.Text.Trim(),
                Category = cboCategory.Text,
                Price = decimal.Parse(txtPrice.Text),
                Quantity = (int)numQuantity.Value,
                ImagePath = selectedImage
            });

            MessageBox.Show("Thêm sản phẩm thành công!");
            ClearForm();
        }

        void UpdateProduct()
        {
            if (selectedProduct == null)
            {
                MessageBox.Show("Vui lòng chọn sản phẩm!");
                return;
            }

            if (!ValidateData()) return;

            selectedProduct.Name = txtName.Text.Trim();
            selectedProduct.Category = cboCategory.Text;
            selectedProduct.Price = decimal.Parse(txtPrice.Text);
            selectedProduct.Quantity = (int)numQuantity.Value;
            selectedProduct.ImagePath = selectedImage;

            source.ResetBindings(false);

            MessageBox.Show("Cập nhật thành công!");
            ClearForm();
        }

        void DeleteProduct()
        {
            if (selectedProduct == null)
            {
                MessageBox.Show("Vui lòng chọn sản phẩm!");
                return;
            }

            if (MessageBox.Show("Bạn muốn xóa sản phẩm này?",
                "Xác nhận", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                products.Remove(selectedProduct);
                ClearForm();
            }
        }

        void SelectProduct()
        {
            if (dgv.CurrentRow?.DataBoundItem is not Product p)
                return;

            selectedProduct = p;

            txtId.Text = p.Id;
            txtName.Text = p.Name;
            cboCategory.SelectedItem = p.Category;
            txtPrice.Text = p.Price.ToString(CultureInfo.InvariantCulture);
            numQuantity.Value = p.Quantity;

            selectedImage = p.ImagePath ?? "";
            txtImage.Text = selectedImage;

            picProductImage.Image = null;

            if (File.Exists(selectedImage))
            {
                using Image img = Image.FromFile(selectedImage);
                picProductImage.Image = new Bitmap(img);
            }
        }

        void ClearForm()
        {
            selectedProduct = null;
            selectedImage = "";

            dgv.ClearSelection();
            txtId.Clear();
            txtName.Clear();
            txtPrice.Clear();
            txtImage.Clear();
            cboCategory.SelectedIndex = -1;
            numQuantity.Value = 0;
            picProductImage.Image = null;
        }

        void UpdateStatus()
        {
            int totalQuantity = products.Sum(p => p.Quantity);
            decimal totalValue = products.Sum(p => p.Price * p.Quantity);

            lblStatus.Text =
                $"Tổng số lượng: {totalQuantity} | Giá trị kho: {totalValue:N0} VNĐ";
        }

        string CsvEscape(string value)
        {
            value ??= "";
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        void ExportCSV()
        {
            using SaveFileDialog dialog = new SaveFileDialog();

            dialog.Filter = "CSV File|*.csv";
            dialog.FileName = "InventoryReport.csv";

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            using StreamWriter writer = new StreamWriter(
                dialog.FileName, false, new UTF8Encoding(true));

            writer.WriteLine("Id,Name,Category,Price,Quantity,ImagePath");

            foreach (Product p in products)
            {
                writer.WriteLine(string.Join(",",
                    CsvEscape(p.Id),
                    CsvEscape(p.Name),
                    CsvEscape(p.Category),
                    CsvEscape(p.Price.ToString(CultureInfo.InvariantCulture)),
                    CsvEscape(p.Quantity.ToString()),
                    CsvEscape(p.ImagePath)));
            }

            MessageBox.Show("Xuất CSV thành công!");
        }

        string[] ParseCsvLine(string line)
        {
            var result = new System.Collections.Generic.List<string>();
            var field = new StringBuilder();
            bool quoted = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = !quoted;
                    }
                }
                else if (c == ',' && !quoted)
                {
                    result.Add(field.ToString());
                    field.Clear();
                }
                else
                {
                    field.Append(c);
                }
            }

            result.Add(field.ToString());
            return result.ToArray();
        }

        void ImportCSV()
        {
            using OpenFileDialog dialog = new OpenFileDialog();

            dialog.Filter = "CSV File|*.csv";

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                var lines = File.ReadAllLines(dialog.FileName, Encoding.UTF8);

                var imported = new System.Collections.Generic.List<Product>();

                for (int i = 1; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i]))
                        continue;

                    string[] parts = ParseCsvLine(lines[i]);

                    if (parts.Length < 6)
                        continue;

                    if (!decimal.TryParse(parts[3], NumberStyles.Any,
                        CultureInfo.InvariantCulture, out decimal price))
                        continue;

                    if (!int.TryParse(parts[4], out int quantity))
                        continue;

                    imported.Add(new Product()
                    {
                        Id = parts[0],
                        Name = parts[1],
                        Category = parts[2],
                        Price = price,
                        Quantity = quantity,
                        ImagePath = parts[5]
                    });
                }

                products.Clear();

                foreach (Product p in imported)
                    products.Add(p);

                source.ResetBindings(false);

                MessageBox.Show("Nhập dữ liệu thành công!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi đọc file: " + ex.Message);
            }
        }
    }
}
