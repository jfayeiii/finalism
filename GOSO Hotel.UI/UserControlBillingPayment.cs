using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing.Printing;
using System.Globalization;
using GOSO_Hotel.Model.Model;
using GOSO_Hotel.Controller;


namespace GOSO_Hotel.UI
{
    public partial class UserControlBillingPayment : UserControl
    {
        private readonly CustomerReservationController _controller;
        // currently selected reservation/payment snapshot
        private decimal _currentAmountPaidBefore = 0m;
        private decimal _currentTotalAmount = 0m;
        // track current reservation id when control is opened from other places (checkin control)
        private int _currentReservationId = 0;

        public UserControlBillingPayment()
        {
            InitializeComponent();
            _controller = new CustomerReservationController();
            WireEvents();
            InitializeDgvBilling();
            LoadBillingGrid();
        }

        // Ensure dgvBilling initialized (designer has dgvBilling) - keep safe
        private void InitializeDgvBillingIfNeeded()
        {
            try
            {
                if (dgvBilling == null)
                {
                    dgvBilling = new DataGridView();
                    this.Controls.Add(dgvBilling);
                }

                dgvBilling.AutoGenerateColumns = false;
            }
            catch { }
        }

        private void WireEvents()
        {
            try
            {
                if (numberofguesttxt != null) numberofguesttxt.TextChanged += (s, e) => RecalculateTotals();
                if (txtdamagefee != null) txtdamagefee.TextChanged += (s, e) => RecalculateTotals();
                if (txtlatecheckoutfee != null) txtlatecheckoutfee.TextChanged += (s, e) => RecalculateTotals();
                if (roomratetxt != null) roomratetxt.TextChanged += (s, e) => RecalculateTotals();
                if (CheckinDatetxt != null) CheckinDatetxt.TextChanged += (s, e) => RecalculateTotals();
                if (CheckoutDatetxt != null) CheckoutDatetxt.TextChanged += (s, e) => RecalculateTotals();

                if (dgvBilling != null)
                {
                    dgvBilling.SelectionChanged -= DgvBilling_SelectionChanged;
                    dgvBilling.SelectionChanged += DgvBilling_SelectionChanged;
                }

                try { PrintRecieptbtn.Click -= PrintRecieptbtn_Click; } catch { }
                try { PrintRecieptbtn.Click += PrintRecieptbtn_Click; } catch { }
                // wire amount-now textbox if present to update change in real-time
                try
                {
                    var nowBox = FindFirstControlByName("txtamountnow", "txtAmountNow", "amountNow", "txtAmountPaid", "txtAmountPaid") as TextBox;
                    if (nowBox != null)
                    {
                        // remove previous handlers safely
                        nowBox.TextChanged -= NowBox_TextChanged;
                        nowBox.TextChanged += NowBox_TextChanged;
                    }
                    // also wire designer amount paid textbox explicitly if present
                    try
                    {
                        if (txtAmountPaid != null)
                        {
                            txtAmountPaid.TextChanged -= NowBox_TextChanged;
                            txtAmountPaid.TextChanged += NowBox_TextChanged;
                        }
                    }
                    catch { }
                }
                catch { }
            }
            catch { }
        }

        private void NowBox_TextChanged(object sender, EventArgs e)
        {
            UpdatePaymentDisplay();
        }

        private decimal ParseDecimalSafe(string txt)
        {
            if (string.IsNullOrWhiteSpace(txt)) return 0m;
            decimal v;
            if (decimal.TryParse(txt, NumberStyles.Any, CultureInfo.InvariantCulture, out v)) return v;
            if (decimal.TryParse(txt, NumberStyles.Any, CultureInfo.CurrentCulture, out v)) return v;
            // remove currency symbols and try
            var cleaned = new string(txt.Where(c => char.IsDigit(c) || c == '.' || c == ',' || c == '-').ToArray());
            if (decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.CurrentCulture, out v)) return v;
            return 0m;
        }

