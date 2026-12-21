using System.Collections.Immutable;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Cashier.Core;
using Manager.Core;

namespace Manager.WinForms;

public sealed class ProductManagementPanel : UserControl
{
    private readonly ManagerController _controller;
    private readonly ComboBox _cbFilterCategory;
    private readonly TextBox _txtFilterName;
    private readonly ComboBox _cbFilterStatus;
    private readonly DataGridView _grid;

    // Edit fields
    private readonly TextBox _txtId;
    private readonly TextBox _txtName;
    private readonly ComboBox _cbCategory;
    private readonly NumericUpDown _numPrice;
    private readonly CheckBox _chkAvailable;
    private readonly Button _btnNew;
    private readonly Button _btnSave;
    private readonly Button _btnDelete;
    private readonly Button _btnCancel;
    private readonly Button _btnChooseImage;
    private readonly Button _btnRemoveImage;
    private readonly Label _lblImageStatus;
    private readonly PictureBox _picImagePreview;

    private ImmutableArray<MenuItem> _allProducts = [];
    private MenuItem? _selectedItem;
    private bool _isCreatingNew;
    private string? _selectedImageData;
    private string? _selectedImagePath;
    private bool _imageIsPending;
    private bool _isUpdatingFilterControls;

    // Tạo màn hình lọc, xem và cập nhật sản phẩm.
    public ProductManagementPanel(ManagerController controller)
    {
        _controller = controller;
        Dock = DockStyle.Fill;
        Font = new Font("Segoe UI", 9.5f);
        BackColor = ManagerUi.Background;

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12)
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));  // Filter bar
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Data grid
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 180)); // Edit panel

        // 1. Filter bar
        var filterPanel = ManagerUi.CardPanel(new Padding(12, 8, 12, 8));
        filterPanel.Dock = DockStyle.Fill;
        var filterLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };

        var lblCat = ManagerUi.Label("Danh mục:", 9.5f, true);
        lblCat.Margin = new Padding(3, 8, 3, 4);
        filterLayout.Controls.Add(lblCat);
        _cbFilterCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150, Margin = new Padding(3, 4, 12, 4) };
        _cbFilterCategory.SelectedIndexChanged += (s, e) => { if (!_isUpdatingFilterControls) ApplyFilter(); };
        filterLayout.Controls.Add(_cbFilterCategory);

        var lblName = ManagerUi.Label("Tên sản phẩm:", 9.5f, true);
        lblName.Margin = new Padding(3, 8, 3, 4);
        filterLayout.Controls.Add(lblName);
        _txtFilterName = new TextBox { Width = 180, Margin = new Padding(3, 4, 12, 4) };
        _txtFilterName.TextChanged += (s, e) => { if (!_isUpdatingFilterControls) ApplyFilter(); };
        filterLayout.Controls.Add(_txtFilterName);

        var lblStatus = ManagerUi.Label("Trạng thái:", 9.5f, true);
        lblStatus.Margin = new Padding(3, 8, 3, 4);
        filterLayout.Controls.Add(lblStatus);
        _cbFilterStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, Margin = new Padding(3, 4, 12, 4) };
        _cbFilterStatus.Items.AddRange(["Tất cả", "Đang bán", "Ngừng bán"]);
        _cbFilterStatus.SelectedIndex = 0;
        _cbFilterStatus.SelectedIndexChanged += (s, e) => { if (!_isUpdatingFilterControls) ApplyFilter(); };
        filterLayout.Controls.Add(_cbFilterStatus);

        filterPanel.Controls.Add(filterLayout);

        // 2. Data Grid
        _grid = ManagerUi.CreateDataGrid();
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Mã món", DataPropertyName = "Id", Width = 120 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sản phẩm", DataPropertyName = "Name", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Danh mục", DataPropertyName = "Category", Width = 140 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Giá bán", DataPropertyName = "PriceDisplay", Width = 130 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Trạng thái", DataPropertyName = "StatusDisplay", Width = 130 });
        _grid.SelectionChanged += (s, e) => OnSelectionChanged();

        // 3. Edit panel
        var editPanel = ManagerUi.CardPanel();
        editPanel.Dock = DockStyle.Fill;
        var editLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 3
        };
        editLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        editLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        editLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        editLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        editLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        editLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        editLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

        _txtId = new TextBox { Dock = DockStyle.Fill, ReadOnly = true };
        _txtName = new TextBox { Dock = DockStyle.Fill };
        _cbCategory = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
        _numPrice = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = 0,
            Maximum = 100000000,
            Increment = 5000,
            ThousandsSeparator = true
        };
        _chkAvailable = new CheckBox { Text = "Đang kinh doanh (cho phép bán tại quầy)", AutoSize = true, Checked = true };

        editLayout.Controls.Add(ManagerUi.Label("Mã món:", 9.5f, true), 0, 0);
        editLayout.Controls.Add(_txtId, 1, 0);
        editLayout.Controls.Add(ManagerUi.Label("Tên món:", 9.5f, true), 2, 0);
        editLayout.Controls.Add(_txtName, 3, 0);

        editLayout.Controls.Add(ManagerUi.Label("Danh mục:", 9.5f, true), 0, 1);
        editLayout.Controls.Add(_cbCategory, 1, 1);
        editLayout.Controls.Add(ManagerUi.Label("Giá bán (đ):", 9.5f, true), 2, 1);
        editLayout.Controls.Add(_numPrice, 3, 1);

        var actionsPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        actionsPanel.Controls.Add(_chkAvailable);

        _btnNew = ManagerUi.Button("Thêm mới");
        _btnNew.Click += (s, e) => PrepareNew();
        actionsPanel.Controls.Add(_btnNew);

        _btnSave = ManagerUi.Button("Lưu", primary: true);
        _btnSave.Click += async (s, e) => await SaveItemAsync();
        actionsPanel.Controls.Add(_btnSave);

        _btnDelete = ManagerUi.Button("Xóa", isDanger: true);
        _btnDelete.Click += async (s, e) => await DeleteItemAsync();
        actionsPanel.Controls.Add(_btnDelete);

        _btnCancel = ManagerUi.Button("Hủy chỉnh sửa");
        _btnCancel.Click += (s, e) => CancelEdit();
        actionsPanel.Controls.Add(_btnCancel);

        _btnChooseImage = ManagerUi.Button("Chọn ảnh...");
        _btnChooseImage.Click += (s, e) => ChooseProductImage();
        actionsPanel.Controls.Add(_btnChooseImage);
        _btnRemoveImage = ManagerUi.Button("Bỏ ảnh");
        _btnRemoveImage.Click += (s, e) => ClearSelectedImage();
        actionsPanel.Controls.Add(_btnRemoveImage);
        _picImagePreview = new PictureBox
        {
            Width = 72,
            Height = 48,
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White,
            Margin = new Padding(6, 3, 2, 3)
        };
        actionsPanel.Controls.Add(_picImagePreview);
        _lblImageStatus = ManagerUi.Label("Chưa chọn ảnh", 9, color: ManagerUi.Muted);
        actionsPanel.Controls.Add(_lblImageStatus);

        editLayout.Controls.Add(actionsPanel, 0, 2);
        editLayout.SetColumnSpan(actionsPanel, 4);

        editPanel.Controls.Add(editLayout);

        mainLayout.Controls.Add(filterPanel, 0, 0);
        mainLayout.Controls.Add(_grid, 0, 1);
        mainLayout.Controls.Add(editPanel, 0, 2);

        Controls.Add(mainLayout);
    }

    // Nạp lại dữ liệu của tab và cập nhật nội dung hiển thị.
    public async Task RefreshDataAsync(string? targetId = null)
    {
        try
        {
            _allProducts = await _controller.GetMenuAsync();
            PopulateCategories();
            ApplyFilter(targetId ?? _selectedItem?.Id);
        }
        catch (Exception ex)
        {
            ManagerUi.Error(this, ex);
        }
    }

    // Nạp các danh mục từ dữ liệu món vào bộ lọc sản phẩm.
    private void PopulateCategories()
    {
        _isUpdatingFilterControls = true;
        try
        {
            var cats = _allProducts.Select(x => x.Category).Distinct().OrderBy(x => x).ToList();
            var selected = _cbFilterCategory.SelectedItem?.ToString();

            _cbFilterCategory.Items.Clear();
            _cbFilterCategory.Items.Add("Tất cả danh mục");
            foreach (var c in cats) _cbFilterCategory.Items.Add(c);

            if (!string.IsNullOrEmpty(selected) && _cbFilterCategory.Items.Contains(selected))
                _cbFilterCategory.SelectedItem = selected;
            else
                _cbFilterCategory.SelectedIndex = 0;

            var currentEditCat = _cbCategory.Text;
            _cbCategory.Items.Clear();
            foreach (var c in cats) _cbCategory.Items.Add(c);
            _cbCategory.Text = currentEditCat;
        }
        finally
        {
            _isUpdatingFilterControls = false;
        }
    }

    // Lọc danh sách món theo danh mục, tên và trạng thái rồi cập nhật bảng.
    private void ApplyFilter(string? targetId = null)
    {
        var filtered = _allProducts.AsEnumerable();

        if (_cbFilterCategory.SelectedIndex > 0)
        {
            var cat = _cbFilterCategory.SelectedItem?.ToString();
            filtered = filtered.Where(x => x.Category.Equals(cat, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(_txtFilterName.Text))
        {
            var kw = _txtFilterName.Text.Trim();
            filtered = filtered.Where(x => x.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                                           x.Id.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        if (_cbFilterStatus.SelectedIndex == 1)
            filtered = filtered.Where(x => x.Available);
        else if (_cbFilterStatus.SelectedIndex == 2)
            filtered = filtered.Where(x => !x.Available);

        var rows = filtered.Select(x => new
        {
            x.Id,
            x.Name,
            x.Category,
            PriceDisplay = ManagerUi.FormatVnd(x.BasePrice),
            StatusDisplay = x.Available ? "Đang bán" : "Ngừng bán",
            Source = x
        }).ToList();

        _grid.DataSource = rows;
        if (rows.Count > 0)
        {
            int targetIndex = 0;
            if (!string.IsNullOrEmpty(targetId))
            {
                var foundIndex = rows.FindIndex(r => r.Id.Equals(targetId, StringComparison.OrdinalIgnoreCase));
                if (foundIndex >= 0)
                {
                    targetIndex = foundIndex;
                }
            }

            _grid.ClearSelection();
            if (targetIndex >= 0 && targetIndex < _grid.Rows.Count)
            {
                _grid.Rows[targetIndex].Selected = true;
                _grid.CurrentCell = _grid.Rows[targetIndex].Cells[0];
                if (targetIndex < _grid.RowCount)
                {
                    _grid.FirstDisplayedScrollingRowIndex = Math.Max(0, targetIndex - 2);
                }
            }
            OnSelectionChanged();
        }
        else
        {
            ClearEditFields();
        }
    }

    // Đưa thông tin của dòng được chọn vào vùng chi tiết.
    private void OnSelectionChanged()
    {
        if (_grid.CurrentRow?.DataBoundItem != null)
        {
            dynamic item = _grid.CurrentRow.DataBoundItem;
            _selectedItem = (MenuItem)item.Source;
            _isCreatingNew = false;
            _txtId.Text = _selectedItem.Id;
            _txtId.ReadOnly = true;
            _txtName.Text = _selectedItem.Name;
            _cbCategory.Text = _selectedItem.Category;
            _numPrice.Value = _selectedItem.BasePrice;
            _chkAvailable.Checked = _selectedItem.Available;
            _selectedImageData = _selectedItem.ImageData;
            _selectedImagePath = !string.IsNullOrWhiteSpace(_selectedItem.ImagePath)
                ? _selectedItem.ImagePath
                : GetDefaultImagePath(_selectedItem.Id);
            _imageIsPending = false;
            UpdateImagePreview();
            UpdateImageStatus();
            _btnDelete.Enabled = true;
        }
    }

    // Đặt biểu mẫu về trạng thái nhập bản ghi mới.
    private void PrepareNew()
    {
        _isCreatingNew = true;
        _selectedItem = null;
        _grid.ClearSelection();
        _txtId.ReadOnly = true;
        _txtId.Text = ManagerRules.NextMenuItemId(_allProducts);
        _txtName.Text = "";
        _numPrice.Value = 30000;
        _chkAvailable.Checked = true;
        _selectedImageData = null;
        _selectedImagePath = null;
        _imageIsPending = false;
        UpdateImagePreview();
        UpdateImageStatus();
        _btnDelete.Enabled = false;
        _txtName.Focus();
    }

    // Hủy dữ liệu đang nhập và nạp lại bản ghi đã chọn nếu có.
    private void CancelEdit()
    {
        if (_grid.CurrentRow != null)
            OnSelectionChanged();
        else
            ClearEditFields();
    }

    // Xóa dữ liệu trên biểu mẫu và đặt lại trạng thái chỉnh sửa.
    private void ClearEditFields()
    {
        _selectedItem = null;
        _txtId.Text = "";
        _txtName.Text = "";
        _cbCategory.Text = "";
        _numPrice.Value = 0;
        _chkAvailable.Checked = true;
        _selectedImageData = null;
        _selectedImagePath = null;
        _imageIsPending = false;
        UpdateImagePreview();
        UpdateImageStatus();
        _btnDelete.Enabled = false;
    }

    // Đọc thông tin món và ảnh từ biểu mẫu rồi gửi yêu cầu lưu sản phẩm.
    private async Task SaveItemAsync()
    {
        try
        {
            var id = _txtId.Text.Trim();
            var name = _txtName.Text.Trim();
            var category = _cbCategory.Text.Trim();
            var price = _numPrice.Value;
            var available = _chkAvailable.Checked;

            var groups = _selectedItem?.OptionGroups ?? [];

            var imagePath = _selectedImagePath ?? GetDefaultImagePath(id);

            var item = new MenuItem(id, name, category, price, available, groups)
            {
                ImagePath = imagePath,
                ImageData = _selectedImageData
            };
            await _controller.SaveMenuItemAsync(item, _isCreatingNew);

            ManagerUi.Info(this, $"Đã lưu sản phẩm '{name}' thành công!");
            var savedId = id;
            await RefreshDataAsync(savedId);
        }
        catch (Exception ex)
        {
            ManagerUi.Error(this, ex);
        }
    }

    // Cho phép chọn tệp ảnh và mở hộp thoại căn vùng cắt.
    private void ChooseProductImage()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Chọn ảnh sản phẩm",
            Filter = "Ảnh PNG hoặc JPEG|*.png;*.jpg;*.jpeg|Tất cả tệp|*.*",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            // Tự động mở màn hình cắt ảnh ngay sau khi chọn tệp ảnh
            using var cropForm = new ImageCropForm(dialog.FileName);
            if (cropForm.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(cropForm.CroppedBase64))
            {
                return; // Người dùng đã hủy màn hình cắt ảnh
            }

            _selectedImageData = cropForm.CroppedBase64;
            _selectedImagePath = _selectedImagePath ?? GetDefaultImagePath(_txtId.Text);
            _imageIsPending = true;
            UpdateImagePreview();
            UpdateImageStatus($"{Path.GetFileName(dialog.FileName)} (đã cắt, chưa lưu)");
        }
        catch (Exception ex)
        {
            ManagerUi.Error(this, ex, "Không thể dùng ảnh này");
        }
    }

    // Gỡ ảnh của món khỏi biểu mẫu đang chỉnh.
    private void ClearSelectedImage()
    {
        _imageIsPending = true;
        _selectedImageData = null;
        _selectedImagePath = GetDefaultImagePath(_txtId.Text);
        UpdateImagePreview();
        UpdateImageStatus();
    }

    // Hiển thị tên ảnh hoặc trạng thái thay đổi ảnh đang chờ lưu.
    private void UpdateImageStatus(string? fileName = null)
    {
        if (_lblImageStatus is null) return;
        if (!string.IsNullOrWhiteSpace(fileName))
        {
            _lblImageStatus.ForeColor = Color.FromArgb(200, 100, 0);
            _lblImageStatus.Text = fileName;
            return;
        }

        if (_imageIsPending)
        {
            _lblImageStatus.ForeColor = Color.FromArgb(200, 100, 0);
            if (!string.IsNullOrEmpty(_selectedImageData))
                _lblImageStatus.Text = "Ảnh mới (chưa lưu)";
            else if (!string.IsNullOrEmpty(_selectedImagePath))
                _lblImageStatus.Text = "Đã bỏ ảnh database, khôi phục ảnh mẫu (chưa lưu)";
            else
                _lblImageStatus.Text = "Đã bỏ ảnh (chưa lưu)";
        }
        else
        {
            if (!string.IsNullOrEmpty(_selectedImageData))
            {
                _lblImageStatus.ForeColor = Color.FromArgb(0, 128, 64);
                _lblImageStatus.Text = "Ảnh đã lưu trong database";
            }
            else if (!string.IsNullOrEmpty(_selectedImagePath))
            {
                _lblImageStatus.ForeColor = Color.FromArgb(0, 128, 64);
                _lblImageStatus.Text = "Ảnh đã lưu (Data/Images)";
            }
            else
            {
                _lblImageStatus.ForeColor = ManagerUi.Muted;
                _lblImageStatus.Text = "Chưa có ảnh";
            }
        }
    }

    // Làm mới ảnh xem trước của món đang chọn.
    private void UpdateImagePreview()
    {
        Image? preview = null;
        try
        {
            if (!string.IsNullOrWhiteSpace(_selectedImageData))
            {
                var bytes = Convert.FromBase64String(_selectedImageData);
                if (bytes.Length is > 0 and <= 8 * 1024 * 1024)
                {
                    using var stream = new MemoryStream(bytes, writable: false);
                    using var source = Image.FromStream(stream, false, true);
                    preview = new Bitmap(source);
                }
            }
            else if (!string.IsNullOrWhiteSpace(_selectedImagePath))
            {
                var fullPath = ResolveImageFullPath(_selectedImagePath);
                if (fullPath != null && File.Exists(fullPath))
                {
                    using var stream = new MemoryStream(File.ReadAllBytes(fullPath));
                    using var source = Image.FromStream(stream, false, true);
                    preview = new Bitmap(source);
                }
            }
        }
        catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException or
            ArgumentException or ExternalException or OutOfMemoryException)
        {
            preview?.Dispose();
        }

        var oldPreview = _picImagePreview.Image;
        _picImagePreview.Image = preview;
        oldPreview?.Dispose();
    }

    // Xác định đường dẫn đầy đủ của ảnh dùng trong bản xem trước.
    private static string? ResolveImageFullPath(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return null;
        var relative = relativePath.Replace('\\', '/');
        var parts = relative.Split('/');
        var fileName = parts[^1];
        if (string.IsNullOrWhiteSpace(fileName)) return null;

        // 1. Project source directory Cashier.WinForms/Data/Images (Source of Truth)
        try
        {
            var pathSource = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Cashier.WinForms", "Data", "Images", fileName));
            if (File.Exists(pathSource)) return pathSource;
        }
        catch { }

        // 2. Output directory Data/Images
        var pathBin = Path.Combine(AppContext.BaseDirectory, "Data", "Images", fileName);
        if (File.Exists(pathBin)) return pathBin;

        // 3. Fallback: AppContext.BaseDirectory/Images
        var pathApp = Path.Combine(AppContext.BaseDirectory, "Images", fileName);
        if (File.Exists(pathApp)) return pathApp;

        return null;
    }

    // Tìm đường dẫn ảnh mặc định theo mã món.
    private static string? GetDefaultImagePath(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        var cleanId = id.Trim().ToLowerInvariant();
        var extensions = new[] { ".png", ".jpg", ".jpeg" };
        foreach (var ext in extensions)
        {
            var fileName = $"{cleanId}{ext}";
            var relPath = $"Images/{fileName}";
            if (ResolveImageFullPath(relPath) != null)
            {
                return relPath;
            }
        }
        return null;
    }

    // Target aspect ratio for product cards (matches ProductImageLoader thumbnail 156×104, 3:2).
    private const double CardAspectRatio = 156d / 104d; // 1.5

    // Mã hóa ảnh đã chọn để lưu cùng dữ liệu sản phẩm.
    private static string EncodeProductImage(string path)
    {
        const int maxInputBytes = 20 * 1024 * 1024;
        const int maxStoredBytes = 2 * 1024 * 1024;
        var file = new FileInfo(path);
        if (file.Length <= 0 || file.Length > maxInputBytes)
            throw new BusinessException("Ảnh phải có dung lượng dưới 20 MB.");

        using var source = Image.FromFile(path, useEmbeddedColorManagement: false);
        if (source.Width <= 0 || source.Height <= 0 || (long)source.Width * source.Height > 30_000_000)
            throw new BusinessException("Kích thước ảnh quá lớn, vui lòng chọn ảnh nhỏ hơn.");

        // Crop the source image to the card's aspect ratio (center crop) so the
        // stored image already has balanced proportions for the product card.
        int cropW, cropH;
        if ((double)source.Width / source.Height > CardAspectRatio)
        {
            // Source is wider than target ratio → crop width
            cropH = source.Height;
            cropW = Math.Max(1, (int)Math.Round(source.Height * CardAspectRatio));
        }
        else
        {
            // Source is taller than target ratio → crop height
            cropW = source.Width;
            cropH = Math.Max(1, (int)Math.Round(source.Width / CardAspectRatio));
        }
        var cropX = (source.Width - cropW) / 2;
        var cropY = (source.Height - cropH) / 2;
        var cropRect = new Rectangle(cropX, cropY, cropW, cropH);

        var scale = Math.Min(1d, 900d / Math.Max(cropW, cropH));
        var width = Math.Max(1, (int)Math.Round(cropW * scale));
        var height = Math.Max(1, (int)Math.Round(cropH * scale));
        using var bitmap = new Bitmap(width, height);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.White);
            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(source, new Rectangle(0, 0, width, height), cropRect, GraphicsUnit.Pixel);
        }

        using var stream = new MemoryStream();
        var jpeg = ImageCodecInfo.GetImageEncoders().First(codec => codec.MimeType == "image/jpeg");
        using var parameters = new EncoderParameters(1);
        parameters.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 82L);
        bitmap.Save(stream, jpeg, parameters);
        if (stream.Length > maxStoredBytes)
            throw new BusinessException("Ảnh sau khi nén vẫn vượt quá 2 MB. Hãy chọn ảnh khác.");
        return Convert.ToBase64String(stream.ToArray());
    }

    // Xác nhận xóa món rồi gửi yêu cầu xóa theo mã.
    private async Task DeleteItemAsync()
    {
        if (_selectedItem == null) return;
        var confirm = MessageBox.Show(this,
            $"Bạn có chắc chắn muốn xóa sản phẩm '{_selectedItem.Name}' không?",
            "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (confirm == DialogResult.Yes)
        {
            try
            {
                await _controller.DeleteMenuItemAsync(_selectedItem.Id);
                ManagerUi.Info(this, "Đã xóa sản phẩm thành công!");
                await RefreshDataAsync();
            }
            catch (Exception ex)
            {
                ManagerUi.Error(this, ex);
            }
        }
    }
}

