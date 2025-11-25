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
using GOSO_Hotel.Model.Model;

namespace GOSO_Hotel.UI
{
    public partial class UserControlCheckInCheckOut : UserControl
    {
        private readonly CustomerReservationController _reservationController;
        private DataTable _checkinTable;
        private DataTable _checkoutTable;

        public UserControlCheckInCheckOut()
        {
            InitializeComponent();
            _reservationController = new CustomerReservationController();

            // wire click
            try { btncheckin.Click += Btncheckin_Click; } catch { }
            try { CheckOutbtn.Click += CheckOutbtn_Click; } catch { }

            // initialize checkout table
            InitializeCheckoutTable();
        }

        private void InitializeCheckoutTable()
        {
            _checkoutTable = new DataTable();
            _checkoutTable.Columns.Add("ReservationId", typeof(int));
            _checkoutTable.Columns.Add("CustomerName", typeof(string));
            _checkoutTable.Columns.Add("RoomType", typeof(string));
            _checkoutTable.Columns.Add("RoomNumber", typeof(string));
            _checkoutTable.Columns.Add("CheckInDate", typeof(DateTime));
            _checkoutTable.Columns.Add("CheckOutDate", typeof(DateTime));
            _checkoutTable.Columns.Add("AmountToPay", typeof(decimal));
            _checkoutTable.Columns.Add("ReservationStatus", typeof(string));
            _checkoutTable.Columns.Add("PaymentStatus", typeof(string));

            try
            {
                if (dataGridView1 != null)
                {
                    dataGridView1.DataSource = _checkoutTable;
                    dataGridView1.AutoGenerateColumns = true;
                    dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                }
            }
            catch { }
        }

        // Allow external controls to reuse an existing grid datasource (from reservation control)
        public void SetGridDataSource(object dataSource)
        {
            try
            {
                if (DGRIDCheckin == null) return;

                // initialize fresh tables
                _checkinTable = CreateSchemaTable();
                if (_checkoutTable == null) InitializeCheckoutTable();
                // clear existing checkout rows
                _checkoutTable.Clear();

                if (dataSource is DataTable dt)
                {
                    // partition rows based on ReservationStatus
                    foreach (DataRow src in dt.Rows)
                    {
                        var status = src.Table.Columns.Contains("ReservationStatus") && src["ReservationStatus"] != DBNull.Value
                            ? src["ReservationStatus"].ToString()
                            : string.Empty;

                        if (string.Equals(status, "CheckedIn", StringComparison.OrdinalIgnoreCase))
                        {
                            var cr = _checkoutTable.NewRow();
                            CopyCommonColumns(src, cr);
                            // ensure status normalized
                            cr["ReservationStatus"] = "CheckedIn";
                            _checkoutTable.Rows.Add(cr);
                        }
                        else if (string.Equals(status, "Reserved", StringComparison.OrdinalIgnoreCase))
                        {
                            // only show Reserved in the check-in table
                            var cr = _checkinTable.NewRow();
                            CopyCommonColumns(src, cr);
                            _checkinTable.Rows.Add(cr);
                        }
                    }

                    DGRIDCheckin.DataSource = _checkinTable;
                    dataGridView1.DataSource = _checkoutTable;
                }
                else if (dataSource is IEnumerable<CustomerReservationModel> list)
                {
                    foreach (var r in list)
                    {
                        var status = r.ReservationStatus ?? string.Empty;
                        if (status.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase))
                        {
                            var cr = _checkoutTable.NewRow();
                            cr["ReservationId"] = r.ReservationId;
                            cr["CustomerName"] = r.CustomerName ?? string.Empty;
                            cr["RoomType"] = r.RoomType ?? string.Empty;
                            cr["RoomNumber"] = r.RoomNumber ?? string.Empty;
                            cr["CheckInDate"] = r.CheckInDate.HasValue ? (object)r.CheckInDate.Value.Date : DBNull.Value;
                            cr["CheckOutDate"] = r.CheckOutDate.HasValue ? (object)r.CheckOutDate.Value.Date : DBNull.Value;
                            cr["AmountToPay"] = r.AmountToPay;
                            cr["ReservationStatus"] = "CheckedIn";
                            cr["PaymentStatus"] = r.PaymentStatus ?? string.Empty;
                            _checkoutTable.Rows.Add(cr);
                        }
                        else if (status.Equals("Reserved", StringComparison.OrdinalIgnoreCase))
                        {
                            // only add Reserved reservations to the check-in table
                            var cr = _checkinTable.NewRow();
                            cr["ReservationId"] = r.ReservationId;
                            cr["CustomerName"] = r.CustomerName ?? string.Empty;
                            cr["RoomType"] = r.RoomType ?? string.Empty;
                            cr["RoomNumber"] = r.RoomNumber ?? string.Empty;
                            cr["CheckInDate"] = r.CheckInDate.HasValue ? (object)r.CheckInDate.Value.Date : DBNull.Value;
                            cr["CheckOutDate"] = r.CheckOutDate.HasValue ? (object)r.CheckOutDate.Value.Date : DBNull.Value;
                            cr["AmountToPay"] = r.AmountToPay;
                            cr["ReservationStatus"] = r.ReservationStatus ?? string.Empty;
                            cr["PaymentStatus"] = r.PaymentStatus ?? string.Empty;
                            _checkinTable.Rows.Add(cr);
                        }
                    }

                    DGRIDCheckin.DataSource = _checkinTable;
                    dataGridView1.DataSource = _checkoutTable;
                }
                else
                {
                    // fallback: bind directly to checkin grid
                    DGRIDCheckin.DataSource = dataSource;
                }

                DGRIDCheckin.AutoGenerateColumns = true;
                DGRIDCheckin.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                if (DGRIDCheckin.Columns.Contains("ReservationId"))
                    DGRIDCheckin.Columns["ReservationId"].Visible = true;

                // ensure checkout grid formatting
                try
                {
                    dataGridView1.AutoGenerateColumns = true;
                    dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                }
                catch { }

                // wire selection changed to auto-prefill
                try
                {
                    DGRIDCheckin.SelectionChanged -= DGRIDCheckin_SelectionChanged;
                    DGRIDCheckin.SelectionChanged += DGRIDCheckin_SelectionChanged;
                }
                catch { }
            }
            catch
            {
                // ignore
            }
        }

