using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace PickTrackingApp
{
    public partial class MainForm : Form
    {
        private enum AppState { Idle, Collecting }

        private AppState currentState = AppState.Idle;
        private string currentLocation = "";
        private Dictionary<string, ItemInfo> items = new Dictionary<string, ItemInfo>();
        private DatabaseHelper db = new DatabaseHelper();
        private string barcodeBuffer = "";

        private Label lblStatus;
        private Label lblLocation;
        private ListBox lstItems;
        private Label lblLastScan;
        private Label lblCurrentInput;   // новый индикатор для отображения вводимого штрихкода
        private TextBox txtSearchLocation;
        private TextBox txtSearchSku;
        private Button btnSearch;
        private Label lblSearchResult;

        public MainForm()
        {
            InitializeComponents();
            SetupKeyCapture();
        }

        private void InitializeComponents()
        {
            this.Text = "Учёт сборки поставок";
            this.WindowState = FormWindowState.Maximized;
            this.BackColor = Color.Black;
            this.Font = new Font("Consolas", 16, FontStyle.Bold);

            // Верхний статус
            lblStatus = new Label();
            lblStatus.Text = "Ожидание сканирования грузоместа";
            lblStatus.ForeColor = Color.Yellow;
            lblStatus.BackColor = Color.Black;
            lblStatus.Dock = DockStyle.Top;
            lblStatus.Height = 60;
            lblStatus.TextAlign = ContentAlignment.MiddleCenter;
            lblStatus.Font = new Font("Consolas", 20, FontStyle.Bold);

            // Текущее грузоместо
            lblLocation = new Label();
            lblLocation.Text = "";
            lblLocation.ForeColor = Color.Cyan;
            lblLocation.BackColor = Color.Black;
            lblLocation.Dock = DockStyle.Top;
            lblLocation.Height = 50;
            lblLocation.TextAlign = ContentAlignment.MiddleCenter;
            lblLocation.Font = new Font("Consolas", 18, FontStyle.Bold);

            // Список товаров
            lstItems = new ListBox();
            lstItems.Dock = DockStyle.Fill;
            lstItems.BackColor = Color.Black;
            lstItems.ForeColor = Color.Lime;
            lstItems.Font = new Font("Consolas", 14);
            lstItems.DrawMode = DrawMode.OwnerDrawFixed;
            lstItems.ItemHeight = 30;
            lstItems.DrawItem += LstItems_DrawItem;
            lstItems.Padding = new Padding(5, 0, 0, 0);

            // Нижняя информационная панель (две строки)
            var bottomPanel = new TableLayoutPanel();
            bottomPanel.Dock = DockStyle.Bottom;
            bottomPanel.Height = 70;
            bottomPanel.BackColor = Color.Black;
            bottomPanel.ColumnCount = 1;
            bottomPanel.RowCount = 2;
            bottomPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            bottomPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            lblLastScan = new Label();
            lblLastScan.Text = "Последний скан: --";
            lblLastScan.ForeColor = Color.White;
            lblLastScan.BackColor = Color.Black;
            lblLastScan.TextAlign = ContentAlignment.MiddleLeft;
            lblLastScan.Font = new Font("Consolas", 12);
            lblLastScan.Dock = DockStyle.Fill;
            bottomPanel.Controls.Add(lblLastScan, 0, 0);

            lblCurrentInput = new Label();
            lblCurrentInput.Text = "Вводится: ";
            lblCurrentInput.ForeColor = Color.Yellow;
            lblCurrentInput.BackColor = Color.Black;
            lblCurrentInput.TextAlign = ContentAlignment.MiddleLeft;
            lblCurrentInput.Font = new Font("Consolas", 12);
            lblCurrentInput.Dock = DockStyle.Fill;
            bottomPanel.Controls.Add(lblCurrentInput, 0, 1);

            // Панель поиска (исправлены ширины колонок)
            TableLayoutPanel searchPanel = new TableLayoutPanel();
            searchPanel.Dock = DockStyle.Bottom;
            searchPanel.Height = 100;
            searchPanel.BackColor = Color.DarkSlateGray;
            searchPanel.ColumnCount = 3;
            searchPanel.RowCount = 2;
            // Увеличиваем первую колонку, чтобы текст "Грузоместо:" помещался
            searchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
            searchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));
            searchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));

            Label lblLoc = new Label();
            lblLoc.Text = "Грузоместо:";
            lblLoc.ForeColor = Color.White;
            lblLoc.TextAlign = ContentAlignment.MiddleRight;
            lblLoc.Font = new Font("Consolas", 12);
            searchPanel.Controls.Add(lblLoc, 0, 0);

            txtSearchLocation = new TextBox();
            txtSearchLocation.Font = new Font("Consolas", 12);
            txtSearchLocation.BackColor = Color.White;
            txtSearchLocation.ForeColor = Color.Black;
            txtSearchLocation.Dock = DockStyle.Fill;
            searchPanel.Controls.Add(txtSearchLocation, 1, 0);

            Label lblSku = new Label();
            lblSku.Text = "SKU_товара:";
            lblSku.ForeColor = Color.White;
            lblSku.TextAlign = ContentAlignment.MiddleRight;
            lblSku.Font = new Font("Consolas", 12);
            searchPanel.Controls.Add(lblSku, 0, 1);

            txtSearchSku = new TextBox();
            txtSearchSku.Font = new Font("Consolas", 12);
            txtSearchSku.BackColor = Color.White;
            txtSearchSku.ForeColor = Color.Black;
            txtSearchSku.Dock = DockStyle.Fill;
            searchPanel.Controls.Add(txtSearchSku, 1, 1);

            btnSearch = new Button();
            btnSearch.Text = "Найти время";
            btnSearch.Font = new Font("Consolas", 12);
            btnSearch.Dock = DockStyle.Fill;
            btnSearch.Click += BtnSearch_Click;
            searchPanel.Controls.Add(btnSearch, 2, 0);
            searchPanel.SetColumnSpan(btnSearch, 1);
            searchPanel.SetRowSpan(btnSearch, 2);

            lblSearchResult = new Label();
            lblSearchResult.Text = "Результат: --";
            lblSearchResult.ForeColor = Color.LightGreen;
            lblSearchResult.Dock = DockStyle.Fill;
            lblSearchResult.TextAlign = ContentAlignment.MiddleLeft;
            lblSearchResult.Font = new Font("Consolas", 11);
            searchPanel.Controls.Add(lblSearchResult, 2, 1);

            // Добавляем элементы на форму (снизу вверх)
            this.Controls.Add(lstItems);
            this.Controls.Add(bottomPanel);
            this.Controls.Add(lblLocation);
            this.Controls.Add(lblStatus);
            this.Controls.Add(searchPanel);
        }

        private void LstItems_DrawItem(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index >= 0 && e.Index < lstItems.Items.Count)
            {
                string text = lstItems.Items[e.Index].ToString();
                e.Graphics.DrawString(text, e.Font, Brushes.Lime, e.Bounds.X + 5, e.Bounds.Y + 4);
            }
            e.DrawFocusRectangle();
        }

        private void SetupKeyCapture()
        {
            this.KeyPreview = true;
            this.KeyPress += MainForm_KeyPress;
        }

        // Логика перехвата клавиш — полностью сохранена из вашей рабочей версии
        private void MainForm_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                if (!string.IsNullOrEmpty(barcodeBuffer))
                {
                    ProcessBarcode(barcodeBuffer);
                    barcodeBuffer = "";
                    UpdateCurrentInputDisplay();
                }
                e.Handled = true;
            }
            else
            {
                barcodeBuffer += e.KeyChar;
                UpdateCurrentInputDisplay();
                e.Handled = true;
            }
        }

        // Обновляет отображение текущего ввода
        private void UpdateCurrentInputDisplay()
        {
            if (string.IsNullOrEmpty(barcodeBuffer))
                lblCurrentInput.Text = "Вводится: ";
            else
                lblCurrentInput.Text = "Вводится: " + barcodeBuffer;
        }

        private void ProcessBarcode(string barcode)
        {
            lblLastScan.Text = "Последний скан: " + barcode + " в " + DateTime.Now.ToString("HH:mm:ss.fff");

            if (currentState == AppState.Idle)
            {
                currentLocation = barcode;
                currentState = AppState.Collecting;
                items.Clear();
                UpdateItemsList();

                lblStatus.Text = "ИДЁТ КОМПЛЕКТОВАНИЕ";
                lblLocation.Text = "Грузоместо: " + currentLocation;
                lblLocation.ForeColor = Color.Lime;

                db.StartSession(currentLocation, DateTime.Now);
            }
            else if (currentState == AppState.Collecting)
            {
                if (barcode == currentLocation)
                {
                    db.EndSession(currentLocation, DateTime.Now);
                    currentState = AppState.Idle;
                    lblStatus.Text = "СЕССИЯ ЗАВЕРШЕНА. Ожидание нового грузоместа";
                    lblLocation.Text = "";
                    lblLocation.ForeColor = Color.Cyan;
                }
                else
                {
                    DateTime now = DateTime.Now;
                    db.AddScan(currentLocation, barcode, now);

                    ItemInfo info;
                    if (items.TryGetValue(barcode, out info))
                    {
                        info.Count++;
                        info.LastScan = now;
                        items[barcode] = info;
                    }
                    else
                    {
                        items[barcode] = new ItemInfo { Count = 1, FirstScan = now, LastScan = now };
                    }
                    UpdateItemsList();
                }
            }
        }

        private void UpdateItemsList()
        {
            lstItems.Items.Clear();
            foreach (var kv in items)
            {
                string line = string.Format("{0,-20} | кол-во: {1,3} | первый скан: {2:HH:mm:ss} | последний: {3:HH:mm:ss}",
                    kv.Key, kv.Value.Count, kv.Value.FirstScan, kv.Value.LastScan);
                lstItems.Items.Add(line);
            }
            if (lstItems.Items.Count > 0)
                lstItems.TopIndex = lstItems.Items.Count - 1;
        }

        private void BtnSearch_Click(object sender, EventArgs e)
        {
            string location = txtSearchLocation.Text.Trim();
            string sku = txtSearchSku.Text.Trim();
            if (string.IsNullOrEmpty(location) || string.IsNullOrEmpty(sku))
            {
                lblSearchResult.Text = "Ошибка: заполните оба поля";
                return;
            }

            DateTime? scanTime = db.FindScanTime(location, sku);
            if (scanTime.HasValue)
                lblSearchResult.Text = "Время сканирования: " + scanTime.Value.ToString("yyyy-MM-dd HH:mm:ss.fff");
            else
                lblSearchResult.Text = "Не найдено";
        }

        private struct ItemInfo
        {
            public int Count;
            public DateTime FirstScan;
            public DateTime LastScan;
        }
    }
}