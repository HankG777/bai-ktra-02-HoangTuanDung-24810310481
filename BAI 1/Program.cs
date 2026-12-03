
using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace DeviceManager
{
    public class Device
    {
        public string DeviceId { get; set; }
        public string DeviceName { get; set; }
        public string Category { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
    }

    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new frmDeviceManager());
        }
    }

    public class frmDeviceManager : Form
    {
        BindingList<Device> devices = new BindingList<Device>();
        BindingSource source = new BindingSource();
        ErrorProvider errors = new ErrorProvider();

        TextBox txtDeviceId = new TextBox();
        TextBox txtDeviceName = new TextBox();
        ComboBox cboCategory = new ComboBox();
        TextBox txtPrice = new TextBox();
        NumericUpDown numQuantity = new NumericUpDown();
        DataGridView dgvDevices = new DataGridView();

        Button btnAdd = new Button();
        Button btnUpdate = new Button();
        Button btnDelete = new Button();
        Button btnClear = new Button();

        Device selectedDevice = null;

        public frmDeviceManager()
        {
            Text = "QUẢN LÝ DANH MỤC THIẾT BỊ ĐIỆN TỬ";
            Size = new Size(1050, 650);
            StartPosition = FormStartPosition.CenterScreen;

            errors.ContainerControl = this;

            CreateInterface();
            InitializeData();
        }

        void CreateInterface()
        {
            Label title = new Label()
            {
                Text = "QUẢN LÝ THIẾT BỊ ĐIỆN TỬ",
                Font = new Font("Arial", 18, FontStyle.Bold),
                ForeColor = Color.DarkBlue,
                AutoSize = true,
                Location = new Point(320, 15)
            };
            Controls.Add(title);

            GroupBox group = new GroupBox()
            {
                Text = "Thông tin thiết bị",
                Location = new Point(20, 60),
                Size = new Size(990, 190)
            };
            Controls.Add(group);

            AddLabel(group, "Mã thiết bị:", 25, 35);
            txtDeviceId.Location = new Point(150, 32);
            txtDeviceId.Width = 280;
            txtDeviceId.ReadOnly = true;
            group.Controls.Add(txtDeviceId);

            AddLabel(group, "Tên thiết bị:", 25, 75);
            txtDeviceName.Location = new Point(150, 72);
            txtDeviceName.Width = 280;
            group.Controls.Add(txtDeviceName);

            AddLabel(group, "Loại thiết bị:", 500, 35);
            cboCategory.Location = new Point(620, 32);
            cboCategory.Width = 280;
            cboCategory.DropDownStyle = ComboBoxStyle.DropDownList;
            cboCategory.Items.AddRange(new object[]
            {
                "Điện thoại", "Laptop", "Máy tính bảng",
                "Phụ kiện", "Thiết bị gia dụng"
            });
            group.Controls.Add(cboCategory);

            AddLabel(group, "Đơn giá:", 500, 75);
            txtPrice.Location = new Point(620, 72);
            txtPrice.Width = 280;
            group.Controls.Add(txtPrice);

            AddLabel(group, "Số lượng tồn:", 25, 115);
            numQuantity.Location = new Point(150, 112);
            numQuantity.Width = 280;
            numQuantity.Maximum = 100000;
            group.Controls.Add(numQuantity);

            btnAdd = CreateButton("Thêm mới", 150, 145);
            btnUpdate = CreateButton("Cập nhật", 310, 145);
            btnDelete = CreateButton("Xóa", 470, 145);
            btnClear = CreateButton("Làm mới", 630, 145);

            group.Controls.AddRange(new Control[]
            {
                btnAdd, btnUpdate, btnDelete, btnClear
            });

            dgvDevices.Location = new Point(20, 270);
            dgvDevices.Size = new Size(990, 320);
            dgvDevices.AutoGenerateColumns = false;
            dgvDevices.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvDevices.MultiSelect = false;
            dgvDevices.ReadOnly = true;
            dgvDevices.AllowUserToAddRows = false;
            dgvDevices.RowHeadersVisible = false;
            dgvDevices.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            AddColumn("DeviceId", "Mã thiết bị");
            AddColumn("DeviceName", "Tên thiết bị");
            AddColumn("Category", "Loại thiết bị");
            AddColumn("Price", "Đơn giá");
            AddColumn("Quantity", "Số lượng tồn");

            dgvDevices.Columns["Price"].DefaultCellStyle.Format = "N0";

            Controls.Add(dgvDevices);

            btnAdd.Click += BtnAdd_Click;
            btnUpdate.Click += BtnUpdate_Click;
            btnDelete.Click += BtnDelete_Click;
            btnClear.Click += (s, e) => ClearForm();

            dgvDevices.SelectionChanged += DgvDevices_SelectionChanged;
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
                Size = new Size(130, 30),
                BackColor = Color.LightSteelBlue
            };
        }

        void AddColumn(string property, string header)
        {
            dgvDevices.Columns.Add(new DataGridViewTextBoxColumn()
            {
                DataPropertyName = property,
                Name = property,
                HeaderText = header
            });
        }

        void InitializeData()
        {
            devices.Add(new Device()
            {
                DeviceId = "TB001",
                DeviceName = "Laptop Dell",
                Category = "Laptop",
                Price = 15000000,
                Quantity = 10
            });

            devices.Add(new Device()
            {
                DeviceId = "TB002",
                DeviceName = "iPhone 15",
                Category = "Điện thoại",
                Price = 20000000,
                Quantity = 5
            });

            source.DataSource = devices;
            dgvDevices.DataSource = source;
        }

        bool ValidateInput()
        {
            errors.Clear();
            bool valid = true;

            if (string.IsNullOrWhiteSpace(txtDeviceName.Text))
            {
                errors.SetError(txtDeviceName, "Tên thiết bị không được để trống!");
                valid = false;
            }

            if (cboCategory.SelectedIndex < 0)
            {
                errors.SetError(cboCategory, "Vui lòng chọn loại thiết bị!");
                valid = false;
            }

            if (!decimal.TryParse(txtPrice.Text, out decimal price) || price < 0)
            {
                errors.SetError(txtPrice, "Đơn giá phải là số hợp lệ và không âm!");
                valid = false;
            }

            return valid;
        }

        string GenerateId()
        {
            int number = devices.Count + 1;
            string id;

            do
            {
                id = "TB" + number.ToString("000");
                number++;
            }
            while (devices.Any(d => d.DeviceId == id));

            return id;
        }

        void BtnAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateInput()) return;

            Device device = new Device()
            {
                DeviceId = GenerateId(),
                DeviceName = txtDeviceName.Text.Trim(),
                Category = cboCategory.Text,
                Price = decimal.Parse(txtPrice.Text),
                Quantity = (int)numQuantity.Value
            };

            devices.Add(device);
            source.ResetBindings(false);

            MessageBox.Show("Thêm thiết bị thành công!");
            ClearForm();
        }

        void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (selectedDevice == null)
            {
                MessageBox.Show("Vui lòng chọn thiết bị cần cập nhật!");
                return;
            }

            if (!ValidateInput()) return;

            selectedDevice.DeviceName = txtDeviceName.Text.Trim();
            selectedDevice.Category = cboCategory.Text;
            selectedDevice.Price = decimal.Parse(txtPrice.Text);
            selectedDevice.Quantity = (int)numQuantity.Value;

            source.ResetBindings(false);

            MessageBox.Show("Cập nhật thành công!");
            ClearForm();
        }

        void BtnDelete_Click(object sender, EventArgs e)
        {
            if (selectedDevice == null)
            {
                MessageBox.Show("Vui lòng chọn thiết bị cần xóa!");
                return;
            }

            DialogResult result = MessageBox.Show(
                "Bạn có chắc chắn muốn xóa thiết bị này?",
                "Xác nhận xóa",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                devices.Remove(selectedDevice);
                source.ResetBindings(false);
                MessageBox.Show("Đã xóa thiết bị!");
                ClearForm();
            }
        }

        void DgvDevices_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvDevices.CurrentRow == null ||
                dgvDevices.CurrentRow.DataBoundItem == null)
                return;

            selectedDevice =
                dgvDevices.CurrentRow.DataBoundItem as Device;

            if (selectedDevice == null) return;

            txtDeviceId.Text = selectedDevice.DeviceId;
            txtDeviceName.Text = selectedDevice.DeviceName;
            cboCategory.SelectedItem = selectedDevice.Category;
            txtPrice.Text = selectedDevice.Price.ToString();
            numQuantity.Value = selectedDevice.Quantity;
            errors.Clear();
        }

        void ClearForm()
        {
            selectedDevice = null;

            dgvDevices.ClearSelection();
            txtDeviceId.Clear();
            txtDeviceName.Clear();
            cboCategory.SelectedIndex = -1;
            txtPrice.Clear();
            numQuantity.Value = 0;
            errors.Clear();
        }
    }
}