        private void DGRIDCheckin_SelectionChanged(object sender, EventArgs e)
        {
            try
            {
                if (DGRIDCheckin.CurrentRow == null) return;
                var cell = DGRIDCheckin.CurrentRow.Cells["ReservationId"];
                if (cell == null || cell.Value == null) return;
                if (!int.TryParse(cell.Value.ToString(), out int reservationId)) return;

                var res = _reservationController.GetById(reservationId);
                if (res != null)
                {
                    PrefillFromReservationModel(res);
                }
            }
            catch { }
        }

        private DataTable CreateSchemaTable()
        {
            var table = new DataTable();
            table.Columns.Add("ReservationId", typeof(int));
            table.Columns.Add("CustomerName", typeof(string));
            table.Columns.Add("RoomType", typeof(string));
            table.Columns.Add("RoomNumber", typeof(string));
            table.Columns.Add("CheckInDate", typeof(DateTime));
            table.Columns.Add("CheckOutDate", typeof(DateTime));
            table.Columns.Add("AmountToPay", typeof(decimal));
            table.Columns.Add("ReservationStatus", typeof(string));
            table.Columns.Add("PaymentStatus", typeof(string));
            return table;
        }

        private void CopyCommonColumns(DataRow src, DataRow dest)
        {
            if (src == null || dest == null) return;
            dest["ReservationId"] = src.Table.Columns.Contains("ReservationId") && src["ReservationId"] != DBNull.Value ? src["ReservationId"] : 0;
            dest["CustomerName"] = src.Table.Columns.Contains("CustomerName") && src["CustomerName"] != DBNull.Value ? src["CustomerName"] : string.Empty;
            dest["RoomType"] = src.Table.Columns.Contains("RoomType") && src["RoomType"] != DBNull.Value ? src["RoomType"] : string.Empty;
            dest["RoomNumber"] = src.Table.Columns.Contains("RoomNumber") && src["RoomNumber"] != DBNull.Value ? src["RoomNumber"] : string.Empty;
            dest["CheckInDate"] = src.Table.Columns.Contains("CheckInDate") && src["CheckInDate"] != DBNull.Value ? src["CheckInDate"] : DBNull.Value;
            dest["CheckOutDate"] = src.Table.Columns.Contains("CheckOutDate") && src["CheckOutDate"] != DBNull.Value ? src["CheckOutDate"] : DBNull.Value;
            dest["AmountToPay"] = src.Table.Columns.Contains("AmountToPay") && src["AmountToPay"] != DBNull.Value ? src["AmountToPay"] : 0m;
            dest["ReservationStatus"] = src.Table.Columns.Contains("ReservationStatus") && src["ReservationStatus"] != DBNull.Value ? src["ReservationStatus"] : string.Empty;
            dest["PaymentStatus"] = src.Table.Columns.Contains("PaymentStatus") && src["PaymentStatus"] != DBNull.Value ? src["PaymentStatus"] : string.Empty;
        }

