using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Manager.Core;

namespace Manager.WinForms;

/// <summary>
/// Modal dialog for interactive cropping with drag-and-drop corner handles,
/// keeping natural proportions (never squished / distorted).
/// </summary>
public sealed class ImageCropForm : Form
{
    // High-resolution preview size matching 3:2 card ratio (270 × 180 px)
    private const int PreviewWidth = 270;
    private const int PreviewHeight = 180;

    private readonly Bitmap _sourceBitmap;
    private readonly string _imageFileName;
    private readonly CropCanvasControl _canvas;
    private readonly TrackBar _sliderZoom;
    private readonly PictureBox _picPreview;
    private readonly Label _lblInfo;
    private readonly Label _lblZoomValue;

    public string? CroppedBase64 { get; private set; }

    // Tạo hộp thoại căn vùng cắt ảnh và xem trước kết quả.
    public ImageCropForm(string filePath)
    {
        _imageFileName = Path.GetFileName(filePath);
        var bytes = File.ReadAllBytes(filePath);
        using var tempStream = new MemoryStream(bytes);
        using var loaded = Image.FromStream(tempStream, false, true);
        _sourceBitmap = new Bitmap(loaded);

        Text = $"Chỉnh sửa khung ảnh sản phẩm: {_imageFileName}";
        Font = new Font("Segoe UI", 9.5f);
        BackColor = ManagerUi.Background;
        ForeColor = ManagerUi.Ink;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(980, 650);
        Size = new Size(1100, 730);
        DoubleBuffered = true;

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(14)
        };
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); // Canvas
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 350)); // Right Panel
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // ----------------- LEFT: Canvas + Controls -----------------
        var leftCard = ManagerUi.CardPanel(new Padding(10));
        leftCard.Dock = DockStyle.Fill;

        var leftLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

        _canvas = new CropCanvasControl(_sourceBitmap)
        {
            Dock = DockStyle.Fill
        };
        _canvas.CropRegionChanged += OnCropChanged;

        var zoomLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(4, 8, 4, 4)
        };

        var lblZoom = ManagerUi.Label("Thu phóng:", 9.5f, bold: true);
        lblZoom.Margin = new Padding(2, 8, 4, 2);
        zoomLayout.Controls.Add(lblZoom);

        _lblZoomValue = ManagerUi.Label("100%", 9f, color: ManagerUi.Muted);
        _lblZoomValue.Width = 45;
        _lblZoomValue.Margin = new Padding(0, 8, 6, 2);

        _sliderZoom = new TrackBar
        {
            Minimum = 15,
            Maximum = 100,
            Value = 100,
            TickFrequency = 10,
            Width = 260,
            Margin = new Padding(2, 4, 4, 2)
        };
        _sliderZoom.ValueChanged += (s, e) =>
        {
            if (_lblZoomValue != null) _lblZoomValue.Text = $"{_sliderZoom.Value}%";
            _canvas.SetCropScale(_sliderZoom.Value / 100f);
        };
        zoomLayout.Controls.Add(_sliderZoom);
        zoomLayout.Controls.Add(_lblZoomValue);

        var btnCenter = ManagerUi.Button("Căn giữa", height: 32);
        btnCenter.Click += (s, e) => _canvas.ResetCenter();
        zoomLayout.Controls.Add(btnCenter);

        leftLayout.Controls.Add(_canvas, 0, 0);
        leftLayout.Controls.Add(zoomLayout, 0, 1);
        leftCard.Controls.Add(leftLayout);

        // ----------------- RIGHT: Large Preview + Balanced Actions -----------------
        var rightCard = ManagerUi.CardPanel(new Padding(18, 20, 18, 20));
        rightCard.Dock = DockStyle.Fill;

        var rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5
        };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));  // Title Preview
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, PreviewHeight + 16)); // Large Preview Box
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));  // Dimensions Info
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Flexible space
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 105)); // Action Buttons panel

        // 1. Preview Title
        var lblPreviewTitle = ManagerUi.Label("Xem trước trên thẻ món POS:", 10.5f, bold: true);
        lblPreviewTitle.Dock = DockStyle.Fill;
        lblPreviewTitle.TextAlign = ContentAlignment.MiddleLeft;

        // 2. Large Preview Box (Centered, 270 × 180 px)
        var previewCenterPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0)
        };
        var previewOuter = new Panel
        {
            Size = new Size(PreviewWidth + 8, PreviewHeight + 8),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = ManagerUi.Background,
            Location = new Point((314 - (PreviewWidth + 8)) / 2, 4) // Center horizontally in right panel
        };
        _picPreview = new PictureBox
        {
            Size = new Size(PreviewWidth, PreviewHeight),
            Location = new Point(3, 3),
            SizeMode = PictureBoxSizeMode.Normal,
            BackColor = Color.White
        };
        previewOuter.Controls.Add(_picPreview);
        previewCenterPanel.Controls.Add(previewOuter);

        // 3. Dimensions info
        _lblInfo = ManagerUi.Label("", 9.5f, bold: true, color: ManagerUi.Ink);
        _lblInfo.Dock = DockStyle.Fill;
        _lblInfo.TextAlign = ContentAlignment.MiddleCenter;

        // 4. Action Buttons (Well-spaced and balanced, never overlapping)
        var buttonPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0)
        };
        buttonPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        buttonPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        var btnConfirm = ManagerUi.Button("✓ Áp dụng ảnh này", primary: true, height: 42);
        btnConfirm.Dock = DockStyle.Fill;
        btnConfirm.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        btnConfirm.Click += (s, e) => ApplyCrop();

        var btnCancel = ManagerUi.Button("Hủy bỏ", height: 38);
        btnCancel.Dock = DockStyle.Fill;
        btnCancel.Font = new Font("Segoe UI", 9.5f);
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        buttonPanel.Controls.Add(btnConfirm, 0, 0);
        buttonPanel.Controls.Add(btnCancel, 0, 1);

        rightLayout.Controls.Add(lblPreviewTitle, 0, 0);
        rightLayout.Controls.Add(previewCenterPanel, 0, 1);
        rightLayout.Controls.Add(_lblInfo, 0, 2);
        rightLayout.Controls.Add(new Panel { Dock = DockStyle.Fill }, 0, 3); // Spacer
        rightLayout.Controls.Add(buttonPanel, 0, 4);

        rightCard.Controls.Add(rightLayout);

        mainLayout.Controls.Add(leftCard, 0, 0);
        mainLayout.Controls.Add(rightCard, 1, 0);
        Controls.Add(mainLayout);

        Shown += (s, e) =>
        {
            _canvas.InitializeCrop();
            UpdatePreview();
        };
    }

    // Cập nhật giao diện khi người dùng thay đổi vùng cắt.
    private void OnCropChanged(object? sender, EventArgs e)
    {
        UpdatePreview();
    }

    // Vẽ bản xem trước theo vùng cắt hiện tại.
    private void UpdatePreview()
    {
        var cropRect = _canvas.GetCropOnImage();
        if (cropRect.Width <= 0 || cropRect.Height <= 0) return;

        var bmp = new Bitmap(PreviewWidth, PreviewHeight);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            // Preserve natural aspect ratio without stretching/squishing
            var ratio = Math.Min((float)PreviewWidth / cropRect.Width, (float)PreviewHeight / cropRect.Height);
            var drawW = Math.Max(1, (int)Math.Round(cropRect.Width * ratio));
            var drawH = Math.Max(1, (int)Math.Round(cropRect.Height * ratio));
            var drawX = (PreviewWidth - drawW) / 2;
            var drawY = (PreviewHeight - drawH) / 2;

            g.DrawImage(_sourceBitmap,
                new Rectangle(drawX, drawY, drawW, drawH),
                cropRect,
                GraphicsUnit.Pixel);
        }

        _lblInfo.Text = $"Kích thước chọn: {cropRect.Width} × {cropRect.Height} px";

        var old = _picPreview.Image;
        _picPreview.Image = bmp;
        old?.Dispose();
    }

    // Tạo ảnh kết quả từ vùng đang chọn và xác nhận đóng hộp thoại.
    private void ApplyCrop()
    {
        try
        {
            var cropRect = _canvas.GetCropOnImage();
            if (cropRect.Width <= 0 || cropRect.Height <= 0)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            var maxOutputDim = 900d;
            var scale = Math.Min(1d, maxOutputDim / Math.Max(cropRect.Width, cropRect.Height));
            var width = Math.Max(1, (int)Math.Round(cropRect.Width * scale));
            var height = Math.Max(1, (int)Math.Round(cropRect.Height * scale));

            using var croppedBitmap = new Bitmap(width, height);
            using (var g = Graphics.FromImage(croppedBitmap))
            {
                g.Clear(Color.White);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(_sourceBitmap, new Rectangle(0, 0, width, height), cropRect, GraphicsUnit.Pixel);
            }

            using var stream = new MemoryStream();
            var jpeg = ImageCodecInfo.GetImageEncoders().First(codec => codec.MimeType == "image/jpeg");
            using var parameters = new EncoderParameters(1);
            parameters.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 88L);
            croppedBitmap.Save(stream, jpeg, parameters);

            CroppedBase64 = Convert.ToBase64String(stream.ToArray());
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            ManagerUi.Error(this, ex, "Lỗi khi xử lý lưu ảnh");
        }
    }

    // Giải phóng ảnh và tài nguyên dùng trong hộp thoại cắt ảnh.
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _picPreview.Image?.Dispose();
            _sourceBitmap.Dispose();
        }
        base.Dispose(disposing);
    }

    private enum DragHandle
    {
        None,
        Move,
        TopLeft,
        TopRight,
        BottomLeft,
        BottomRight,
        Top,
        Bottom,
        Left,
        Right
    }

    /// <summary>
    /// Interactive drawing surface for the image crop box supporting drag-and-drop corner/edge handles.
    /// </summary>
    private sealed class CropCanvasControl : Control
    {
        private readonly Bitmap _image;

        private RectangleF _cropOnImage;
        private float _initW;
        private float _initH;

        private DragHandle _activeHandle = DragHandle.None;
        private PointF _dragStartMouse;
        private RectangleF _dragStartCrop;

        public event EventHandler? CropRegionChanged;

        // Khởi tạo vùng tương tác dùng để xem ảnh và kéo khung cắt.
        public CropCanvasControl(Bitmap image)
        {
            _image = image;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(28, 28, 28);
            Cursor = Cursors.Default;
        }

        // Thiết lập khung cắt ban đầu cho ảnh.
        public void InitializeCrop()
        {
            if (_image.Width <= 0 || _image.Height <= 0) return;

            // Default to 88% of image, centered
            _initW = _image.Width * 0.88f;
            _initH = _image.Height * 0.88f;

            ResetCenter();
        }

        // Đưa vùng cắt về giữa ảnh.
        public void ResetCenter()
        {
            var w = _cropOnImage.Width > 0 ? _cropOnImage.Width : _initW;
            var h = _cropOnImage.Height > 0 ? _cropOnImage.Height : _initH;
            _cropOnImage = new RectangleF(
                (_image.Width - w) / 2f,
                (_image.Height - h) / 2f,
                w,
                h);
            Invalidate();
            CropRegionChanged?.Invoke(this, EventArgs.Empty);
        }

        // Thay đổi kích thước vùng cắt theo tỷ lệ đã chọn.
        public void SetCropScale(float scale)
        {
            scale = Math.Clamp(scale, 0.15f, 1.0f);
            var newW = _image.Width * scale;
            var newH = _image.Height * scale;

            var centerX = _cropOnImage.X + _cropOnImage.Width / 2f;
            var centerY = _cropOnImage.Y + _cropOnImage.Height / 2f;

            var newX = centerX - newW / 2f;
            var newY = centerY - newH / 2f;

            newX = Math.Clamp(newX, 0, _image.Width - newW);
            newY = Math.Clamp(newY, 0, _image.Height - newH);

            _cropOnImage = new RectangleF(newX, newY, newW, newH);
            Invalidate();
            CropRegionChanged?.Invoke(this, EventArgs.Empty);
        }

        // Lấy vùng cắt theo tọa độ ảnh gốc.
        public Rectangle GetCropOnImage()
        {
            return new Rectangle(
                (int)Math.Round(_cropOnImage.X),
                (int)Math.Round(_cropOnImage.Y),
                (int)Math.Round(_cropOnImage.Width),
                (int)Math.Round(_cropOnImage.Height));
        }

        // Tính tỷ lệ và vị trí hiển thị ảnh trong vùng vẽ.
        private (RectangleF imgRect, float scale) GetImageDisplayMetrics()
        {
            if (Width <= 0 || Height <= 0 || _image.Width <= 0 || _image.Height <= 0)
                return (RectangleF.Empty, 1f);

            var pad = 24f;
            var availW = Math.Max(1f, Width - pad * 2);
            var availH = Math.Max(1f, Height - pad * 2);

            var scale = Math.Min(availW / _image.Width, availH / _image.Height);
            var dispW = _image.Width * scale;
            var dispH = _image.Height * scale;
            var dispX = (Width - dispW) / 2f;
            var dispY = (Height - dispH) / 2f;

            return (new RectangleF(dispX, dispY, dispW, dispH), scale);
        }

        // Chuyển vùng cắt sang tọa độ hiển thị để vẽ và nhận thao tác chuột.
        private RectangleF GetCropDisplayRect(RectangleF imgRect, float scale)
        {
            return new RectangleF(
                imgRect.X + _cropOnImage.X * scale,
                imgRect.Y + _cropOnImage.Y * scale,
                _cropOnImage.Width * scale,
                _cropOnImage.Height * scale);
        }

        // Xác định con trỏ đang ở trên vùng cắt hay tay nắm để thay đổi kích thước.
        private static DragHandle HitTest(PointF p, RectangleF cropDisp)
        {
            const float handleRadius = 16f;

            // 4 corners
            if (Distance(p, new PointF(cropDisp.Left, cropDisp.Top)) <= handleRadius) return DragHandle.TopLeft;
            if (Distance(p, new PointF(cropDisp.Right, cropDisp.Top)) <= handleRadius) return DragHandle.TopRight;
            if (Distance(p, new PointF(cropDisp.Left, cropDisp.Bottom)) <= handleRadius) return DragHandle.BottomLeft;
            if (Distance(p, new PointF(cropDisp.Right, cropDisp.Bottom)) <= handleRadius) return DragHandle.BottomRight;

            // 4 edges
            if (Math.Abs(p.Y - cropDisp.Top) <= 8 && p.X >= cropDisp.Left && p.X <= cropDisp.Right) return DragHandle.Top;
            if (Math.Abs(p.Y - cropDisp.Bottom) <= 8 && p.X >= cropDisp.Left && p.X <= cropDisp.Right) return DragHandle.Bottom;
            if (Math.Abs(p.X - cropDisp.Left) <= 8 && p.Y >= cropDisp.Top && p.Y <= cropDisp.Bottom) return DragHandle.Left;
            if (Math.Abs(p.X - cropDisp.Right) <= 8 && p.Y >= cropDisp.Top && p.Y <= cropDisp.Bottom) return DragHandle.Right;

            // Inside
            if (cropDisp.Contains(p)) return DragHandle.Move;

            return DragHandle.None;
        }

        // Tính khoảng cách giữa hai điểm để nhận diện vị trí tay nắm.
        private static float Distance(PointF p1, PointF p2)
        {
            var dx = p1.X - p2.X;
            var dy = p1.Y - p2.Y;
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        // Chọn hình con trỏ phù hợp với tay nắm của khung cắt.
        private static Cursor CursorForHandle(DragHandle handle) => handle switch
        {
            DragHandle.TopLeft or DragHandle.BottomRight => Cursors.SizeNWSE,
            DragHandle.TopRight or DragHandle.BottomLeft => Cursors.SizeNESW,
            DragHandle.Top or DragHandle.Bottom => Cursors.SizeNS,
            DragHandle.Left or DragHandle.Right => Cursors.SizeWE,
            DragHandle.Move => Cursors.SizeAll,
            _ => Cursors.Default
        };

        // Vẽ lại nội dung khi Windows yêu cầu cập nhật vùng hiển thị.
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var (imgRect, scale) = GetImageDisplayMetrics();
            if (imgRect.Width <= 0 || imgRect.Height <= 0) return;

            // Draw source image
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(_image, imgRect);

            var cropDisp = GetCropDisplayRect(imgRect, scale);

            // Dark overlay outside crop box
            using (var overlayRegion = new Region(ClientRectangle))
            {
                overlayRegion.Exclude(cropDisp);
                using var darkBrush = new SolidBrush(Color.FromArgb(170, 0, 0, 0));
                g.FillRegion(darkBrush, overlayRegion);
            }

            // Grid lines (rule of thirds)
            using (var gridPen = new Pen(Color.FromArgb(80, 255, 255, 255), 1f) { DashStyle = DashStyle.Dash })
            {
                var stepX = cropDisp.Width / 3f;
                var stepY = cropDisp.Height / 3f;
                g.DrawLine(gridPen, cropDisp.X + stepX, cropDisp.Y, cropDisp.X + stepX, cropDisp.Bottom);
                g.DrawLine(gridPen, cropDisp.X + stepX * 2, cropDisp.Y, cropDisp.X + stepX * 2, cropDisp.Bottom);
                g.DrawLine(gridPen, cropDisp.X, cropDisp.Y + stepY, cropDisp.Right, cropDisp.Y + stepY);
                g.DrawLine(gridPen, cropDisp.X, cropDisp.Y + stepY * 2, cropDisp.Right, cropDisp.Y + stepY * 2);
            }

            // Main crop box border
            using (var borderPen = new Pen(Color.FromArgb(255, 196, 92, 42), 2.5f))
            {
                g.DrawRectangle(borderPen, cropDisp.X, cropDisp.Y, cropDisp.Width, cropDisp.Height);
            }

            // White accent outline
            using (var whitePen = new Pen(Color.White, 1f))
            {
                g.DrawRectangle(whitePen, cropDisp.X - 1, cropDisp.Y - 1, cropDisp.Width + 2, cropDisp.Height + 2);
            }

            // 4 corner circular grip handles
            const float handleSize = 14f;
            const float halfH = handleSize / 2f;
            PointF[] cornerPoints =
            [
                new(cropDisp.Left, cropDisp.Top),
                new(cropDisp.Right, cropDisp.Top),
                new(cropDisp.Left, cropDisp.Bottom),
                new(cropDisp.Right, cropDisp.Bottom)
            ];

            using var handleFillBrush = new SolidBrush(Color.White);
            using var handleBorderPen = new Pen(Color.FromArgb(26, 54, 93), 2.5f);

            foreach (var cp in cornerPoints)
            {
                var r = new RectangleF(cp.X - halfH, cp.Y - halfH, handleSize, handleSize);
                g.FillEllipse(handleFillBrush, r);
                g.DrawEllipse(handleBorderPen, r);
            }

            // 4 edge grip marks
            PointF[] edgePoints =
            [
                new(cropDisp.Left + cropDisp.Width / 2f, cropDisp.Top),
                new(cropDisp.Left + cropDisp.Width / 2f, cropDisp.Bottom),
                new(cropDisp.Left, cropDisp.Top + cropDisp.Height / 2f),
                new(cropDisp.Right, cropDisp.Top + cropDisp.Height / 2f)
            ];
            foreach (var ep in edgePoints)
            {
                var r = new RectangleF(ep.X - 5, ep.Y - 5, 10, 10);
                g.FillRectangle(handleFillBrush, r);
                g.DrawRectangle(handleBorderPen, r.X, r.Y, r.Width, r.Height);
            }
        }

        // Bắt đầu thao tác kéo hoặc chỉnh kích thước vùng cắt.
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            var (imgRect, scale) = GetImageDisplayMetrics();
            var cropDisp = GetCropDisplayRect(imgRect, scale);

            _activeHandle = HitTest(e.Location, cropDisp);
            if (_activeHandle != DragHandle.None)
            {
                _dragStartMouse = e.Location;
                _dragStartCrop = _cropOnImage;
                Cursor = CursorForHandle(_activeHandle);
            }
        }

        // Cập nhật con trỏ hoặc khung cắt theo vị trí chuột.
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            var (imgRect, scale) = GetImageDisplayMetrics();
            var cropDisp = GetCropDisplayRect(imgRect, scale);

            if (_activeHandle != DragHandle.None)
            {
                var dx = (e.Location.X - _dragStartMouse.X) / scale;
                var dy = (e.Location.Y - _dragStartMouse.Y) / scale;

                PerformDrag(dx, dy);
                Invalidate();
                CropRegionChanged?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                var hoverHandle = HitTest(e.Location, cropDisp);
                Cursor = CursorForHandle(hoverHandle);
            }
        }

        // Tính vùng cắt mới theo hướng kéo và giữ khung trong ảnh.
        private void PerformDrag(float dx, float dy)
        {
            const float minDim = 35f;

            if (_activeHandle == DragHandle.Move)
            {
                var newX = Math.Clamp(_dragStartCrop.X + dx, 0, _image.Width - _dragStartCrop.Width);
                var newY = Math.Clamp(_dragStartCrop.Y + dy, 0, _image.Height - _dragStartCrop.Height);
                _cropOnImage = new RectangleF(newX, newY, _dragStartCrop.Width, _dragStartCrop.Height);
                return;
            }

            var left = _dragStartCrop.Left;
            var top = _dragStartCrop.Top;
            var right = _dragStartCrop.Right;
            var bottom = _dragStartCrop.Bottom;

            switch (_activeHandle)
            {
                case DragHandle.TopLeft:
                    left = Math.Min(right - minDim, Math.Max(0, _dragStartCrop.Left + dx));
                    top = Math.Min(bottom - minDim, Math.Max(0, _dragStartCrop.Top + dy));
                    break;
                case DragHandle.TopRight:
                    right = Math.Max(left + minDim, Math.Min(_image.Width, _dragStartCrop.Right + dx));
                    top = Math.Min(bottom - minDim, Math.Max(0, _dragStartCrop.Top + dy));
                    break;
                case DragHandle.BottomLeft:
                    left = Math.Min(right - minDim, Math.Max(0, _dragStartCrop.Left + dx));
                    bottom = Math.Max(top + minDim, Math.Min(_image.Height, _dragStartCrop.Bottom + dy));
                    break;
                case DragHandle.BottomRight:
                    right = Math.Max(left + minDim, Math.Min(_image.Width, _dragStartCrop.Right + dx));
                    bottom = Math.Max(top + minDim, Math.Min(_image.Height, _dragStartCrop.Bottom + dy));
                    break;
                case DragHandle.Top:
                    top = Math.Min(bottom - minDim, Math.Max(0, _dragStartCrop.Top + dy));
                    break;
                case DragHandle.Bottom:
                    bottom = Math.Max(top + minDim, Math.Min(_image.Height, _dragStartCrop.Bottom + dy));
                    break;
                case DragHandle.Left:
                    left = Math.Min(right - minDim, Math.Max(0, _dragStartCrop.Left + dx));
                    break;
                case DragHandle.Right:
                    right = Math.Max(left + minDim, Math.Min(_image.Width, _dragStartCrop.Right + dx));
                    break;
            }

            _cropOnImage = new RectangleF(left, top, right - left, bottom - top);
        }

        // Kết thúc thao tác kéo vùng cắt.
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_activeHandle != DragHandle.None)
            {
                _activeHandle = DragHandle.None;
                Cursor = Cursors.Default;
            }
        }

        // Thay đổi tỷ lệ vùng cắt bằng con lăn chuột.
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            var delta = e.Delta > 0 ? -0.05f : 0.05f;
            var currentScale = _cropOnImage.Width / _image.Width;
            SetCropScale(currentScale + delta);
        }

        // Cập nhật vùng hiển thị ảnh khi kích thước điều khiển thay đổi.
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }
    }
}