        private void RecalculateTotals()
        {
            try
            {
                var (nights, subtotal, total) = ComputeTotals();
                if (txtsubtotal != null) txtsubtotal.Text = subtotal.ToString("F2");
                if (txttotalamount != null) txttotalamount.Text = total.ToString("F2");
                // remember current total (fees only) for payment calculations and update change display
                _currentTotalAmount = total; // ComputeTotals returns fees-only as total
                UpdatePaymentDisplay();
            }
            catch { }
        }

        // Compute nights, subtotal and total using current form state (room rate, dates, guests, fees)
        private (int nights, decimal subtotal, decimal total) ComputeTotals()
        {
            try
            {
                decimal rate = ParseDecimalSafe(roomratetxt?.Text ?? "0");
                // ignore guests for subtotal calculation
                DateTime ci, co; int nights = 1;
                if (DateTime.TryParse(CheckinDatetxt?.Text, out ci) && DateTime.TryParse(CheckoutDatetxt?.Text, out co))
                {
                    nights = (co.Date - ci.Date).Days; if (nights < 1) nights = 1;
                }

                decimal damage = ParseDecimalSafe(txtdamagefee?.Text ?? "0");
                decimal late = ParseDecimalSafe(txtlatecheckoutfee?.Text ?? "0");

                // subtotal = nights * rate (ignore guests)
                decimal subtotal = nights * rate;
                // total for billing view is additional fees only (damage + late)
                decimal total = damage + late;

                return (nights, subtotal, total);
            }
            catch
            {
                return (1, 0m, 0m);
            }
        }

        private Control FindFirstControlByName(params string[] names)
        {
            if (names == null) return null;
            foreach (var name in names)
            {
                if (string.IsNullOrWhiteSpace(name)) continue;
                var matches = this.Controls.Find(name, true);
                if (matches != null && matches.Length > 0) return matches[0];
            }
            return null;
        }