        // Select a reservation row in the grid by reservation id
        public void SelectReservationInGrid(int reservationId)
        {
            try
            {
                if (DGRIDCheckin == null || DGRIDCheckin.Rows.Count == 0) return;

                for (int i = 0; i < DGRIDCheckin.Rows.Count; i++)
                {
                    var row = DGRIDCheckin.Rows[i];
                    if (row == null) continue;
                    if (row.Cells["ReservationId"] == null || row.Cells["ReservationId"].Value == null) continue;

                    int id;
                    if (int.TryParse(row.Cells["ReservationId"].Value.ToString(), out id))
                    {
                        if (id == reservationId)
                        {
                            row.Selected = true;
                            try { DGRIDCheckin.CurrentCell = row.Cells[0]; } catch { }
                            break;
                        }
                    }
                }
            }
            catch
            {
                // ignore
            }
        }

        // Prefill UI controls from a reservation model
        public void PrefillFromReservationModel(CustomerReservationModel res)
        {
            if (res == null) return;

            // Safely set fields — Designer controls exist in partial class
            try
            {
                if (txtCustomerName != null) txtCustomerName.Text = res.CustomerName ?? string.Empty;

                if (cmbRoomType != null)
                {
                    cmbRoomType.Items.Clear();
                    if (!string.IsNullOrWhiteSpace(res.RoomType)) cmbRoomType.Items.Add(res.RoomType);
                    cmbRoomType.SelectedIndex = cmbRoomType.Items.Count > 0 ? 0 : -1;
                }

                if (cmbRoomNumber != null)
                {
                    cmbRoomNumber.Items.Clear();
                    if (!string.IsNullOrWhiteSpace(res.RoomNumber)) cmbRoomNumber.Items.Add(res.RoomNumber);
                    cmbRoomNumber.SelectedIndex = cmbRoomNumber.Items.Count > 0 ? 0 : -1;
                }

                if (txtRoomGuest != null) txtRoomGuest.Text = res.RoomGuest ?? string.Empty;

                if (checkindtpicker != null) checkindtpicker.Value = res.CheckInDate.HasValue ? res.CheckInDate.Value : DateTime.Now.Date;
                if (checkoutdtpicker != null) checkoutdtpicker.Value = res.CheckOutDate.HasValue ? res.CheckOutDate.Value : DateTime.Now.Date.AddDays(1);

                if (txtotalpriceNight != null) txtotalpriceNight.Text = res.TotalPricePerNight.ToString("F2");

                // compute reservation total (nights * price)
                decimal total = 0m;
                if (res.CheckInDate.HasValue && res.CheckOutDate.HasValue)
                {
                    var nights = (res.CheckOutDate.Value.Date - res.CheckInDate.Value.Date).Days;
                    if (nights < 1) nights = 1;
                    total = res.TotalPricePerNight * nights;
                }
                else
                {
                    total = res.AmountToPay > 0 ? res.AmountToPay : res.TotalPricePerNight;
                }

                // show total in the AmountPaid control (always show full reservation total)
                if (txtAmountPaid != null)
                {
                    txtAmountPaid.Text = total.ToString("F2");
                }

                // ensure payment status is not empty
                if (txtPaymentStatus != null)
                {
                    if (string.IsNullOrWhiteSpace(res.PaymentStatus))
                    {
                        if (res.AmountPaid >= total && total > 0)
                            txtPaymentStatus.Text = "Paid";
                        else
                            txtPaymentStatus.Text = "Full Payment";
                    }
                    else
                    {
                        txtPaymentStatus.Text = res.PaymentStatus;
                    }
                }

                // put reservation id for later actions
                if (textBox1 != null) textBox1.Text = res.ReservationId.ToString();

                // checkin button stays enabled

                // Do not overwrite an existing grid datasource provided by the reservation control.
                // Only show single item if grid is empty.
                try
                {
                    if (DGRIDCheckin != null && (DGRIDCheckin.DataSource == null || DGRIDCheckin.Rows.Count == 0))
                    {
                        var list = new List<CustomerReservationModel> { res };
                        DGRIDCheckin.DataSource = list;
                        // keep local reference if possible
                        _checkinTable = (DGRIDCheckin.DataSource as DataTable) ?? _checkinTable;
                    }
                }
                catch { }
            }
            catch
            {
                // ignore UI errors
            }
        }

