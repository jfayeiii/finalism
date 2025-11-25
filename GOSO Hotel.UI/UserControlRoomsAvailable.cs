using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using GOSO_Hotel.Controller;
using GOSO_Hotel.Model;

namespace GOSO_Hotel.UI
{
    public partial class UserControlRoomsAvailable : UserControl
    {
        private List<RoomModel> _roomsCache;

        public UserControlRoomsAvailable()
        {
            InitializeComponent();
            try { button1.Click -= Button1_Click; } catch { }
            button1.Click += Button1_Click;
            try { textBox1.KeyDown -= TextBox1_KeyDown; } catch { }
            textBox1.KeyDown += TextBox1_KeyDown;
            LoadAllRooms();
        }

        private void Button1_Click(object sender, EventArgs e)
        {
            ApplyFilter(textBox1.Text?.Trim());
        }

        private void TextBox1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                ApplyFilter(textBox1.Text?.Trim());
            }
        }

        private void LoadAllRooms()
        {
            try
            {
                var controller = new RoomController();
                var rooms = controller.GetAllRooms();
                _roomsCache = rooms ?? new List<RoomModel>();
                BindRoomsToGrid(_roomsCache);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load rooms: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyFilter(string query)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(query))
                {
                    BindRoomsToGrid(_roomsCache);
                    return;
                }

                var q = query.Trim().ToLowerInvariant();

                var filtered = new List<RoomModel>();
                foreach (var r in _roomsCache)
                {
                    if (r == null) continue;
                    if (r.RoomNo.ToString().Equals(q, StringComparison.OrdinalIgnoreCase))
                    {
                        filtered.Add(r);
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(r.RoomType) && r.RoomType.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        filtered.Add(r);
                        continue;
                    }
                }

                BindRoomsToGrid(filtered);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Search failed: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BindRoomsToGrid(IEnumerable<RoomModel> rooms)
        {
            var table = new DataTable();
            table.Columns.Add("RoomNo", typeof(int));
            table.Columns.Add("RoomType", typeof(string));
            table.Columns.Add("PricePerNight", typeof(decimal));
            table.Columns.Add("Capacity", typeof(int));
            table.Columns.Add("NoOfBeds", typeof(int));
            table.Columns.Add("Status", typeof(string));

            if (rooms != null)
            {
                foreach (var r in rooms)
                {
                    if (r == null) continue;
                    table.Rows.Add(
                        r.RoomNo,
                        r.RoomType ?? string.Empty,
                        r.PricePerNight,
                        r.Capacity,
                        r.NoOfBeds,
                        r.Status ?? string.Empty
                    );
                }
            }

            dataGridView1.DataSource = table;
            dataGridView1.AutoGenerateColumns = true;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }
    }
}