        // Prefill used by other controls
        public void Prefill(BillingModel billing)
        {
            if (billing == null) return;
            try
            {
                GuestNametxt.Text = billing.GuestName ?? string.Empty;
                Gendertxt.Text = billing.Gender ?? string.Empty;
                RoomTypetxt.Text = billing.RoomType ?? string.Empty;
                RoomNumbertxt.Text = billing.RoomNumber ?? string.Empty;
                CheckinDatetxt.Text = billing.CheckInDate.HasValue ? billing.CheckInDate.Value.ToString("yyyy-MM-dd") : string.Empty;
                CheckoutDatetxt.Text = billing.CheckOutDate.HasValue ? billing.CheckOutDate.Value.ToString("yyyy-MM-dd") : string.Empty;
                numberofguesttxt.Text = billing.NumberOfGuests > 0 ? billing.NumberOfGuests.ToString() : (numberofguesttxt.Text ?? "1");
                roomratetxt.Text = billing.RoomRate.ToString("F2");
                txtdamagefee.Text = billing.DamageFee.ToString("F2");
                txtlatecheckoutfee.Text = billing.LateCheckoutFee.ToString("F2");

                // compute and show subtotal/total from billing data (don't confuse total with amount paid)
                try
                {
                    int nights = 1;
                    if (billing.CheckInDate.HasValue && billing.CheckOutDate.HasValue)
                    {
                        nights = (billing.CheckOutDate.Value.Date - billing.CheckInDate.Value.Date).Days;
                        if (nights < 1) nights = 1;
                    }
                    // subtotal is nights * room rate (ignore guests)
                    var subtotal = billing.RoomRate * nights;
                    var total = subtotal + billing.DamageFee + billing.LateCheckoutFee;
                    if (txtsubtotal != null) txtsubtotal.Text = subtotal.ToString("F2");
                    if (txttotalamount != null) txttotalamount.Text = total.ToString("F2");
                }
                catch { }

                RecalculateTotals();

                // remember reservation id if provided so Print can checkout when opened from other controls
                try
                {
                    if (billing.ReservationId > 0)
                    {
                        _currentReservationId = billing.ReservationId;

                        // ensure reservation exists in the billing grid (some flows open billing before marking CheckedOut)
                        try
                        {
                            if (dgvBilling != null)
                            {
                                var existing = dgvBilling.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => r.Cells["ReservationId"]?.Value != null && int.TryParse(r.Cells["ReservationId"].Value.ToString(), out int v) && v == _currentReservationId);
                                if (existing == null)
                                {
                                    var resModel = _controller.GetById(_currentReservationId);
                                    if (resModel != null)
                                    {
                                        UpsertBillingRow(resModel);
                                    }
                                }
                            }
                        }
                        catch { }

                        // select it
                        try { SelectReservationInGrid(_currentReservationId); } catch { }
                    }
                }
                catch { }
            }
            catch { }
        }

        // Initialize dgv columns and behavior
        private void InitializeDgvBilling()
        {
            try
            {
                if (dgvBilling == null)
                {
                    InitializeDgvBillingIfNeeded();
                }

                dgvBilling.SelectionChanged -= DgvBilling_SelectionChanged;
                dgvBilling.Columns.Clear();

                var cId = new DataGridViewTextBoxColumn { Name = "ReservationId", HeaderText = "ReservationId", DataPropertyName = "ReservationId", Visible = false };
                var cGuest = new DataGridViewTextBoxColumn { Name = "CustomerName", HeaderText = "Guest", DataPropertyName = "CustomerName" };
                var cRoom = new DataGridViewTextBoxColumn { Name = "RoomNumber", HeaderText = "Room #", DataPropertyName = "RoomNumber" };
                var cCI = new DataGridViewTextBoxColumn { Name = "CheckIn", HeaderText = "Check-In", DataPropertyName = "CheckInDate" };
                var cCO = new DataGridViewTextBoxColumn { Name = "CheckOut", HeaderText = "Check-Out", DataPropertyName = "CheckOutDate" };
                var cPrice = new DataGridViewTextBoxColumn { Name = "PricePerNight", HeaderText = "Price/Night", DataPropertyName = "TotalPricePerNight" };
                var cPaid = new DataGridViewTextBoxColumn { Name = "AmountPaid", HeaderText = "Amount Paid", DataPropertyName = "AmountPaid" };
                var cStatus = new DataGridViewTextBoxColumn { Name = "PaymentStatus", HeaderText = "Payment Status", DataPropertyName = "PaymentStatus" };

                dgvBilling.Columns.AddRange(new DataGridViewColumn[] { cId, cGuest, cRoom, cCI, cCO, cPrice, cPaid, cStatus });
                dgvBilling.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dgvBilling.MultiSelect = false;
                dgvBilling.ReadOnly = true;
                dgvBilling.AllowUserToAddRows = false;
                dgvBilling.AllowUserToDeleteRows = false;
                dgvBilling.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

                dgvBilling.SelectionChanged += DgvBilling_SelectionChanged;
            }
            catch { }
        }

        private void LoadBillingGrid()
        {
            try
            {
                if (dgvBilling == null) return;
                // ensure columns exist
                InitializeDgvBillingIfNeeded();
                InitializeDgvBilling();
                dgvBilling.Rows.Clear();
                var items = _controller.GetAll();
                if (items == null) return;

                foreach (var r in items)
                {
                    if (r == null) continue;
                    if (string.IsNullOrWhiteSpace(r.ReservationStatus)) continue;
                    // only show reservations that have been checked out
                    if (!r.ReservationStatus.Equals("CheckedOut", StringComparison.OrdinalIgnoreCase)) continue;

                    var ci = r.CheckInDate.HasValue ? r.CheckInDate.Value.ToString("yyyy-MM-dd") : string.Empty;
                    var co = r.CheckOutDate.HasValue ? r.CheckOutDate.Value.ToString("yyyy-MM-dd") : string.Empty;
                    // show amount paid if present, otherwise show amount to pay (full payment)
                    var displayPaid = r.AmountPaid > 0m ? r.AmountPaid : r.AmountToPay;
                    dgvBilling.Rows.Add(r.ReservationId, r.CustomerName ?? string.Empty, r.RoomNumber ?? string.Empty, ci, co, r.TotalPricePerNight.ToString("F2"), displayPaid.ToString("F2"), r.PaymentStatus ?? string.Empty);
                }
                // clear any automatic selection so we don't pick the first row by default
                try { dgvBilling.ClearSelection(); } catch { }

                // if a reservation id was provided when opening the control, select it now
                try { if (_currentReservationId > 0) SelectReservationInGrid(_currentReservationId); } catch { }
            }
            catch { }
        }

        private void DgvBilling_SelectionChanged(object sender, EventArgs e)
        {
            try
            {
                if (dgvBilling.CurrentRow == null) return;
                var row = dgvBilling.CurrentRow;
                if (row == null) return;
                if (row.Cells["ReservationId"].Value == null) return;

                if (!int.TryParse(row.Cells["ReservationId"].Value.ToString(), out int resId)) return;
                var res = _controller.GetById(resId);
                if (res == null) return;

                GuestNametxt.Text = res.CustomerName ?? string.Empty;
                Gendertxt.Text = res.Gender ?? string.Empty;
                RoomTypetxt.Text = res.RoomType ?? string.Empty;
                RoomNumbertxt.Text = res.RoomNumber ?? string.Empty;
                CheckinDatetxt.Text = res.CheckInDate.HasValue ? res.CheckInDate.Value.ToString("yyyy-MM-dd") : string.Empty;
                CheckoutDatetxt.Text = res.CheckOutDate.HasValue ? res.CheckOutDate.Value.ToString("yyyy-MM-dd") : string.Empty;
                numberofguesttxt.Text = res.RoomGuest ?? "1";
                roomratetxt.Text = res.TotalPricePerNight.ToString("F2");

                // subtotal = nights * price * guests
                int nights = 1;
                if (res.CheckInDate.HasValue && res.CheckOutDate.HasValue)
                {
                    nights = (res.CheckOutDate.Value.Date - res.CheckInDate.Value.Date).Days;
                    if (nights < 1) nights = 1;
                }
                // subtotal is nights * room rate (ignore guests)
                var subtotal = nights * res.TotalPricePerNight;
                txtsubtotal.Text = subtotal.ToString("F2");
                
                // compute total = subtotal + fees (do not overwrite total with AmountPaid)
                var damage = ParseDecimalSafe(txtdamagefee?.Text ?? "0");
                var late = ParseDecimalSafe(txtlatecheckoutfee?.Text ?? "0");
                var total = damage + late;
                txttotalamount.Text = total.ToString("F2");

                // store current total (fees) and clear amount-paid-before for fee calculation
                _currentTotalAmount = total;
                // we do not count previous reservation payments towards these extra fees by default
                _currentAmountPaidBefore = 0m;
                UpdatePaymentDisplay();
            }
            catch { }
        }

        // Update change/balance fields using current total and amount paid now (and previous payments)
        private void UpdatePaymentDisplay()
        {
            try
            {
                // find amount-now textbox; prefer designer `txtAmountPaid` if present
                var nowBox = FindFirstControlByName("txtAmountPaid", "txtamountnow", "txtAmountNow", "amountNow", "txtamountnow") as TextBox;
                decimal amountNow = 0m;
                if (nowBox != null) amountNow = ParseDecimalSafe(nowBox.Text);

                // compute totals
                var total = _currentTotalAmount;
                var prev = _currentAmountPaidBefore;
                // For fees-only billing we treat additional amount due as: extraFees - amountNow
                // change = amountNow - extraFees (previous payments not applied here)
                decimal change = amountNow - total;
                if (change < 0m) change = 0m;

                decimal balance = total - amountNow;
                if (balance < 0m) balance = 0m;

                // find change/balance controls and update
                var changeBox = FindFirstControlByName("txtChangeDue", "txtchange", "txtChange", "txtChangeDue") as TextBox;
                var balanceBox = FindFirstControlByName("txtbalance", "txtBalance", "txtBalanceDue", "txtbalance") as TextBox;

                if (changeBox != null) changeBox.Text = change.ToString("F2");
                if (balanceBox != null) balanceBox.Text = balance.ToString("F2");
            }
            catch { }
        }

        private void PrintRecieptbtn_Click(object sender, EventArgs e)
        {
            try
            {
                // determine reservation id from selected grid row if any
                int reservationId = 0;
                if (dgvBilling.CurrentRow != null && dgvBilling.CurrentRow.Cells["ReservationId"].Value != null)
                    int.TryParse(dgvBilling.CurrentRow.Cells["ReservationId"].Value.ToString(), out reservationId);

                // fallback: try to find reservation by room number + guest
                if (reservationId == 0)
                {
                    var room = RoomNumbertxt.Text?.Trim();
                    var guest = GuestNametxt.Text?.Trim();
                    var all = _controller.GetAll();
                    if (all != null)
                    {
                        var match = all.FirstOrDefault(x => string.Equals(x.RoomNumber, room, StringComparison.OrdinalIgnoreCase) && string.Equals(x.CustomerName, guest, StringComparison.OrdinalIgnoreCase));
                        if (match != null) reservationId = match.ReservationId;
                    }
                }

                CustomerReservationModel res = null;
                if (reservationId > 0) res = _controller.GetById(reservationId);

                // build billing model from form and reservation
                var billing = new BillingModel();
                billing.GuestName = GuestNametxt.Text;
                billing.Gender = Gendertxt.Text;
                billing.RoomType = RoomTypetxt.Text;
                billing.RoomNumber = RoomNumbertxt.Text;
                billing.CheckInDate = DateTime.TryParse(CheckinDatetxt.Text, out var ci) ? (DateTime?)ci : null;
                billing.CheckOutDate = DateTime.TryParse(CheckoutDatetxt.Text, out var co) ? (DateTime?)co : null;
                billing.RoomRate = ParseDecimalSafe(roomratetxt.Text);
                billing.LateCheckoutFee = ParseDecimalSafe(txtlatecheckoutfee.Text);
                billing.DamageFee = ParseDecimalSafe(txtdamagefee.Text);
                billing.NumberOfGuests = int.TryParse(numberofguesttxt.Text, out var ng) ? ng : 1;

                // compute subtotal and total according to current fields
                billing.TotalAmount = ParseDecimalSafe(txttotalamount.Text);
                billing.AmountPaidBefore = res != null ? (res.AmountPaid > 0 ? res.AmountPaid : res.AmountToPay) : 0m; // prefer AmountPaid but fall back to AmountToPay

                // read amount paid now from UI if user entered (prefer designer `txtAmountPaid`)
                decimal amountNow = 0m;
                var nowCtrl = FindFirstControlByName("txtAmountPaid", "txtamountnow", "txtAmountNow", "txtamountnow") as TextBox;
                if (nowCtrl != null) amountNow = ParseDecimalSafe(nowCtrl.Text);

                billing.AmountPaidNow = amountNow;

                // Save: mark reservation CheckedOut and record fees (use controller.CheckOutReservation)
                if (res != null)
                {
                    // If control was opened with a reservation id (from check-in/out control), prefer that
                    int toCheckoutId = _currentReservationId > 0 ? _currentReservationId : (res != null ? res.ReservationId : 0);

                    if (toCheckoutId > 0)
                    {
                        var ok = _controller.CheckOutReservation(toCheckoutId, amountNow, billing.DamageFee, billing.LateCheckoutFee);
                        if (!ok)
                        {
                            MessageBox.Show("Failed to checkout reservation. The database update may have failed.", "Checkout Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }

                        // refresh grid for this reservation
                        try
                        {
                            var updated = _controller.GetById(toCheckoutId);
                            if (updated != null)
                            {
                                UpsertBillingRow(updated);
                            }
                            else
                            {
                                LoadBillingGrid();
                            }
                        }
                        catch { LoadBillingGrid(); }
                    }
                }

                // compute totals and payment breakdown for the receipt (fees-only)
                var (nightsCalc, subtotalCalc, totalCalc) = ComputeTotals(); // totalCalc == damage+late
                var amountPaidBefore = billing.AmountPaidBefore; // shown for info only
                var amountPaidNow = billing.AmountPaidNow;
                var extraFees = billing.DamageFee + billing.LateCheckoutFee;
                // additional fee due after amountPaidNow (we treat previous payments as not covering fees)
                var additionalFeeDue = extraFees - amountPaidNow;
                if (additionalFeeDue < 0m) additionalFeeDue = 0m;
                // change is amountNow - extraFees
                var changeLocal = amountPaidNow - extraFees;
                if (changeLocal < 0m) changeLocal = 0m;
                var balanceLocal = extraFees - amountPaidNow;
                if (balanceLocal < 0m) balanceLocal = 0m;

                // Print professional receipt
                var pd = new PrintDocument();
                pd.DefaultPageSettings.Landscape = false;
                pd.PrintPage += (s, ev) =>
                {
                    var g = ev.Graphics;
                    int margin = 40;
                    int left = margin;
                    int right = ev.PageBounds.Width - margin;
                    float y = margin;

                    var headerFont = new Font("Segoe UI", 18, FontStyle.Bold);
                    var subHeaderFont = new Font("Segoe UI", 12, FontStyle.Bold);
                    var regularFont = new Font("Segoe UI", 10, FontStyle.Regular);
                    var boldFont = new Font("Segoe UI", 10, FontStyle.Bold);

                    // Hotel header
                    string hotel = "GOSO HOTEL";
                    var hs = g.MeasureString(hotel, headerFont);
                    g.DrawString(hotel, headerFont, Brushes.Black, (ev.PageBounds.Width - hs.Width) / 2f, y);
                    y += hs.Height + 4f;

                    string addr = "123 Hotel Street, City · (02) 1234-5678 · info@gosohotel.example";
                    var asz = g.MeasureString(addr, regularFont);
                    g.DrawString(addr, regularFont, Brushes.Gray, (ev.PageBounds.Width - asz.Width) / 2f, y);
                    y += asz.Height + 10f;

                    // title
                    string title = "Official Billing Receipt";
                    var tsize = g.MeasureString(title, subHeaderFont);
                    g.DrawString(title, subHeaderFont, Brushes.Black, (ev.PageBounds.Width - tsize.Width) / 2f, y);
                    y += tsize.Height + 8f;

                    // guest info
                    g.DrawString("Guest:", boldFont, Brushes.Black, left, y);
                    g.DrawString(billing.GuestName ?? string.Empty, regularFont, Brushes.Black, left + 80, y);
                    y += regularFont.GetHeight(g) + 2f;

                    g.DrawString("Room:", boldFont, Brushes.Black, left, y);
                    g.DrawString($"{billing.RoomType} {billing.RoomNumber}", regularFont, Brushes.Black, left + 80, y);
                    y += regularFont.GetHeight(g) + 2f;

                    g.DrawString("Stay:", boldFont, Brushes.Black, left, y);
                    var stay = (billing.CheckInDate.HasValue ? billing.CheckInDate.Value.ToString("yyyy-MM-dd") : "") + " to " + (billing.CheckOutDate.HasValue ? billing.CheckOutDate.Value.ToString("yyyy-MM-dd") : "");
                    g.DrawString(stay, regularFont, Brushes.Black, left + 80, y);
                    y += regularFont.GetHeight(g) + 8f;

                    // items
                    int col1 = left;
                    int col2 = left + 300;
                    int col3 = right - 120;

                    g.DrawString("Description", boldFont, Brushes.Black, col1, y);
                    g.DrawString("Qty/Info", boldFont, Brushes.Black, col2, y);
                    g.DrawString("Amount", boldFont, Brushes.Black, col3, y);
                    y += regularFont.GetHeight(g) + 6f;

                    void Item(string desc, string info, string amt)
                    {
                        g.DrawString(desc, regularFont, Brushes.Black, col1, y);
                        g.DrawString(info, regularFont, Brushes.Black, col2, y);
                        var msz = g.MeasureString(amt, regularFont);
                        g.DrawString(amt, regularFont, Brushes.Black, col3 + (120 - msz.Width), y);
                        y += regularFont.GetHeight(g) + 4f;
                    }

                    int nights = 1;
                    if (billing.CheckInDate.HasValue && billing.CheckOutDate.HasValue)
                    {
                        nights = (billing.CheckOutDate.Value.Date - billing.CheckInDate.Value.Date).Days;
                        if (nights < 1) nights = 1;
                    }

                    Item("Room Rate (per night)", billing.RoomRate.ToString("F2"), (billing.RoomRate).ToString("F2"));
                    Item("Nights", nights.ToString(), (billing.RoomRate * nights).ToString("F2"));
                    Item("Guests", billing.NumberOfGuests.ToString(), "");

                    if (billing.DamageFee > 0) Item("Damage Fee", "", billing.DamageFee.ToString("F2"));
                    if (billing.LateCheckoutFee > 0) Item("Late Checkout Fee", "", billing.LateCheckoutFee.ToString("F2"));

                    y += 6f; g.DrawLine(Pens.LightGray, left, y, right, y); y += 8f;

                    // totals (subtotal = room nights * rate; total shown is fees-only)
                    var subtotal = subtotalCalc;
                    var total = totalCalc;

                    g.DrawString("Subtotal:", boldFont, Brushes.Black, col2, y);
                    g.DrawString(subtotal.ToString("F2"), boldFont, Brushes.Black, col3 + (120 - g.MeasureString(subtotal.ToString("F2"), boldFont).Width), y);
                    y += regularFont.GetHeight(g) + 4f;

                    g.DrawString("Total:", subHeaderFont, Brushes.Black, col2, y);
                    g.DrawString(total.ToString("F2"), subHeaderFont, Brushes.Black, col3 + (120 - g.MeasureString(total.ToString("F2"), subHeaderFont).Width), y);
                    y += regularFont.GetHeight(g) + 8f;

                    // show fees and payments breakdown
                    g.DrawString("Previous Payment:", boldFont, Brushes.Black, col2, y);
                    g.DrawString(amountPaidBefore.ToString("F2"), boldFont, Brushes.Black, col3 + (120 - g.MeasureString(amountPaidBefore.ToString("F2"), boldFont).Width), y);
                    y += regularFont.GetHeight(g) + 4f;

                    g.DrawString("Extra Charges (Damage+Late):", boldFont, Brushes.Black, col2, y);
                    g.DrawString(extraFees.ToString("F2"), boldFont, Brushes.Black, col3 + (120 - g.MeasureString(extraFees.ToString("F2"), boldFont).Width), y);
                    y += regularFont.GetHeight(g) + 4f;

                    g.DrawString("Amount Paid Now:", boldFont, Brushes.Black, col2, y);
                    g.DrawString(amountPaidNow.ToString("F2"), boldFont, Brushes.Black, col3 + (120 - g.MeasureString(amountPaidNow.ToString("F2"), boldFont).Width), y);
                    y += regularFont.GetHeight(g) + 4f;

                    g.DrawString("Additional Fee Due:", boldFont, Brushes.Black, col2, y);
                    g.DrawString(additionalFeeDue.ToString("F2"), boldFont, Brushes.Black, col3 + (120 - g.MeasureString(additionalFeeDue.ToString("F2"), boldFont).Width), y);
                    y += regularFont.GetHeight(g) + 4f;

                    g.DrawString("Change:", boldFont, Brushes.Black, col2, y);
                    g.DrawString(changeLocal.ToString("F2"), boldFont, Brushes.Black, col3 + (120 - g.MeasureString(changeLocal.ToString("F2"), boldFont).Width), y);
                    y += regularFont.GetHeight(g) + 12f;

                    // footer
                    var note = "Thank you for staying at GOSO Hotel. Please keep this receipt for your records.";
                    var nf = new Font("Segoe UI", 9, FontStyle.Italic);
                    var nsz = g.MeasureString(note, nf, right - left);
                    g.DrawString(note, nf, Brushes.Black, (ev.PageBounds.Width - nsz.Width) / 2f, y);

                    ev.HasMorePages = false;
                };

                using (var preview = new PrintPreviewDialog())
                {
                    preview.Document = pd;
                    try { preview.Width = 900; preview.Height = 700; } catch { }
                    preview.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Print failed: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpsertBillingRow(CustomerReservationModel r)
        {
            try
            {
                if (r == null || dgvBilling == null) return;

                // find existing row by ReservationId
                DataGridViewRow found = null;
                foreach (DataGridViewRow row in dgvBilling.Rows)
                {
                    if (row == null || row.Cells["ReservationId"] == null || row.Cells["ReservationId"].Value == null) continue;
                    if (int.TryParse(row.Cells["ReservationId"].Value.ToString(), out int id) && id == r.ReservationId)
                    {
                        found = row;
                        break;
                    }
                }

                var ci = r.CheckInDate.HasValue ? r.CheckInDate.Value.ToString("yyyy-MM-dd") : string.Empty;
                var co = r.CheckOutDate.HasValue ? r.CheckOutDate.Value.ToString("yyyy-MM-dd") : string.Empty;
                var price = r.TotalPricePerNight.ToString("F2");
                var paid = (r.AmountPaid > 0m ? r.AmountPaid : r.AmountToPay).ToString("F2");

                if (found != null)
                {
                    found.Cells["ReservationId"].Value = r.ReservationId;
                    found.Cells["CustomerName"].Value = r.CustomerName ?? string.Empty;
                    found.Cells["RoomNumber"].Value = r.RoomNumber ?? string.Empty;
                    found.Cells["CheckIn"].Value = ci;
                    found.Cells["CheckOut"].Value = co;
                    found.Cells["PricePerNight"].Value = price;
                    found.Cells["AmountPaid"].Value = paid;
                    found.Cells["PaymentStatus"].Value = r.PaymentStatus ?? string.Empty;

                    try { dgvBilling.ClearSelection(); found.Selected = true; } catch { }
                }
                else
                {
                    int idx = dgvBilling.Rows.Add(r.ReservationId, r.CustomerName ?? string.Empty, r.RoomNumber ?? string.Empty, ci, co, price, paid, r.PaymentStatus ?? string.Empty);
                    try { dgvBilling.ClearSelection(); dgvBilling.Rows[idx].Selected = true; } catch { }
                }
            }
            catch { }
        }

        // Select a reservation row in the billing grid by reservation id
        public void SelectReservationInGrid(int reservationId)
        {
            try
            {
                if (dgvBilling == null || dgvBilling.Rows.Count == 0) return;

                for (int i = 0; i < dgvBilling.Rows.Count; i++)
                {
                    var row = dgvBilling.Rows[i];
                    if (row == null) continue;
                    if (row.Cells["ReservationId"] == null || row.Cells["ReservationId"].Value == null) continue;

                    if (int.TryParse(row.Cells["ReservationId"].Value.ToString(), out int id) && id == reservationId)
                    {
                        try
                        {
                            dgvBilling.ClearSelection();
                            row.Selected = true;
                            dgvBilling.CurrentCell = row.Cells[0];
                        }
                        catch { }
                        // ensure UI updates
                        try { DgvBilling_SelectionChanged(this, EventArgs.Empty); } catch { }
                        break;
                    }
                }
            }
            catch { }
        }
    }
}