        private void Btncheckin_Click(object sender, EventArgs e)
        {
            try
            {
                if (DGRIDCheckin == null || DGRIDCheckin.CurrentRow == null)
                {
                    MessageBox.Show("Select a reservation first.", "No selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var cell = DGRIDCheckin.CurrentRow.Cells["ReservationId"];
                if (cell == null || cell.Value == null)
                {
                    MessageBox.Show("Selected row does not contain a reservation id.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (!int.TryParse(cell.Value.ToString(), out int reservationId))
                {
                    MessageBox.Show("Invalid reservation id.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // gather payment fields from UI
                var paymentStatus = txtPaymentStatus?.Text?.Trim() ?? string.Empty;
                decimal amountPaid = 0m;
                decimal.TryParse(txtAmountPaid?.Text, out amountPaid);
                decimal changeDue = 0m;
                decimal.TryParse(txtotalpriceNight?.Text, out changeDue); // optional

                // perform check-in via controller
                bool ok = _reservationController.CheckInReservation(reservationId, paymentStatus, amountPaid, changeDue);
                if (!ok)
                {
                    MessageBox.Show("Failed to check in reservation.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // move row from checkin table to checkout table
                if (_checkinTable != null)
                {
                    var rows = _checkinTable.Select($"ReservationId = {reservationId}");
                    foreach (var r in rows)
                    {
                        // create checkout row copy
                        var newRow = _checkoutTable.NewRow();
                        foreach (DataColumn col in _checkoutTable.Columns)
                        {
                            if (_checkinTable.Columns.Contains(col.ColumnName))
                            {
                                newRow[col.ColumnName] = r[col.ColumnName] ?? DBNull.Value;
                            }
                        }
                        // ensure moved row status is CheckedIn
                        if (_checkoutTable.Columns.Contains("ReservationStatus"))
                            newRow["ReservationStatus"] = "CheckedIn";

                        _checkoutTable.Rows.Add(newRow);

                        // delete original
                        r.Delete();
                    }

                    // accept changes to update DataView
                    try { _checkinTable.AcceptChanges(); } catch { }
                }

                MessageBox.Show("Checked in successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // refresh grids
                try { DGRIDCheckin.Refresh(); } catch { }
                try { dataGridView1.Refresh(); } catch { }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Check-in failed: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CheckOutbtn_Click(object sender, EventArgs e)
        {
            try
            {
                if (dataGridView1 == null || dataGridView1.CurrentRow == null)
                {
                    MessageBox.Show("Select a guest/reservation to check out.", "No selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var row = dataGridView1.CurrentRow;

                int guestId = 0;
                int reservationId = 0;

                // try CustomerID first
                if (dataGridView1.Columns.Contains("CustomerID") && row.Cells["CustomerID"].Value != null)
                {
                    int.TryParse(row.Cells["CustomerID"].Value.ToString(), out guestId);
                }

                // try ReservationId as fallback
                if (dataGridView1.Columns.Contains("ReservationId") && row.Cells["ReservationId"].Value != null)
                {
                    int.TryParse(row.Cells["ReservationId"].Value.ToString(), out reservationId);
                }

                GOSO_Hotel.Model.GuestRecordModel guest = null;
                CustomerReservationModel reservation = null;

                var guestRepo = new GOSO_Hotel.Repository.GuestRecordRepository();

                if (guestId > 0)
                {
                    guest = guestRepo.GetById(guestId);
                }

                if (reservationId > 0)
                {
                    reservation = _reservationController.GetById(reservationId);
                }

                // If guest present but reservation missing, try to find reservation by room number
                if (reservation == null && guest != null && !string.IsNullOrWhiteSpace(guest.RoomNo))
                {
                    var all = _reservationController.GetAll();
                    if (all != null)
                    {
                        for (int i = 0; i < all.Count; i++)
                        {
                            var r = all[i];
                            if (r == null) continue;
                            if (string.IsNullOrWhiteSpace(r.RoomNumber)) continue;
                            if (!string.Equals(r.RoomNumber, guest.RoomNo, StringComparison.OrdinalIgnoreCase)) continue;
                            reservation = r;
                            break;
                        }
                    }
                }

                // If still no reservation, but we have a reservationId from grid attempt, get it
                if (reservation == null && reservationId > 0)
                {
                    reservation = _reservationController.GetById(reservationId);
                }

                if (reservation == null && guest == null)
                {
                    MessageBox.Show("Could not locate reservation or guest record for selected row.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Build billing model from reservation (prefer reservation data) and guest (to enrich)
                var billing = new GOSO_Hotel.Model.Model.BillingModel();

                if (reservation != null)
                {
                    billing.ReservationId = reservation.ReservationId;
                    billing.CustomerId = reservation.CustomerId;
                    billing.GuestName = reservation.CustomerName;
                    billing.Gender = reservation.Gender;
                    billing.RoomType = reservation.RoomType;
                    billing.RoomNumber = reservation.RoomNumber;
                    billing.NumberOfGuests = int.TryParse(reservation.RoomGuest, out var ng) ? ng : 1;
                    billing.CheckInDate = reservation.CheckInDate;
                    billing.CheckOutDate = reservation.CheckOutDate;
                    billing.RoomRate = reservation.TotalPricePerNight;
                    billing.LateCheckoutFee = 0m;
                    billing.DamageFee = 0m;
                    // compute totals
                    int nights = 1;
                    if (reservation.CheckInDate.HasValue && reservation.CheckOutDate.HasValue)
                    {
                        nights = (reservation.CheckOutDate.Value.Date - reservation.CheckInDate.Value.Date).Days;
                        if (nights < 1) nights = 1;
                    }
                    billing.TotalAmount = billing.RoomRate * nights;
                    billing.AmountPaidBefore = reservation.AmountPaid;
                    billing.AmountPaidNow = 0m;
                    billing.PaymentStatus = reservation.PaymentStatus;

                    // prefer guest id for checkout actions
                    billing.CustomerId = guest != null ? guest.CustomerID : reservation.CustomerId;
                }

                if (guest != null)
                {
                    // enrich
                    if (string.IsNullOrWhiteSpace(billing.GuestName)) billing.GuestName = guest.RoomNo; // best-effort
                    if (string.IsNullOrWhiteSpace(billing.RoomNumber)) billing.RoomNumber = guest.RoomNo;
                }

                // compute totals if missing
                if (billing.TotalAmount <= 0)
                {
                    int nights = 1;
                    if (billing.CheckInDate.HasValue && billing.CheckOutDate.HasValue)
                    {
                        nights = (billing.CheckOutDate.Value.Date - billing.CheckInDate.Value.Date).Days;
                        if (nights < 1) nights = 1;
                    }
                    billing.TotalAmount = billing.RoomRate * nights;
                }

                // open billing control and prefill
                var parentForm = this.FindForm();
                var billingControl = new UserControlBillingPayment();
                try { billingControl.Prefill(billing); } catch { }

                if (parentForm is FronDeskDashboard fd)
                {
                    fd.LoadUserControl(billingControl);
                }
                else if (parentForm is AdminDashboard admin)
                {
                    admin.LoadUserControl(billingControl);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error during check-out: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
