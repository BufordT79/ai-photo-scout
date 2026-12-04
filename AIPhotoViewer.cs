// PART_1_V385
using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using Microsoft.VisualBasic.FileIO;

namespace AIPhotoViewer
{
    internal static class ModernFolderPicker
    {
        private const uint FOS_PICKFOLDERS = 0x00000020;
        private const uint FOS_FORCEFILESYSTEM = 0x00000040;
        private const uint FOS_PATHMUSTEXIST = 0x00000800;
        private const uint SIGDN_FILESYSPATH = 0x80058000;

        [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
        private class FileOpenDialogRCW { }

        [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileOpenDialog
        {
            [PreserveSig] int Show([In] IntPtr parent);
            void SetFileTypes([In] uint cFileTypes, [In] IntPtr rgFilterSpec);
            void SetFileTypeIndex([In] uint iFileType);
            void GetFileTypeIndex(out uint piFileType);
            void Advise([In, MarshalAs(UnmanagedType.Interface)] IntPtr pfde, out uint pdwCookie);
            void Unadvise([In] uint dwCookie);
            void SetOptions([In] uint fos);
            void GetOptions(out uint pfos);
            void SetDefaultFolder([In, MarshalAs(UnmanagedType.Interface)] IShellItem psi);
            void SetFolder([In, MarshalAs(UnmanagedType.Interface)] IShellItem psi);
            void GetFolder([MarshalAs(UnmanagedType.Interface)] out IShellItem ppsi);
            void GetCurrentSelection([MarshalAs(UnmanagedType.Interface)] out IShellItem ppsi);
            void SetFileName([In, MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string pszName);
            void SetTitle([In, MarshalAs(UnmanagedType.LPWStr)] string pszTitle);
            void SetOkButtonLabel([In, MarshalAs(UnmanagedType.LPWStr)] string pszText);
            void SetFileNameLabel([In, MarshalAs(UnmanagedType.LPWStr)] string pszLabel);
            void GetResult([MarshalAs(UnmanagedType.Interface)] out IShellItem ppsi);
            void AddPlace([In, MarshalAs(UnmanagedType.Interface)] IShellItem psi, int fdap);
            void SetDefaultExtension([In, MarshalAs(UnmanagedType.LPWStr)] string pszDefaultExtension);
            void Close([MarshalAs(UnmanagedType.Error)] int hr);
            void SetClientGuid([In] ref Guid guid);
            void ClearClientData();
            void SetFilter([MarshalAs(UnmanagedType.Interface)] IntPtr pFilter);
            void GetResults([MarshalAs(UnmanagedType.Interface)] out IntPtr ppenum);
            void GetSelectedItems([MarshalAs(UnmanagedType.Interface)] out IntPtr ppsai);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler([In, MarshalAs(UnmanagedType.Interface)] IntPtr pbc, [In] ref Guid bhid, [In] ref Guid riid, out IntPtr ppv);
            void GetParent([MarshalAs(UnmanagedType.Interface)] out IShellItem ppsi);
            void GetDisplayName([In] uint sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);
            void GetAttributes([In] uint sfgaoMask, out uint psfgaoAttribs);
            void Compare([In, MarshalAs(UnmanagedType.Interface)] IShellItem psi, [In] uint hint, out int piOrder);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SHCreateItemFromParsingName(
            [In, MarshalAs(UnmanagedType.LPWStr)] string pszPath,
            [In] IntPtr pbc,
            [In, MarshalAs(UnmanagedType.LPStruct)] Guid riid,
            [Out, MarshalAs(UnmanagedType.Interface, IidParameterIndex = 2)] out IShellItem ppv);

        public static string ShowDialog(IntPtr ownerHandle, string initialDirectory)
        {
            IFileOpenDialog dialog = null;
            try
            {
                dialog = (IFileOpenDialog)new FileOpenDialogRCW();
                uint options;
                dialog.GetOptions(out options);
                dialog.SetOptions(options | FOS_PICKFOLDERS | FOS_FORCEFILESYSTEM | FOS_PATHMUSTEXIST);
                dialog.SetTitle("Select Folder to Browse Photos");

                if (!string.IsNullOrEmpty(initialDirectory) && Directory.Exists(initialDirectory))
                {
                    IShellItem startFolder;
                    Guid shellItemGuid = new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
                    if (SHCreateItemFromParsingName(initialDirectory, IntPtr.Zero, shellItemGuid, out startFolder) == 0 && startFolder != null)
                    {
                        dialog.SetFolder(startFolder);
                    }
                }

                int hr = dialog.Show(ownerHandle);
                if (hr == 0)
                {
                    IShellItem resultItem;
                    dialog.GetResult(out resultItem);
                    if (resultItem != null)
                    {
                        string selectedPath;
                        resultItem.GetDisplayName(SIGDN_FILESYSPATH, out selectedPath);
                        return selectedPath;
                    }
                }
            }
            catch
            {
                using (OpenFileDialog ofd = new OpenFileDialog())
                {
                    ofd.Title = "Select any image inside target folder";
                    ofd.CheckFileExists = false;
                    ofd.FileName = "Select Folder";
                    if (ofd.ShowDialog() == DialogResult.OK)
                    {
                        return Path.GetDirectoryName(ofd.FileName);
                    }
                }
            }
            finally
            {
                if (dialog != null) Marshal.ReleaseComObject(dialog);
            }
            return null;
        }
    }

    public static class ZeroDepInpainter
    {
        public static void EraseRegion(Bitmap bmp, Rectangle targetRect)
        {
            if (bmp == null) return;
            Rectangle imgBounds = new Rectangle(0, 0, bmp.Width, bmp.Height);
            targetRect = Rectangle.Intersect(targetRect, imgBounds);
            if (targetRect.Width < 2 || targetRect.Height < 2) return;

            int border = Math.Min(32, Math.Max(10, Math.Min(targetRect.Width, targetRect.Height) / 2));
            Rectangle outerRect = Rectangle.Inflate(targetRect, border, border);
            outerRect = Rectangle.Intersect(outerRect, imgBounds);

            BitmapData bData = bmp.LockBits(outerRect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int ow = outerRect.Width;
                int oh = outerRect.Height;
                int stride = bData.Stride;
                long scan0Addr = bData.Scan0.ToInt64();

                int[] pixels = new int[ow * oh];

                for (int y = 0; y < oh; y++)
                {
                    IntPtr rowPtr = new IntPtr(scan0Addr + (long)y * stride);
                    Marshal.Copy(rowPtr, pixels, y * ow, ow);
                }

                int tx = targetRect.X - outerRect.X;
                int ty = targetRect.Y - outerRect.Y;
                int tw = targetRect.Width;
                int th = targetRect.Height;

                List<int> pxX = new List<int>();
                List<int> pxY = new List<int>();
                List<int> pxColor = new List<int>();

                double sumR = 0, sumG = 0, sumB = 0;
                int pCount = 0;

                for (int y = 0; y < oh; y++)
                {
                    for (int x = 0; x < ow; x++)
                    {
                        bool isInsideMask = (x >= tx && x < tx + tw && y >= ty && y < ty + th);
                        if (!isInsideMask)
                        {
                            int c = pixels[y * ow + x];
                            pxX.Add(x);
                            pxY.Add(y);
                            pxColor.Add(c);

                            sumB += (c & 0xFF);
                            sumG += ((c >> 8) & 0xFF);
                            sumR += ((c >> 16) & 0xFF);
                            pCount++;
                        }
                    }
                }

                if (pCount == 0) return;

                double avgR = sumR / pCount;
                double avgG = sumG / pCount;
                double avgB = sumB / pCount;

                double varSum = 0;
                for (int i = 0; i < pCount; i++)
                {
                    int c = pxColor[i];
                    double b = (c & 0xFF) - avgB;
                    double g = ((c >> 8) & 0xFF) - avgG;
                    double r = ((c >> 16) & 0xFF) - avgR;
                    varSum += (r * r + g * g + b * b) / 3.0;
                }
                double stdDev = Math.Min(16.0, Math.Sqrt(varSum / pCount));
                Random rnd = new Random();

                for (int y = ty; y < ty + th; y++)
                {
                    for (int x = tx; x < tx + tw; x++)
                    {
                        double weightSum = 0.0;
                        double accR = 0.0, accG = 0.0, accB = 0.0;

                        int step = (pCount > 400) ? 2 : 1;
                        for (int i = 0; i < pCount; i += step)
                        {
                            double dx = x - pxX[i];
                            double dy = y - pxY[i];
                            double distSq = dx * dx + dy * dy;
                            if (distSq < 1.0) distSq = 1.0;

                            double w = 1.0 / (distSq * Math.Sqrt(distSq));
                            weightSum += w;

                            int c = pxColor[i];
                            accB += (c & 0xFF) * w;
                            accG += ((c >> 8) & 0xFF) * w;
                            accR += ((c >> 16) & 0xFF) * w;
                        }

                        int finalR = (int)Math.Round(accR / weightSum);
                        int finalG = (int)Math.Round(accG / weightSum);
                        int finalB = (int)Math.Round(accB / weightSum);

                        if (stdDev > 1.5)
                        {
                            int noise = (int)Math.Round((rnd.NextDouble() * 2.0 - 1.0) * stdDev * 0.5);
                            finalR += noise;
                            finalG += noise;
                            finalB += noise;
                        }

                        finalR = Math.Max(0, Math.Min(255, finalR));
                        finalG = Math.Max(0, Math.Min(255, finalG));
                        finalB = Math.Max(0, Math.Min(255, finalB));

                        int distEdgeX = Math.Min(x - tx, (tx + tw - 1) - x);
                        int distEdgeY = Math.Min(y - ty, (ty + th - 1) - y);
                        int distEdge = Math.Min(distEdgeX, distEdgeY);

                        if (distEdge < 3)
                        {
                            int origC = pixels[y * ow + x];
                            double alpha = (distEdge + 1) / 4.0;
                            int oB = (origC & 0xFF);
                            int oG = ((origC >> 8) & 0xFF);
                            int oR = ((origC >> 16) & 0xFF);

                            finalR = (int)Math.Round(oR * (1.0 - alpha) + finalR * alpha);
                            finalG = (int)Math.Round(oG * (1.0 - alpha) + finalG * alpha);
                            finalB = (int)Math.Round(oB * (1.0 - alpha) + finalB * alpha);
                        }

                        pixels[y * ow + x] = (255 << 24) | (finalR << 16) | (finalG << 8) | finalB;
                    }
                }

                for (int y = 0; y < oh; y++)
                {
                    IntPtr rowPtr = new IntPtr(scan0Addr + (long)y * stride);
                    Marshal.Copy(pixels, y * ow, rowPtr, ow);
                }
            }
            finally
            {
                bmp.UnlockBits(bData);
            }
        }
    }

    public class CanvasPanel : Panel
    {
        public CanvasPanel()
        {
            this.DoubleBuffered = true;
            this.ResizeRedraw = true;
            this.BackColor = Color.FromArgb(18, 18, 20);
        }
    }

    public class MainForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        private enum DragBoxMode
        {
            None, CreateNew, MoveBox,
            HandleN, HandleS, HandleW, HandleE,
            HandleNW, HandleNE, HandleSW, HandleSE
        }

        private SplitContainer mainSplit;
        private CanvasPanel canvas;
        private CanvasPanel filmstrip;
        private HScrollBar filmScroll;
        private Panel sidePanel;
        private FlowLayoutPanel topBar;
        private FlowLayoutPanel editBar;

        private TextBox txtSearch;
        private Button btnClearSearch;
        private Label lblCounter;
        private Label lblZoom;
        private Label lblIndexStatus;
        private Label lblFileInfo;
        private TextBox txtPositive;
        private TextBox txtNegative;
        private TextBox txtParams;
        private Button btnCopyPos;
        private Button btnCopyNeg;
        private Button btnCopyJson;
        private Label lblStatusToast;
        private System.Windows.Forms.Timer toastTimer;
        private System.Windows.Forms.Timer searchDebounceTimer;

        private Button btnInpaintMode;
        private Button btnApplyInpaint;
        private Button btnCancelInpaint;
        private Button btnCropMode;
        private ComboBox cbCropRatio;
        private Button btnApplyCrop;
        private Button btnCancelCrop;
        private Button btnSaveOverwrite;
        private Button btnRevert;
        private Button btnSplitAB;
        private Button btnReveal;
        private CheckBox chkWatchFolder;
        private Button btnDragShare;
        private Label lblEditHint;

        private List<string> allFolderFiles = new List<string>();
        private List<string> imageFiles = new List<string>();
        private int currentIndex = -1;
        private Bitmap currentBitmap = null;
        private byte[] currentOriginalBytes = null;
        private bool isEditedDirty = false;

        private bool isSplitAB = false;
        private Bitmap bitmapB = null;
        private int indexB = -1;
        private float splitFraction = 0.50f;
        private bool isDraggingSplitter = false;

        private FileSystemWatcher folderWatcher = null;
        private string activeWatchedFolder = null;

        private float zoom = 1.0f;
        private float panX = 0f;
        private float panY = 0f;
        private bool isPanning = false;
        private Point panStartMouse;
        private PointF panStartOffset;

        private bool isDraggingOut = false;
        private bool rightClickPendingDrag = false;
        private Point rightClickStartPt;
        private bool filmDragPending = false;
        private Point filmDragStartPt;
        private string filmDragFilePath = null;
        private bool shareBtnDragPending = false;
        private Point shareBtnDragStartPt;

        private bool isCropMode = false;
        private bool isInpaintMode = false;
        private DragBoxMode activeDragMode = DragBoxMode.None;
        private PointF dragStartImgPt;
        private Rectangle dragStartRect;
        private Rectangle cropRectImg = Rectangle.Empty;
        private Rectangle inpaintRectImg = Rectangle.Empty;

        private int hoveredThumbIndex = -1;
        private readonly object thumbLock = new object();
        private Dictionary<string, Bitmap> thumbCache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private List<string> thumbQueue = new List<string>();
        private bool thumbWorkerRunning = false;

        private readonly object metaLock = new object();
        private Dictionary<string, string> searchCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private int activeFolderLoadId = 0;

        private string rawWorkflowJson = "";
        private string rawPromptJson = "";

        private static readonly string[] SupportedExts = new string[] { ".png", ".jpg", ".jpeg", ".webp", ".bmp", ".gif", ".tif", ".tiff" };

        [STAThread]
        public static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string initialPath = (args != null && args.Length > 0) ? args[0] : null;
            Application.Run(new MainForm(initialPath));
        }

        public MainForm(string initialPath)
        {
            this.Text = "AI Photo Scout & Editor v3.8.7";
            this.Size = new Size(1620, 960);
            this.MinimumSize = new Size(1060, 680);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(24, 24, 27);
            this.ForeColor = Color.FromArgb(240, 240, 245);
            this.KeyPreview = true;
            this.AllowDrop = true;

            try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildUI();

            toastTimer = new System.Windows.Forms.Timer();
            toastTimer.Interval = 2400;
            toastTimer.Tick += delegate { lblStatusToast.Visible = false; toastTimer.Stop(); };

            searchDebounceTimer = new System.Windows.Forms.Timer();
            searchDebounceTimer.Interval = 180;
            searchDebounceTimer.Tick += delegate {
                searchDebounceTimer.Stop();
                ApplySearchFilter(true, true);
            };

            this.DragEnter += MainForm_DragEnter;
            this.DragDrop += MainForm_DragDrop;

            this.Shown += delegate {
                try
                {
                    mainSplit.Panel1MinSize = 150;
                    mainSplit.Panel2MinSize = 75;
                    mainSplit.SplitterDistance = Math.Max(200, mainSplit.Height - 155);
                }
                catch { }
                if (!string.IsNullOrEmpty(initialPath))
                {
                    LoadPath(initialPath);
                }
            };
        }

        private void BuildUI()
        {
            Font boldFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            Font monoFont = new Font("Consolas", 9.5f, FontStyle.Regular);

            topBar = new FlowLayoutPanel();
            topBar.Dock = DockStyle.Top;
            topBar.Height = 46;
            topBar.BackColor = Color.FromArgb(32, 32, 36);
            topBar.Padding = new Padding(6, 4, 6, 4);
            topBar.WrapContents = false;

            Button btnOpenFile = CreateFlowButton("Open Photo (O)", 110, Color.FromArgb(55, 65, 81));
            btnOpenFile.Height = 34;
            btnOpenFile.Click += delegate { OpenFilePrompt(); };

            Button btnOpenFolder = CreateFlowButton("Open Folder (F)", 114, Color.FromArgb(55, 65, 81));
            btnOpenFolder.Height = 34;
            btnOpenFolder.Click += delegate { OpenFolderPrompt(); };

            Button btnPrev = CreateFlowButton("< Prev", 60, Color.FromArgb(45, 45, 52));
            btnPrev.Height = 34;
            btnPrev.Click += delegate { Navigate(-1); };

            Button btnNext = CreateFlowButton("Next >", 60, Color.FromArgb(45, 45, 52));
            btnNext.Height = 34;
            btnNext.Click += delegate { Navigate(1); };

            Button btnFit = CreateFlowButton("Fit", 44, Color.FromArgb(45, 45, 52));
            btnFit.Height = 34;
            btnFit.Click += delegate { FitImageToCanvas(); };

            Button btn100 = CreateFlowButton("1:1", 44, Color.FromArgb(45, 45, 52));
            btn100.Height = 34;
            btn100.Click += delegate { SetZoom100(); };

            btnSplitAB = CreateFlowButton("⚖ A/B Split (Tab)", 122, Color.FromArgb(30, 58, 138));
            btnSplitAB.Height = 34;
            btnSplitAB.Click += delegate { ToggleSplitABMode(); };

            Button btnKeep = CreateFlowButton("★ Keep (K)", 90, Color.FromArgb(180, 83, 9));
            btnKeep.Height = 34;
            btnKeep.MouseUp += delegate(object s, MouseEventArgs e) {
                if (e.Button == MouseButtons.Right)
                    OpenKeepersFolderInExplorer();
                else if (e.Button == MouseButtons.Left)
                    SaveToKeepersFolder();
            };

            btnReveal = CreateFlowButton("📂 Reveal (E)", 96, Color.FromArgb(45, 45, 52));
            btnReveal.Height = 34;
            btnReveal.Click += delegate { RevealActiveInExplorer(); };

            Button btnRename = CreateFlowButton("Rename (F2)", 90, Color.FromArgb(45, 45, 52));
            btnRename.Height = 34;
            btnRename.Click += delegate { RenameCurrentFilePrompt(); };

            Button btnDelete = CreateFlowButton("Recycle (Del)", 92, Color.FromArgb(127, 29, 29));
            btnDelete.Height = 34;
            btnDelete.Click += delegate { DeleteCurrentImage(); };

            Label lblSearchIcon = new Label();
            lblSearchIcon.Text = "🔍 Search:";
            lblSearchIcon.Font = boldFont;
            lblSearchIcon.ForeColor = Color.FromArgb(96, 165, 250);
            lblSearchIcon.AutoSize = true;
            lblSearchIcon.Margin = new Padding(8, 9, 2, 0);

            txtSearch = new TextBox();
            txtSearch.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
            txtSearch.Width = 175;
            txtSearch.Margin = new Padding(2, 6, 2, 0);
            txtSearch.BackColor = Color.FromArgb(18, 18, 21);
            txtSearch.ForeColor = Color.FromArgb(240, 240, 245);
            txtSearch.BorderStyle = BorderStyle.FixedSingle;
            txtSearch.TextChanged += delegate {
                btnClearSearch.Visible = (txtSearch.Text.Length > 0);
                txtSearch.BackColor = (txtSearch.Text.Trim().Length > 0)
                    ? Color.FromArgb(23, 37, 84)
                    : Color.FromArgb(18, 18, 21);
                searchDebounceTimer.Stop();
                searchDebounceTimer.Start();
            };
            txtSearch.KeyDown += delegate(object s, KeyEventArgs e) {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    searchDebounceTimer.Stop();
                    ApplySearchFilter(true, true);
                    if (imageFiles.Count > 1 && txtSearch.Text.Trim().Length > 0)
                    {
                        Navigate(1);
                    }
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    e.SuppressKeyPress = true;
                    txtSearch.Text = "";
                    canvas.Focus();
                }
            };

            btnClearSearch = CreateFlowButton("X", 28, Color.FromArgb(153, 27, 27));
            btnClearSearch.Height = 28;
            btnClearSearch.Margin = new Padding(1, 5, 4, 0);
            btnClearSearch.Visible = false;
            btnClearSearch.Click += delegate {
                txtSearch.Text = "";
                canvas.Focus();
            };

            lblCounter = new Label();
            lblCounter.Font = boldFont;
            lblCounter.ForeColor = Color.FromArgb(210, 210, 220);
            lblCounter.AutoSize = true;
            lblCounter.Margin = new Padding(8, 9, 4, 0);
            lblCounter.Text = "Drop an image or folder";

            lblZoom = new Label();
            lblZoom.Font = boldFont;
            lblZoom.ForeColor = Color.FromArgb(96, 165, 250);
            lblZoom.AutoSize = true;
            lblZoom.Margin = new Padding(8, 9, 4, 0);

            lblIndexStatus = new Label();
            lblIndexStatus.Font = new Font("Segoe UI", 8.5f, FontStyle.Italic);
            lblIndexStatus.ForeColor = Color.FromArgb(74, 222, 128);
            lblIndexStatus.AutoSize = true;
            lblIndexStatus.Margin = new Padding(6, 10, 4, 0);

            topBar.Controls.Add(btnOpenFile);
            topBar.Controls.Add(btnOpenFolder);
            topBar.Controls.Add(btnPrev);
            topBar.Controls.Add(btnNext);
            topBar.Controls.Add(btnFit);
            topBar.Controls.Add(btn100);
            topBar.Controls.Add(btnSplitAB);
            topBar.Controls.Add(btnKeep);
            topBar.Controls.Add(btnReveal);
            topBar.Controls.Add(btnRename);
            topBar.Controls.Add(btnDelete);
            topBar.Controls.Add(lblSearchIcon);
            topBar.Controls.Add(txtSearch);
            topBar.Controls.Add(btnClearSearch);
            topBar.Controls.Add(lblCounter);
            topBar.Controls.Add(lblZoom);
            topBar.Controls.Add(lblIndexStatus);

            editBar = new FlowLayoutPanel();
            editBar.Dock = DockStyle.Top;
            editBar.Height = 42;
            editBar.BackColor = Color.FromArgb(26, 26, 30);
            editBar.Padding = new Padding(6, 4, 6, 4);
            editBar.WrapContents = false;

            btnInpaintMode = CreateFlowButton("🧹 Inpaint (W)", 105, Color.FromArgb(147, 51, 234));
            btnInpaintMode.Click += delegate { ToggleInpaintMode(); };

            btnApplyInpaint = CreateFlowButton("✔ Erase (Enter)", 118, Color.FromArgb(22, 163, 74));
            btnApplyInpaint.Visible = false;
            btnApplyInpaint.Click += delegate { ApplyActiveInpaint(); };

            btnCancelInpaint = CreateFlowButton("✖ Cancel (Esc)", 105, Color.FromArgb(153, 27, 27));
            btnCancelInpaint.Visible = false;
            btnCancelInpaint.Click += delegate { ExitInpaintMode(); };

            btnCropMode = CreateFlowButton("✂ Crop (C)", 95, Color.FromArgb(51, 65, 85));
            btnCropMode.Click += delegate { ToggleCropMode(); };

            cbCropRatio = new ComboBox();
            cbCropRatio.DropDownStyle = ComboBoxStyle.DropDownList;
            cbCropRatio.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            cbCropRatio.BackColor = Color.FromArgb(30, 30, 36);
            cbCropRatio.ForeColor = Color.FromArgb(240, 240, 245);
            cbCropRatio.Width = 115;
            cbCropRatio.Height = 30;
            cbCropRatio.Margin = new Padding(2, 4, 3, 2);
            cbCropRatio.Items.Add("Freeform");
            cbCropRatio.Items.Add("1:1 (Square)");
            cbCropRatio.Items.Add("16:9 (Wide)");
            cbCropRatio.Items.Add("9:16 (Tall)");
            cbCropRatio.Items.Add("4:5 (Insta)");
            cbCropRatio.Items.Add("3:2 (35mm)");
            cbCropRatio.Items.Add("21:9 (Cinema)");
            cbCropRatio.SelectedIndex = 0;
            cbCropRatio.SelectedIndexChanged += delegate {
                if (isCropMode && currentBitmap != null)
                {
                    ApplyAspectRatioToCropBox();
                    canvas.Invalidate();
                }
            };

            btnApplyCrop = CreateFlowButton("✔ Apply Crop (Enter)", 142, Color.FromArgb(22, 163, 74));
            btnApplyCrop.Visible = false;
            btnApplyCrop.Click += delegate { ApplyActiveCrop(); };

            btnCancelCrop = CreateFlowButton("✖ Cancel (Esc)", 105, Color.FromArgb(153, 27, 27));
            btnCancelCrop.Visible = false;
            btnCancelCrop.Click += delegate { ExitCropMode(); };

            Button btnRotL = CreateFlowButton("↺ Rot L (L)", 88, Color.FromArgb(42, 42, 48));
            btnRotL.Click += delegate { RotateOrFlipImage(RotateFlipType.Rotate270FlipNone, "Rotated 90° Left"); };

            Button btnRotR = CreateFlowButton("↻ Rot R (R)", 88, Color.FromArgb(42, 42, 48));
            btnRotR.Click += delegate { RotateOrFlipImage(RotateFlipType.Rotate90FlipNone, "Rotated 90° Right"); };

            Button btnFlipH = CreateFlowButton("⇄ Flip H (H)", 88, Color.FromArgb(42, 42, 48));
            btnFlipH.Click += delegate { RotateOrFlipImage(RotateFlipType.RotateNoneFlipX, "Flipped Horizontally"); };

            Button btnFlipV = CreateFlowButton("⇅ Flip V (V)", 88, Color.FromArgb(42, 42, 48));
            btnFlipV.Click += delegate { RotateOrFlipImage(RotateFlipType.RotateNoneFlipY, "Flipped Vertically"); };

            btnRevert = CreateFlowButton("↶ Revert", 76, Color.FromArgb(63, 63, 70));
            btnRevert.Enabled = false;
            btnRevert.Click += delegate { RevertCurrentImage(); };

            btnSaveOverwrite = CreateFlowButton("💾 Save (Ctrl+S)", 116, Color.FromArgb(21, 128, 61));
            btnSaveOverwrite.Click += delegate { SaveOverwriteCurrentFile(); };

            Button btnExportCompress = CreateFlowButton("📤 Export / Compress...", 165, Color.FromArgb(37, 99, 235));
            btnExportCompress.Click += delegate { OpenExportCompressDialog(); };
            Button btnBulkJpg = CreateFlowButton("Bulk PNG -> JPG", 124, Color.FromArgb(13, 148, 136));
            btnBulkJpg.Click += delegate { OpenBulkPngToJpgDialog(); };

            Button btnStripMeta = CreateFlowButton("🧹 Strip Metadata", 125, Color.FromArgb(109, 40, 217));
            btnStripMeta.Click += delegate { StripMetadataFromCurrentFile(); };

            btnDragShare = CreateFlowButton("⇪ Drag to Share / Copy Img", 195, Color.FromArgb(14, 116, 144));
            btnDragShare.MouseDown += delegate(object s, MouseEventArgs e) {
                if (e.Button == MouseButtons.Left && currentIndex >= 0 && currentIndex < imageFiles.Count)
                {
                    shareBtnDragPending = true;
                    shareBtnDragStartPt = e.Location;
                }
            };
            btnDragShare.MouseMove += delegate(object s, MouseEventArgs e) {
                if (shareBtnDragPending && e.Button == MouseButtons.Left)
                {
                    if (Math.Abs(e.X - shareBtnDragStartPt.X) > 4 || Math.Abs(e.Y - shareBtnDragStartPt.Y) > 4)
                    {
                        shareBtnDragPending = false;
                        StartExternalFileDrag(GetActiveFileForSharing());
                    }
                }
            };
            btnDragShare.MouseUp += delegate(object s, MouseEventArgs e) {
                if (shareBtnDragPending)
                {
                    shareBtnDragPending = false;
                    CopyActiveImageAndFileToClipboard();
                }
            };

            chkWatchFolder = new CheckBox();
            chkWatchFolder.Text = "Auto-Watch Folder";
            chkWatchFolder.Font = boldFont;
            chkWatchFolder.ForeColor = Color.FromArgb(167, 139, 250);
            chkWatchFolder.AutoSize = true;
            chkWatchFolder.Margin = new Padding(6, 6, 4, 2);
            chkWatchFolder.CheckedChanged += delegate {
                SetupFolderWatcher();
            };

            lblEditHint = new Label();
            lblEditHint.Font = new Font("Segoe UI", 9f, FontStyle.Italic);
            lblEditHint.ForeColor = Color.FromArgb(250, 204, 21);
            lblEditHint.AutoSize = true;
            lblEditHint.Margin = new Padding(8, 7, 0, 0);
            lblEditHint.Text = "";

            editBar.Controls.Add(btnInpaintMode);
            editBar.Controls.Add(btnApplyInpaint);
            editBar.Controls.Add(btnCancelInpaint);
            editBar.Controls.Add(btnCropMode);
            editBar.Controls.Add(cbCropRatio);
            editBar.Controls.Add(btnApplyCrop);
            editBar.Controls.Add(btnCancelCrop);
            editBar.Controls.Add(btnRotL);
            editBar.Controls.Add(btnRotR);
            editBar.Controls.Add(btnFlipH);
            editBar.Controls.Add(btnFlipV);
            editBar.Controls.Add(btnRevert);
            editBar.Controls.Add(btnSaveOverwrite);
            editBar.Controls.Add(btnExportCompress);
            editBar.Controls.Add(btnBulkJpg);
            editBar.Controls.Add(btnStripMeta);
            editBar.Controls.Add(btnDragShare);
            editBar.Controls.Add(chkWatchFolder);
            editBar.Controls.Add(lblEditHint);

            sidePanel = new Panel();
            sidePanel.Dock = DockStyle.Right;
            sidePanel.Width = 410;
            sidePanel.BackColor = Color.FromArgb(28, 28, 32);
            sidePanel.Padding = new Padding(12);

            TableLayoutPanel sideLayout = new TableLayoutPanel();
            sideLayout.Dock = DockStyle.Fill;
            sideLayout.ColumnCount = 1;
            sideLayout.RowCount = 10;
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92f));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));

            Label lblMetaHeader = new Label();
            lblMetaHeader.Text = "FILE & RESOLUTION METADATA";
            lblMetaHeader.Font = boldFont;
            lblMetaHeader.ForeColor = Color.FromArgb(156, 163, 175);
            lblMetaHeader.Dock = DockStyle.Fill;

            lblFileInfo = new Label();
            lblFileInfo.Font = monoFont;
            lblFileInfo.ForeColor = Color.FromArgb(229, 231, 235);
            lblFileInfo.BackColor = Color.FromArgb(18, 18, 21);
            lblFileInfo.Padding = new Padding(8);
            lblFileInfo.Dock = DockStyle.Fill;
            lblFileInfo.Text = "No file loaded.";

            Panel posHeaderPanel = new Panel();
            posHeaderPanel.Dock = DockStyle.Fill;
            Label lblPos = new Label();
            lblPos.Text = "POSITIVE PROMPT (ACTUAL RUN)";
            lblPos.Font = boldFont;
            lblPos.ForeColor = Color.FromArgb(74, 222, 128);
            lblPos.Location = new Point(0, 10);
            lblPos.AutoSize = true;

            btnCopyPos = CreateButton("Copy Prompt (Ctrl+C)", 175, Color.FromArgb(22, 101, 52));
            btnCopyPos.Location = new Point(210, 3);
            btnCopyPos.Height = 30;
            btnCopyPos.Click += delegate { CopyToClipboard(txtPositive.Text, "Positive Prompt Copied!"); };
            posHeaderPanel.Controls.Add(lblPos);
            posHeaderPanel.Controls.Add(btnCopyPos);

            txtPositive = CreateReadOnlyTextBox(monoFont);

            Panel negHeaderPanel = new Panel();
            negHeaderPanel.Dock = DockStyle.Fill;
            Label lblNeg = new Label();
            lblNeg.Text = "NEGATIVE PROMPT";
            lblNeg.Font = boldFont;
            lblNeg.ForeColor = Color.FromArgb(248, 113, 113);
            lblNeg.Location = new Point(0, 10);
            lblNeg.AutoSize = true;

            btnCopyNeg = CreateButton("Copy Negative", 135, Color.FromArgb(63, 63, 70));
            btnCopyNeg.Location = new Point(250, 3);
            btnCopyNeg.Height = 30;
            btnCopyNeg.Click += delegate { CopyToClipboard(txtNegative.Text, "Negative Prompt Copied!"); };
            negHeaderPanel.Controls.Add(lblNeg);
            negHeaderPanel.Controls.Add(btnCopyNeg);

            txtNegative = CreateReadOnlyTextBox(monoFont);

            Label lblSpecs = new Label();
            lblSpecs.Text = "GENERATION SETTINGS (MODEL / SEED / STEPS)";
            lblSpecs.Font = boldFont;
            lblSpecs.ForeColor = Color.FromArgb(96, 165, 250);
            lblSpecs.Dock = DockStyle.Fill;
            lblSpecs.Padding = new Padding(0, 6, 0, 0);

            txtParams = CreateReadOnlyTextBox(monoFont);

            btnCopyJson = CreateButton("Copy Full ComfyUI Workflow / Raw Metadata", 380, Color.FromArgb(37, 99, 235));
            btnCopyJson.Dock = DockStyle.Fill;
            btnCopyJson.Click += delegate {
                string payload = !string.IsNullOrEmpty(rawWorkflowJson) ? rawWorkflowJson :
                                 (!string.IsNullOrEmpty(rawPromptJson) ? rawPromptJson : txtPositive.Text + "\r\n" + txtParams.Text);
                CopyToClipboard(payload, "Full Metadata / Workflow Copied!");
            };

            Button btnDonate = CreateButton("Support / Donate", 380, Color.FromArgb(217, 119, 6));
            btnDonate.Dock = DockStyle.Fill;
            btnDonate.Margin = new Padding(3, 6, 3, 0);
            btnDonate.Click += delegate {
                try { Process.Start("https://buy.stripe.com/bJebJ3a0844odBE2Zh2Fa00"); }
                catch (Exception ex) { MessageBox.Show("Could not open link: " + ex.Message); }
            };

            sideLayout.Controls.Add(lblMetaHeader, 0, 0);
            sideLayout.Controls.Add(lblFileInfo, 0, 1);
            sideLayout.Controls.Add(posHeaderPanel, 0, 2);
            sideLayout.Controls.Add(txtPositive, 0, 3);
            sideLayout.Controls.Add(negHeaderPanel, 0, 4);
            sideLayout.Controls.Add(txtNegative, 0, 5);
            sideLayout.Controls.Add(lblSpecs, 0, 6);
            sideLayout.Controls.Add(txtParams, 0, 7);
            sideLayout.Controls.Add(btnCopyJson, 0, 8);
            sideLayout.Controls.Add(btnDonate, 0, 9);

            sidePanel.Controls.Add(sideLayout);

            mainSplit = new SplitContainer();
            mainSplit.Dock = DockStyle.Fill;
            mainSplit.Orientation = Orientation.Horizontal;
            mainSplit.FixedPanel = FixedPanel.Panel2;
            mainSplit.SplitterWidth = 7;
            mainSplit.BackColor = Color.FromArgb(45, 45, 52);

            canvas = new CanvasPanel();
            canvas.Dock = DockStyle.Fill;
            canvas.Paint += Canvas_Paint;
            canvas.MouseWheel += Canvas_MouseWheel;
            canvas.MouseDown += Canvas_MouseDown;
            canvas.MouseMove += Canvas_MouseMove;
            canvas.MouseUp += Canvas_MouseUp;
            canvas.MouseDoubleClick += delegate {
                if (!isCropMode && !isInpaintMode) ToggleFitOr100(canvas.PointToClient(Cursor.Position));
            };
            canvas.Resize += delegate { canvas.Invalidate(); };

            lblStatusToast = new Label();
            lblStatusToast.AutoSize = true;
            lblStatusToast.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            lblStatusToast.BackColor = Color.FromArgb(22, 163, 74);
            lblStatusToast.ForeColor = Color.White;
            lblStatusToast.Padding = new Padding(14, 8, 14, 8);
            lblStatusToast.Location = new Point(20, 20);
            lblStatusToast.Visible = false;
            canvas.Controls.Add(lblStatusToast);

            mainSplit.Panel1.Controls.Add(canvas);

            filmstrip = new CanvasPanel();
            filmstrip.Dock = DockStyle.Fill;
            filmstrip.BackColor = Color.FromArgb(22, 22, 26);
            filmstrip.Paint += Filmstrip_Paint;
            filmstrip.MouseDown += Filmstrip_MouseDown;
            filmstrip.MouseMove += Filmstrip_MouseMove;
            filmstrip.MouseUp += Filmstrip_MouseUp;
            filmstrip.MouseLeave += delegate {
                filmDragPending = false;
                if (hoveredThumbIndex != -1) { hoveredThumbIndex = -1; filmstrip.Invalidate(); }
            };
            filmstrip.MouseWheel += Filmstrip_MouseWheel;
            filmstrip.Resize += delegate {
                UpdateFilmstripScrollbar();
                EnsureCurrentThumbVisible();
                filmstrip.Invalidate();
            };

            filmScroll = new HScrollBar();
            filmScroll.Dock = DockStyle.Bottom;
            filmScroll.Height = 17;
            filmScroll.Scroll += delegate { filmstrip.Invalidate(); };
            filmstrip.Controls.Add(filmScroll);

            mainSplit.Panel2.Controls.Add(filmstrip);

            this.Controls.Add(mainSplit);
            this.Controls.Add(sidePanel);
            this.Controls.Add(editBar);
            this.Controls.Add(topBar);
        }

        private Button CreateButton(string text, int width, Color backColor)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Width = width;
            btn.Height = 34;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = backColor;
            btn.ForeColor = Color.White;
            btn.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btn.Cursor = Cursors.Hand;
            btn.TabStop = false;
            return btn;
        }

        private Button CreateFlowButton(string text, int width, Color backColor)
        {
            Button btn = CreateButton(text, width, backColor);
            btn.Height = 30;
            btn.Margin = new Padding(3, 2, 3, 2);
            return btn;
        }

        private TextBox CreateReadOnlyTextBox(Font font)
        {
            TextBox tb = new TextBox();
            tb.Multiline = true;
            tb.ReadOnly = true;
            tb.ScrollBars = ScrollBars.Vertical;
            tb.Dock = DockStyle.Fill;
            tb.BackColor = Color.FromArgb(18, 18, 21);
            tb.ForeColor = Color.FromArgb(235, 235, 240);
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.Font = font;
            return tb;
        }

        private bool IsTextBoxFocused()
        {
            return txtSearch.Focused || txtPositive.Focused || txtNegative.Focused || txtParams.Focused;
        }

        private void ShowToast(string msg)
        {
            lblStatusToast.Text = msg;
            lblStatusToast.Visible = true;
            lblStatusToast.BringToFront();
            toastTimer.Stop();
            toastTimer.Start();
        }

        private void CopyToClipboard(string text, string toastMsg)
        {
            if (string.IsNullOrEmpty(text))
            {
                ShowToast("Nothing to copy!");
                return;
            }
            try
            {
                Clipboard.SetText(text);
                ShowToast(toastMsg);
                if (!txtSearch.Focused) canvas.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Clipboard error: " + ex.Message);
            }
        }

        private void ToggleInpaintMode()
        {
            if (currentBitmap == null) return;
            if (isSplitAB) ExitSplitABMode();
            if (isCropMode) ExitCropMode();

            if (isInpaintMode)
            {
                ExitInpaintMode();
                return;
            }

            isInpaintMode = true;
            activeDragMode = DragBoxMode.None;

            int defW = Math.Max(32, currentBitmap.Width / 6);
            int defH = Math.Max(24, currentBitmap.Height / 12);
            inpaintRectImg = new Rectangle(
                currentBitmap.Width - defW - Math.Max(4, currentBitmap.Width / 40),
                currentBitmap.Height - defH - Math.Max(4, currentBitmap.Height / 40),
                defW, defH
            );

            btnInpaintMode.BackColor = Color.FromArgb(202, 138, 4);
            btnApplyInpaint.Visible = true;
            btnCancelInpaint.Visible = true;
            lblEditHint.Text = "INPAINT / ERASE: Left-click drag to select watermark, Enter = Apply, Esc = Cancel";
            canvas.Cursor = Cursors.Cross;
            canvas.Invalidate();
        }

        private void ExitInpaintMode()
        {
            isInpaintMode = false;
            activeDragMode = DragBoxMode.None;
            inpaintRectImg = Rectangle.Empty;
            btnInpaintMode.BackColor = Color.FromArgb(147, 51, 234);
            btnApplyInpaint.Visible = false;
            btnCancelInpaint.Visible = false;
            UpdateDirtyStateUI();
            canvas.Cursor = Cursors.Default;
            canvas.Invalidate();
        }

        private void ApplyActiveInpaint()
        {
            if (!isInpaintMode || currentBitmap == null || inpaintRectImg.Width < 2 || inpaintRectImg.Height < 2)
                return;

            try
            {
                ZeroDepInpainter.EraseRegion(currentBitmap, inpaintRectImg);
                isEditedDirty = true;
                ExitInpaintMode();
                RefreshCurrentFileInfoOnly();
                canvas.Invalidate();
                ShowToast("🧹 Watermark erased! (Ctrl+S to save, ↶ Revert to undo)");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Inpaint error: " + ex.Message);
            }
        }

        private void ToggleSplitABMode()
        {
            if (currentBitmap == null || imageFiles.Count < 2)
            {
                ShowToast("Need at least 2 images in folder for A/B comparison.");
                return;
            }

            if (isCropMode) ExitCropMode();
            if (isInpaintMode) ExitInpaintMode();

            if (isSplitAB)
            {
                ExitSplitABMode();
                return;
            }

            isSplitAB = true;
            btnSplitAB.BackColor = Color.FromArgb(220, 38, 38);
            btnSplitAB.Text = "✖ Exit A/B (Tab)";

            indexB = (currentIndex + 1 < imageFiles.Count) ? currentIndex + 1 : Math.Max(0, currentIndex - 1);
            LoadBitmapB(imageFiles[indexB]);
            splitFraction = 0.50f;

            lblEditHint.Text = "A/B SPLIT: Image B auto-scaled to match Image A size. Left/Right arrows cycle Image B!";
            canvas.Invalidate();
        }

        private void ExitSplitABMode()
        {
            isSplitAB = false;
            btnSplitAB.BackColor = Color.FromArgb(30, 58, 138);
            btnSplitAB.Text = "⚖ A/B Split (Tab)";
            if (bitmapB != null)
            {
                bitmapB.Dispose();
                bitmapB = null;
            }
            indexB = -1;
            UpdateDirtyStateUI();
            canvas.Invalidate();
        }

        private void LoadBitmapB(string path)
        {
            if (bitmapB != null)
            {
                bitmapB.Dispose();
                bitmapB = null;
            }
            try
            {
                byte[] bBytes = File.ReadAllBytes(path);
                using (MemoryStream ms = new MemoryStream(bBytes))
                using (Image temp = Image.FromStream(ms))
                {
                    bitmapB = new Bitmap(temp);
                }
            }
            catch { }
        }

        private void SetupFolderWatcher()
        {
            if (folderWatcher != null)
            {
                folderWatcher.EnableRaisingEvents = false;
                folderWatcher.Dispose();
                folderWatcher = null;
            }

            if (!chkWatchFolder.Checked) return;

            string folder = (currentIndex >= 0 && currentIndex < imageFiles.Count)
                ? Path.GetDirectoryName(imageFiles[currentIndex])
                : null;

            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                ShowToast("Open a folder first before enabling Auto-Watch.");
                chkWatchFolder.Checked = false;
                return;
            }

            activeWatchedFolder = folder;
            try
            {
                folderWatcher = new FileSystemWatcher(folder);
                folderWatcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite;
                folderWatcher.Created += OnWatchedFolderChanged;
                folderWatcher.EnableRaisingEvents = true;
                ShowToast("Auto-Watching folder for new renders!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not initialize folder watcher: " + ex.Message);
            }
        }

        private void OnWatchedFolderChanged(object sender, FileSystemEventArgs e)
        {
            string ext = Path.GetExtension(e.FullPath).ToLowerInvariant();
            bool isImg = false;
            for (int i = 0; i < SupportedExts.Length; i++)
            {
                if (SupportedExts[i] == ext) { isImg = true; break; }
            }
            if (!isImg) return;

            ThreadPool.QueueUserWorkItem(delegate {
                Thread.Sleep(350);
                try
                {
                    if (this.IsDisposed || !this.IsHandleCreated) return;
                    this.BeginInvoke((MethodInvoker)delegate {
                        if (!File.Exists(e.FullPath)) return;
                        if (!allFolderFiles.Contains(e.FullPath))
                        {
                            allFolderFiles.Add(e.FullPath);
                            allFolderFiles.Sort(StringComparer.OrdinalIgnoreCase);

                            if (string.IsNullOrEmpty(txtSearch.Text.Trim()))
                            {
                                imageFiles = new List<string>(allFolderFiles);
                            }
                            else
                            {
                                ApplySearchFilter(false, false);
                            }

                            UpdateFilmstripScrollbar();
                            filmstrip.Invalidate();
                            ShowToast("New render detected: " + Path.GetFileName(e.FullPath));
                        }
                    });
                }
                catch { }
            });
        }

        private void RevealActiveInExplorer()
        {
            if (currentIndex < 0 || currentIndex >= imageFiles.Count) return;
            string path = imageFiles[currentIndex];
            if (!File.Exists(path)) return;
            try
            {
                Process.Start("explorer.exe", "/select,\"" + path + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not reveal file: " + ex.Message);
            }
        }

        private string GetActiveFileForSharing()
        {
            if (currentIndex < 0 || currentIndex >= imageFiles.Count) return null;
            string origPath = imageFiles[currentIndex];

            if (isEditedDirty && currentBitmap != null)
            {
                try
                {
                    string tempSharePath = Path.Combine(Path.GetTempPath(), Path.GetFileName(origPath));
                    SaveBitmapToDisk(tempSharePath, currentBitmap, Path.GetExtension(origPath), 95L, false);
                    return tempSharePath;
                }
                catch { }
            }
            return origPath;
        }

        private void StartExternalFileDrag(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return;
            try
            {
                isDraggingOut = true;
                isPanning = false;
                rightClickPendingDrag = false;
                filmDragPending = false;
                shareBtnDragPending = false;

                DataObject data = new DataObject();
                string[] files = new string[] { filePath };
                data.SetData(DataFormats.FileDrop, files);

                this.DoDragDrop(data, DragDropEffects.Copy);
            }
            catch { }
            finally
            {
                isDraggingOut = false;
                canvas.Cursor = (isCropMode || isInpaintMode) ? Cursors.Cross : Cursors.Default;
            }
        }

        private void CopyActiveImageAndFileToClipboard()
        {
            if (currentBitmap == null || currentIndex < 0 || currentIndex >= imageFiles.Count) return;
            try
            {
                string shareFile = GetActiveFileForSharing();
                DataObject data = new DataObject();
                if (!string.IsNullOrEmpty(shareFile) && File.Exists(shareFile))
                {
                    StringCollection sc = new StringCollection();
                    sc.Add(shareFile);
                    data.SetFileDropList(sc);
                }
                data.SetImage(currentBitmap);
                Clipboard.SetDataObject(data, true);
                ShowToast("📋 Image & File copied! Press Ctrl+V to paste.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not copy image to clipboard: " + ex.Message);
            }
        }

        private void SaveToKeepersFolder()
        {
            if (currentIndex < 0 || currentIndex >= imageFiles.Count) return;
            string srcFile = imageFiles[currentIndex];
            try
            {
                string folder = Path.GetDirectoryName(srcFile);
                string keepersDir = Path.Combine(folder, "Keepers");
                if (!Directory.Exists(keepersDir))
                    Directory.CreateDirectory(keepersDir);

                string destFile = Path.Combine(keepersDir, Path.GetFileName(srcFile));
                if (isEditedDirty && currentBitmap != null)
                {
                    SaveBitmapToDisk(destFile, currentBitmap, Path.GetExtension(destFile), 95L, false);
                }
                else
                {
                    File.Copy(srcFile, destFile, true);
                }
                ShowToast("★ Copied to Keepers\\ folder! (Right-click ★ Keep to open folder)");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not copy to Keepers folder: " + ex.Message);
            }
        }

        private void OpenKeepersFolderInExplorer()
        {
            if (currentIndex < 0 || currentIndex >= imageFiles.Count) return;
            string folder = Path.GetDirectoryName(imageFiles[currentIndex]);
            string keepersDir = Path.Combine(folder, "Keepers");
            if (!Directory.Exists(keepersDir))
                Directory.CreateDirectory(keepersDir);
            try { Process.Start("explorer.exe", "\"" + keepersDir + "\""); } catch { }
        }

        private void RenameCurrentFilePrompt()
        {
            if (currentIndex < 0 || currentIndex >= imageFiles.Count) return;
            string oldPath = imageFiles[currentIndex];
            string dir = Path.GetDirectoryName(oldPath);
            string oldNameNoExt = Path.GetFileNameWithoutExtension(oldPath);
            string ext = Path.GetExtension(oldPath);

            using (Form dlg = new Form())
            {
                dlg.Text = "Rename Photo";
                dlg.Size = new Size(440, 165);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = Color.FromArgb(30, 30, 35);
                dlg.ForeColor = Color.White;

                Label lbl = new Label();
                lbl.Text = "New Filename (extension " + ext + " is kept automatically):";
                lbl.AutoSize = true;
                lbl.Location = new Point(16, 16);
                lbl.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

                TextBox tb = new TextBox();
                tb.Text = oldNameNoExt;
                tb.Location = new Point(16, 44);
                tb.Width = 390;
                tb.Font = new Font("Segoe UI", 10.5f, FontStyle.Regular);
                tb.BackColor = Color.FromArgb(18, 18, 22);
                tb.ForeColor = Color.White;
                tb.BorderStyle = BorderStyle.FixedSingle;

                Button btnOk = CreateButton("Rename", 100, Color.FromArgb(22, 163, 74));
                btnOk.Location = new Point(195, 82);
                btnOk.DialogResult = DialogResult.OK;

                Button btnCancel = CreateButton("Cancel", 100, Color.FromArgb(63, 63, 70));
                btnCancel.Location = new Point(306, 82);
                btnCancel.DialogResult = DialogResult.Cancel;

                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCancel;
                dlg.Controls.Add(lbl);
                dlg.Controls.Add(tb);
                dlg.Controls.Add(btnOk);
                dlg.Controls.Add(btnCancel);

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    string newBase = tb.Text.Trim();
                    if (string.IsNullOrEmpty(newBase) || string.Equals(newBase, oldNameNoExt, StringComparison.Ordinal))
                        return;

                    string newPath = Path.Combine(dir, newBase + ext);
                    if (File.Exists(newPath) && !string.Equals(oldPath, newPath, StringComparison.OrdinalIgnoreCase))
                    {
                        MessageBox.Show("A file with that name already exists.");
                        return;
                    }
                    try
                    {
                        File.Move(oldPath, newPath);
                        ReplacePathInLists(oldPath, newPath);
                        RefreshCurrentFileInfoOnly();
                        filmstrip.Invalidate();
                        ShowToast("Renamed to " + Path.GetFileName(newPath));
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Rename failed: " + ex.Message);
                    }
                }
            }
        }

        private void ReplacePathInLists(string oldPath, string newPath)
        {
            if (currentIndex >= 0 && currentIndex < imageFiles.Count)
                imageFiles[currentIndex] = newPath;
            int allIdx = allFolderFiles.FindIndex(delegate(string s) { return string.Equals(s, oldPath, StringComparison.OrdinalIgnoreCase); });
            if (allIdx >= 0) allFolderFiles[allIdx] = newPath;

            lock (thumbLock)
            {
                Bitmap b;
                if (thumbCache.TryGetValue(oldPath, out b))
                {
                    thumbCache.Remove(oldPath);
                    thumbCache[newPath] = b;
                }
            }
            lock (metaLock)
            {
                string m;
                if (searchCache.TryGetValue(oldPath, out m))
                {
                    searchCache.Remove(oldPath);
                    searchCache[newPath] = m + " " + Path.GetFileName(newPath).ToLowerInvariant();
                }
            }
        }

        private void ToggleCropMode()
        {
            if (currentBitmap == null) return;
            if (isSplitAB) ExitSplitABMode();
            if (isInpaintMode) ExitInpaintMode();

            if (isCropMode)
            {
                ExitCropMode();
                return;
            }
            isCropMode = true;
            activeDragMode = DragBoxMode.None;
            cropRectImg = new Rectangle(
                currentBitmap.Width / 8,
                currentBitmap.Height / 8,
                Math.Max(16, (currentBitmap.Width * 3) / 4),
                Math.Max(16, (currentBitmap.Height * 3) / 4)
            );
            ApplyAspectRatioToCropBox();

            btnCropMode.BackColor = Color.FromArgb(202, 138, 4);
            btnApplyCrop.Visible = true;
            btnCancelCrop.Visible = true;
            lblEditHint.Text = "CROP: Drag handles/sides to resize, drag inside to move, Enter = Apply, Esc = Cancel";
            canvas.Cursor = Cursors.Cross;
            canvas.Invalidate();
        }

        private void ExitCropMode()
        {
            isCropMode = false;
            activeDragMode = DragBoxMode.None;
            cropRectImg = Rectangle.Empty;
            btnCropMode.BackColor = Color.FromArgb(51, 65, 85);
            btnApplyCrop.Visible = false;
            btnCancelCrop.Visible = false;
            UpdateDirtyStateUI();
            canvas.Cursor = Cursors.Default;
            canvas.Invalidate();
        }

        private double GetSelectedAspectRatio()
        {
            int idx = cbCropRatio.SelectedIndex;
            if (idx == 1) return 1.0;
            if (idx == 2) return 16.0 / 9.0;
            if (idx == 3) return 9.0 / 16.0;
            if (idx == 4) return 4.0 / 5.0;
            if (idx == 5) return 3.0 / 2.0;
            if (idx == 6) return 21.0 / 9.0;
            return 0.0;
        }

        private void ApplyAspectRatioToCropBox()
        {
            if (currentBitmap == null || cropRectImg.Width <= 0 || cropRectImg.Height <= 0) return;
            double targetRatio = GetSelectedAspectRatio();
            if (targetRatio <= 0.0) return;

            int newH = (int)Math.Round(cropRectImg.Width / targetRatio);
            if (newH > currentBitmap.Height)
            {
                newH = currentBitmap.Height;
                cropRectImg.Width = (int)Math.Round(newH * targetRatio);
            }
            cropRectImg.Height = Math.Max(8, newH);
            cropRectImg.Y = ClampInt(cropRectImg.Y, 0, Math.Max(0, currentBitmap.Height - cropRectImg.Height));
            cropRectImg.X = ClampInt(cropRectImg.X, 0, Math.Max(0, currentBitmap.Width - cropRectImg.Width));
        }

        private DragBoxMode HitTestBoxHandles(Rectangle activeRect, Point mousePt, out Cursor suggestedCursor)
        {
            suggestedCursor = Cursors.Cross;
            if (currentBitmap == null || activeRect.Width <= 0 || activeRect.Height <= 0)
                return DragBoxMode.CreateNew;

            float left = panX + activeRect.X * zoom;
            float top = panY + activeRect.Y * zoom;
            float right = panX + (activeRect.X + activeRect.Width) * zoom;
            float bottom = panY + (activeRect.Y + activeRect.Height) * zoom;

            float tol = 11f;

            if (Math.Abs(mousePt.X - left) <= tol && Math.Abs(mousePt.Y - top) <= tol)
            {
                suggestedCursor = Cursors.SizeNWSE;
                return DragBoxMode.HandleNW;
            }
            if (Math.Abs(mousePt.X - right) <= tol && Math.Abs(mousePt.Y - top) <= tol)
            {
                suggestedCursor = Cursors.SizeNESW;
                return DragBoxMode.HandleNE;
            }
            if (Math.Abs(mousePt.X - left) <= tol && Math.Abs(mousePt.Y - bottom) <= tol)
            {
                suggestedCursor = Cursors.SizeNESW;
                return DragBoxMode.HandleSW;
            }
            if (Math.Abs(mousePt.X - right) <= tol && Math.Abs(mousePt.Y - bottom) <= tol)
            {
                suggestedCursor = Cursors.SizeNWSE;
                return DragBoxMode.HandleSE;
            }

            if (Math.Abs(mousePt.Y - top) <= tol && mousePt.X >= left - tol && mousePt.X <= right + tol)
            {
                suggestedCursor = Cursors.SizeNS;
                return DragBoxMode.HandleN;
            }
            if (Math.Abs(mousePt.Y - bottom) <= tol && mousePt.X >= left - tol && mousePt.X <= right + tol)
            {
                suggestedCursor = Cursors.SizeNS;
                return DragBoxMode.HandleS;
            }
            if (Math.Abs(mousePt.X - left) <= tol && mousePt.Y >= top - tol && mousePt.Y <= bottom + tol)
            {
                suggestedCursor = Cursors.SizeWE;
                return DragBoxMode.HandleW;
            }
            if (Math.Abs(mousePt.X - right) <= tol && mousePt.Y >= top - tol && mousePt.Y <= bottom + tol)
            {
                suggestedCursor = Cursors.SizeWE;
                return DragBoxMode.HandleE;
            }

            if (mousePt.X > left && mousePt.X < right && mousePt.Y > top && mousePt.Y < bottom)
            {
                suggestedCursor = Cursors.SizeAll;
                return DragBoxMode.MoveBox;
            }

            suggestedCursor = Cursors.Cross;
            return DragBoxMode.CreateNew;
        }

        private void ApplyActiveCrop()
        {
            if (!isCropMode || currentBitmap == null) return;
            Rectangle r = Rectangle.Intersect(cropRectImg, new Rectangle(0, 0, currentBitmap.Width, currentBitmap.Height));
            if (r.Width < 4 || r.Height < 4)
            {
                ShowToast("Crop region is too small.");
                return;
            }
            try
            {
                Bitmap cropped = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(cropped))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(currentBitmap, new Rectangle(0, 0, r.Width, r.Height), r, GraphicsUnit.Pixel);
                }
                currentBitmap.Dispose();
                currentBitmap = cropped;
                isEditedDirty = true;
                ExitCropMode();
                FitImageToCanvas();
                RefreshCurrentFileInfoOnly();
                ShowToast(string.Format("Cropped to {0} x {1} px (Press Ctrl+S to save)", currentBitmap.Width, currentBitmap.Height));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Crop error: " + ex.Message);
            }
        }

        private void RotateOrFlipImage(RotateFlipType type, string actionMsg)
        {
            if (currentBitmap == null) return;
            if (isCropMode) ExitCropMode();
            if (isInpaintMode) ExitInpaintMode();
            currentBitmap.RotateFlip(type);
            isEditedDirty = true;
            UpdateDirtyStateUI();
            FitImageToCanvas();
            RefreshCurrentFileInfoOnly();
            ShowToast(actionMsg + " (Press Ctrl+S to save)");
        }

        private void RevertCurrentImage()
        {
            if (currentIndex < 0 || currentIndex >= imageFiles.Count) return;
            ExitCropMode();
            ExitInpaintMode();
            isEditedDirty = false;
            DisplayCurrentImage();
            ShowToast("Reverted to original disk file");
        }

        private void UpdateDirtyStateUI()
        {
            btnRevert.Enabled = isEditedDirty;
            if (!isCropMode && !isSplitAB && !isInpaintMode)
            {
                lblEditHint.Text = isEditedDirty ? "● Unsaved Edits (Ctrl+S to save)" : "";
            }
        }

        private PointF ScreenToImagePoint(Point screenPt, bool clampToImage)
        {
            float ix = (screenPt.X - panX) / zoom;
            float iy = (screenPt.Y - panY) / zoom;
            if (clampToImage && currentBitmap != null)
            {
                if (ix < 0) ix = 0;
                if (iy < 0) iy = 0;
                if (ix > currentBitmap.Width) ix = currentBitmap.Width;
                if (iy > currentBitmap.Height) iy = currentBitmap.Height;
            }
            return new PointF(ix, iy);
        }

        private int ClampInt(int val, int min, int max)
        {
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }

        private void SaveOverwriteCurrentFile()
        {
            if (currentBitmap == null || currentIndex < 0 || currentIndex >= imageFiles.Count) return;
            string path = imageFiles[currentIndex];
            try
            {
                SaveBitmapToDisk(path, currentBitmap, Path.GetExtension(path), 95L, false);
                currentOriginalBytes = File.ReadAllBytes(path);
                isEditedDirty = false;
                UpdateDirtyStateUI();
                InvalidateThumbnailForPath(path);
                RefreshCurrentFileInfoOnly();
                ShowToast("Saved changes to " + Path.GetFileName(path));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving file: " + ex.Message);
            }
        }

        private void StripMetadataFromCurrentFile()
        {
            if (currentBitmap == null || currentIndex < 0 || currentIndex >= imageFiles.Count) return;
            string path = imageFiles[currentIndex];
            try
            {
                SaveBitmapToDisk(path, currentBitmap, Path.GetExtension(path), 95L, true);
                currentOriginalBytes = File.ReadAllBytes(path);
                isEditedDirty = false;
                UpdateDirtyStateUI();
                lock (metaLock)
                {
                    searchCache[path] = Path.GetFileName(path).ToLowerInvariant();
                }
                ExtractAIMetadata(path, currentOriginalBytes);
                RefreshCurrentFileInfoOnly();
                ShowToast("🧹 Stripped all AI Prompts & EXIF metadata from file!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not strip metadata: " + ex.Message);
            }
        }

        private void InvalidateThumbnailForPath(string path)
        {
            lock (thumbLock)
            {
                Bitmap old;
                if (thumbCache.TryGetValue(path, out old))
                {
                    try { old.Dispose(); } catch { }
                    thumbCache.Remove(path);
                }
            }
            filmstrip.Invalidate();
        }

        private byte[] EncodeBitmapToBytes(Bitmap srcBmp, string ext, long jpegQuality, double scaleFactor, bool stripMetadata)
        {
            ext = ext.ToLowerInvariant();
            int targetW = Math.Max(1, (int)Math.Round(srcBmp.Width * scaleFactor));
            int targetH = Math.Max(1, (int)Math.Round(srcBmp.Height * scaleFactor));

            using (Bitmap workBmp = new Bitmap(targetW, targetH, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(workBmp))
                {
                    g.Clear(Color.Black);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.DrawImage(srcBmp, new Rectangle(0, 0, targetW, targetH));
                }

                using (MemoryStream ms = new MemoryStream())
                {
                    if (ext == ".jpg" || ext == ".jpeg")
                    {
                        ImageCodecInfo jpgEncoder = GetEncoderInfo("image/jpeg");
                        if (jpgEncoder != null)
                        {
                            EncoderParameters ep = new EncoderParameters(1);
                            ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, jpegQuality);
                            workBmp.Save(ms, jpgEncoder, ep);
                        }
                        else
                        {
                            workBmp.Save(ms, ImageFormat.Jpeg);
                        }
                        return ms.ToArray();
                    }
                    else if (ext == ".bmp")
                    {
                        workBmp.Save(ms, ImageFormat.Bmp);
                        return ms.ToArray();
                    }
                    else if (ext == ".tif" || ext == ".tiff")
                    {
                        workBmp.Save(ms, ImageFormat.Tiff);
                        return ms.ToArray();
                    }
                    else
                    {
                        using (Bitmap pngBmp = new Bitmap(targetW, targetH, PixelFormat.Format32bppArgb))
                        {
                            using (Graphics g2 = Graphics.FromImage(pngBmp))
                            {
                                g2.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                g2.DrawImage(srcBmp, new Rectangle(0, 0, targetW, targetH));
                            }
                            pngBmp.Save(ms, ImageFormat.Png);
                        }
                        byte[] cleanPng = ms.ToArray();
                        if (!stripMetadata && currentOriginalBytes != null)
                        {
                            return InjectPngMetadataChunks(cleanPng, currentOriginalBytes);
                        }
                        return cleanPng;
                    }
                }
            }
        }

        private void SaveBitmapToDisk(string destPath, Bitmap bmp, string ext, long jpegQuality, bool stripMetadata)
        {
            byte[] encoded = EncodeBitmapToBytes(bmp, ext, jpegQuality, 1.0, stripMetadata);
            File.WriteAllBytes(destPath, encoded);
        }

        private byte[] InjectPngMetadataChunks(byte[] cleanPng, byte[] originalPng)
        {
            try
            {
                if (originalPng == null || originalPng.Length < 8 || cleanPng.Length < 12) return cleanPng;
                if (originalPng[0] != 137 || originalPng[1] != 80 || originalPng[2] != 78 || originalPng[3] != 71)
                    return cleanPng;

                List<byte[]> rawTextChunks = new List<byte[]>();
                int pos = 8;
                while (pos + 8 <= originalPng.Length)
                {
                    int len = (originalPng[pos] << 24) | (originalPng[pos + 1] << 16) | (originalPng[pos + 2] << 8) | originalPng[pos + 3];
                    string type = Encoding.ASCII.GetString(originalPng, pos + 4, 4);
                    int fullChunkLen = 8 + len + 4;
                    if (len < 0 || pos + fullChunkLen > originalPng.Length) break;

                    if (type == "tEXt" || type == "iTXt" || type == "zTXt")
                    {
                        byte[] chunkCopy = new byte[fullChunkLen];
                        Buffer.BlockCopy(originalPng, pos, chunkCopy, 0, fullChunkLen);
                        rawTextChunks.Add(chunkCopy);
                    }
                    pos += fullChunkLen;
                    if (type == "IEND") break;
                }

                if (rawTextChunks.Count == 0) return cleanPng;

                int iendPos = cleanPng.Length - 12;
                using (MemoryStream ms = new MemoryStream())
                {
                    ms.Write(cleanPng, 0, iendPos);
                    for (int i = 0; i < rawTextChunks.Count; i++)
                    {
                        ms.Write(rawTextChunks[i], 0, rawTextChunks[i].Length);
                    }
                    ms.Write(cleanPng, iendPos, 12);
                    return ms.ToArray();
                }
            }
            catch
            {
                return cleanPng;
            }
        }

        private ImageCodecInfo GetEncoderInfo(string mimeType)
        {
            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();
            for (int i = 0; i < codecs.Length; i++)
            {
                if (string.Equals(codecs[i].MimeType, mimeType, StringComparison.OrdinalIgnoreCase))
                    return codecs[i];
            }
            return null;
        }

        private void OpenExportCompressDialog()
        {
            if (currentBitmap == null || currentIndex < 0 || currentIndex >= imageFiles.Count) return;
            string currentPath = imageFiles[currentIndex];
            long origFileBytes = (currentOriginalBytes != null) ? currentOriginalBytes.Length : new FileInfo(currentPath).Length;

            using (Form dlg = new Form())
            {
                dlg.Text = "Export, Convert Format & Decrease File Size";
                dlg.Size = new Size(520, 390);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = Color.FromArgb(28, 28, 33);
                dlg.ForeColor = Color.White;

                Font boldF = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                Font regF = new Font("Segoe UI", 9.5f, FontStyle.Regular);

                Label lblFmt = new Label();
                lblFmt.Text = "Target Image Format:";
                lblFmt.Font = boldF;
                lblFmt.AutoSize = true;
                lblFmt.Location = new Point(20, 20);

                ComboBox cbFormat = new ComboBox();
                cbFormat.DropDownStyle = ComboBoxStyle.DropDownList;
                cbFormat.Font = regF;
                cbFormat.Location = new Point(210, 17);
                cbFormat.Width = 270;
                cbFormat.Items.Add("JPEG (.jpg) - Best for Small File Size");
                cbFormat.Items.Add("PNG (.png) - Lossless Quality");
                cbFormat.Items.Add("BMP (.bmp) - Uncompressed");
                cbFormat.Items.Add("TIFF (.tif) - Archival");
                cbFormat.SelectedIndex = 0;

                Label lblQual = new Label();
                lblQual.Text = "JPEG Quality (85%):";
                lblQual.Font = boldF;
                lblQual.AutoSize = true;
                lblQual.Location = new Point(20, 65);

                TrackBar tbQuality = new TrackBar();
                tbQuality.Minimum = 10;
                tbQuality.Maximum = 100;
                tbQuality.Value = 85;
                tbQuality.TickFrequency = 10;
                tbQuality.Location = new Point(205, 58);
                tbQuality.Width = 280;

                Label lblScale = new Label();
                lblScale.Text = "Resolution Scale:";
                lblScale.Font = boldF;
                lblScale.AutoSize = true;
                lblScale.Location = new Point(20, 118);

                ComboBox cbScale = new ComboBox();
                cbScale.DropDownStyle = ComboBoxStyle.DropDownList;
                cbScale.Font = regF;
                cbScale.Location = new Point(210, 114);
                cbScale.Width = 270;
                cbScale.Items.Add("100% (" + currentBitmap.Width + " x " + currentBitmap.Height + " px)");
                cbScale.Items.Add("75% (" + (int)(currentBitmap.Width * 0.75) + " x " + (int)(currentBitmap.Height * 0.75) + " px)");
                cbScale.Items.Add("50% (" + (int)(currentBitmap.Width * 0.50) + " x " + (int)(currentBitmap.Height * 0.50) + " px)");
                cbScale.Items.Add("25% (" + (int)(currentBitmap.Width * 0.25) + " x " + (int)(currentBitmap.Height * 0.25) + " px)");
                cbScale.SelectedIndex = 0;

                CheckBox chkStrip = new CheckBox();
                chkStrip.Text = "Strip all AI Prompts, Workflows & EXIF Metadata";
                chkStrip.Font = boldF;
                chkStrip.ForeColor = Color.FromArgb(248, 113, 113);
                chkStrip.AutoSize = true;
                chkStrip.Checked = false;
                chkStrip.Location = new Point(20, 162);

                Label lblPreviewBox = new Label();
                lblPreviewBox.Font = new Font("Consolas", 10f, FontStyle.Bold);
                lblPreviewBox.BackColor = Color.FromArgb(18, 18, 22);
                lblPreviewBox.ForeColor = Color.FromArgb(74, 222, 128);
                lblPreviewBox.BorderStyle = BorderStyle.FixedSingle;
                lblPreviewBox.Location = new Point(20, 200);
                lblPreviewBox.Size = new Size(460, 74);
                lblPreviewBox.Padding = new Padding(10);

                byte[] latestPreviewBytes = null;
                string selectedExt = ".jpg";

                MethodInvoker updatePreview = delegate {
                    int fmtIdx = cbFormat.SelectedIndex;
                    selectedExt = (fmtIdx == 0) ? ".jpg" : (fmtIdx == 1) ? ".png" : (fmtIdx == 2) ? ".bmp" : ".tif";
                    tbQuality.Enabled = (fmtIdx == 0);
                    lblQual.Text = (fmtIdx == 0) ? string.Format("JPEG Quality ({0}%):", tbQuality.Value) : "JPEG Quality (N/A):";

                    double scale = (cbScale.SelectedIndex == 1) ? 0.75 : (cbScale.SelectedIndex == 2) ? 0.50 : (cbScale.SelectedIndex == 3) ? 0.25 : 1.0;
                    latestPreviewBytes = EncodeBitmapToBytes(currentBitmap, selectedExt, (long)tbQuality.Value, scale, chkStrip.Checked);

                    double ratio = (origFileBytes > 0) ? (100.0 - (latestPreviewBytes.Length * 100.0 / origFileBytes)) : 0.0;
                    string diffText = (ratio >= 0)
                        ? string.Format("Reduced by {0:0.0}%", ratio)
                        : string.Format("Increased by {0:0.0}%", -ratio);

                    lblPreviewBox.Text = string.Format(
                        "Current File:  {0}\r\nNew Output:    {1}  ({2})",
                        FormatBytes(origFileBytes),
                        FormatBytes(latestPreviewBytes.Length),
                        diffText
                    );
                };

                cbFormat.SelectedIndexChanged += delegate { updatePreview(); };
                tbQuality.ValueChanged += delegate { updatePreview(); };
                cbScale.SelectedIndexChanged += delegate { updatePreview(); };
                chkStrip.CheckedChanged += delegate { updatePreview(); };
                updatePreview();

                Button btnSaveNew = CreateButton("Save As New File...", 165, Color.FromArgb(37, 99, 235));
                btnSaveNew.Location = new Point(20, 294);
                btnSaveNew.Height = 38;
                btnSaveNew.Click += delegate {
                    using (SaveFileDialog sfd = new SaveFileDialog())
                    {
                        sfd.InitialDirectory = Path.GetDirectoryName(currentPath);
                        sfd.FileName = Path.GetFileNameWithoutExtension(currentPath) + "_export" + selectedExt;
                        sfd.Filter = "Image (*" + selectedExt + ")|*" + selectedExt + "|All Files|*.*";
                        if (sfd.ShowDialog(dlg) == DialogResult.OK)
                        {
                            File.WriteAllBytes(sfd.FileName, latestPreviewBytes);
                            if (string.Equals(Path.GetDirectoryName(sfd.FileName), Path.GetDirectoryName(currentPath), StringComparison.OrdinalIgnoreCase))
                            {
                                if (!allFolderFiles.Contains(sfd.FileName))
                                {
                                    allFolderFiles.Add(sfd.FileName);
                                    imageFiles.Insert(currentIndex + 1, sfd.FileName);
                                    UpdateFilmstripScrollbar();
                                    filmstrip.Invalidate();
                                }
                            }
                            ShowToast("Saved new file: " + Path.GetFileName(sfd.FileName));
                            dlg.Close();
                        }
                    }
                };

                Button btnReplaceOrig = CreateButton("Replace Current File", 170, Color.FromArgb(21, 128, 61));
                btnReplaceOrig.Location = new Point(195, 294);
                btnReplaceOrig.Height = 38;
                btnReplaceOrig.Click += delegate {
                    string newPath = Path.ChangeExtension(currentPath, selectedExt);
                    File.WriteAllBytes(newPath, latestPreviewBytes);
                    if (!string.Equals(currentPath, newPath, StringComparison.OrdinalIgnoreCase) && File.Exists(currentPath))
                    {
                        try { FileSystem.DeleteFile(currentPath, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin); } catch { }
                        ReplacePathInLists(currentPath, newPath);
                    }
                    InvalidateThumbnailForPath(newPath);
                    isEditedDirty = false;
                    DisplayCurrentImage();
                    ShowToast("Replaced with " + Path.GetFileName(newPath) + " (" + FormatBytes(latestPreviewBytes.Length) + ")");
                    dlg.Close();
                };

                Button btnCancel = CreateButton("Cancel", 105, Color.FromArgb(63, 63, 70));
                btnCancel.Location = new Point(375, 294);
                btnCancel.Height = 38;
                btnCancel.Click += delegate { dlg.Close(); };

                dlg.Controls.Add(lblFmt);
                dlg.Controls.Add(cbFormat);
                dlg.Controls.Add(lblQual);
                dlg.Controls.Add(tbQuality);
                dlg.Controls.Add(lblScale);
                dlg.Controls.Add(cbScale);
                dlg.Controls.Add(chkStrip);
                dlg.Controls.Add(lblPreviewBox);
                dlg.Controls.Add(btnSaveNew);
                dlg.Controls.Add(btnReplaceOrig);
                dlg.Controls.Add(btnCancel);

                dlg.ShowDialog(this);
            }
        }
// PART_2_V385
        private void Canvas_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(canvas.BackColor);

            if (currentBitmap == null)
            {
                string hint = (allFolderFiles.Count > 0 && imageFiles.Count == 0)
                    ? string.Format("No photos match: \"{0}\"\n\nPress Esc or click X to show all {1} photos.", txtSearch.Text, allFolderFiles.Count)
                    : "Drag & Drop any Image or Folder here (or press F to browse folders)\n\n" +
                      "• Mouse Wheel: Zoom In / Out at Cursor\n" +
                      "• Left-Click + Drag on Photo: Grab & Pan Image Around\n" +
                      "• 🧹 Inpaint (W): Erase watermarks and logos directly on canvas\n" +
                      "• ⚖ A/B Split (Tab): Side-by-side comparison (auto-matches different resolutions)\n" +
                      "• 🔍 Search (Ctrl+F): Filter by prompt, model, seed, or filename\n" +
                      "• Crop Presets (C): Freeform, 1:1, 16:9, 9:16, 4:5, 3:2, 21:9\n" +
                      "• Share: Drag any thumbnail, right-click drag the photo, or drag '⇪ Drag to Share'";
                using (Font f = new Font("Segoe UI", 11.5f, FontStyle.Regular))
                using (Brush b = new SolidBrush(Color.FromArgb(145, 145, 160)))
                {
                    SizeF sz = g.MeasureString(hint, f);
                    g.DrawString(hint, f, b, (canvas.Width - sz.Width) / 2f, (canvas.Height - sz.Height) / 2f);
                }
                return;
            }

            if (zoom >= 3.0f)
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
            }
            else
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
            }

            float drawW = currentBitmap.Width * zoom;
            float drawH = currentBitmap.Height * zoom;
            RectangleF imgScreenRect = new RectangleF(panX, panY, drawW, drawH);

            if (isSplitAB && bitmapB != null)
            {
                float splitX = canvas.Width * splitFraction;

                RectangleF leftClip = new RectangleF(0, 0, splitX, canvas.Height);
                g.SetClip(leftClip);
                g.DrawImage(currentBitmap, imgScreenRect);

                RectangleF rightClip = new RectangleF(splitX, 0, canvas.Width - splitX, canvas.Height);
                g.SetClip(rightClip);

                float matchScale = (float)currentBitmap.Width / (float)bitmapB.Width;
                float effectiveZoomB = zoom * matchScale;
                if (effectiveZoomB >= 3.0f)
                {
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                }
                else
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                }

                float drawBW = bitmapB.Width * effectiveZoomB;
                float drawBH = bitmapB.Height * effectiveZoomB;
                float drawBY = panY + (drawH - drawBH) / 2f;
                g.DrawImage(bitmapB, new RectangleF(panX, drawBY, drawBW, drawBH));
                g.ResetClip();

                using (Pen curtainPen = new Pen(Color.FromArgb(244, 63, 94), 2.5f))
                {
                    g.DrawLine(curtainPen, splitX, 0, splitX, canvas.Height);
                }

                using (Font badgeFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                using (Brush aBg = new SolidBrush(Color.FromArgb(220, 15, 23, 42)))
                using (Brush aFg = new SolidBrush(Color.FromArgb(56, 189, 248)))
                using (Brush bFg = new SolidBrush(Color.FromArgb(244, 63, 94)))
                {
                    string labelA = string.Format("IMAGE A ({0}x{1}): {2}",
                        currentBitmap.Width, currentBitmap.Height, Path.GetFileName(imageFiles[currentIndex]));
                    string labelB = string.Format("IMAGE B ({0}x{1} - Matched): {2}",
                        bitmapB.Width, bitmapB.Height, Path.GetFileName(imageFiles[indexB]));

                    SizeF szA = g.MeasureString(labelA, badgeFont);
                    g.FillRectangle(aBg, 14, 14, szA.Width + 12, szA.Height + 4);
                    g.DrawString(labelA, badgeFont, aFg, 20, 16);

                    SizeF szB = g.MeasureString(labelB, badgeFont);
                    float bx = Math.Max(splitX + 10, canvas.Width - szB.Width - 24);
                    g.FillRectangle(aBg, bx, 14, szB.Width + 12, szB.Height + 4);
                    g.DrawString(labelB, badgeFont, bFg, bx + 6, 16);
                }
                return;
            }

            g.DrawImage(currentBitmap, imgScreenRect);

            if (isInpaintMode && inpaintRectImg.Width > 0 && inpaintRectImg.Height > 0)
            {
                RenderInteractiveOverlayBox(g, imgScreenRect, inpaintRectImg, Color.FromArgb(192, 132, 252),
                    string.Format("Inpaint Selection: {0} x {1} px  (Enter = Erase, Esc = Cancel)", inpaintRectImg.Width, inpaintRectImg.Height));
            }

            if (isCropMode && cropRectImg.Width > 0 && cropRectImg.Height > 0)
            {
                string ratioName = cbCropRatio.SelectedItem.ToString();
                RenderInteractiveOverlayBox(g, imgScreenRect, cropRectImg, Color.FromArgb(56, 189, 248),
                    string.Format("Crop: {0} x {1} px [{2}]  (Enter = Apply)", cropRectImg.Width, cropRectImg.Height, ratioName));
            }
        }

        private void RenderInteractiveOverlayBox(Graphics g, RectangleF imgScreenRect, Rectangle boxRect, Color themeColor, string labelText)
        {
            float cx = panX + boxRect.X * zoom;
            float cy = panY + boxRect.Y * zoom;
            float cw = boxRect.Width * zoom;
            float ch = boxRect.Height * zoom;
            RectangleF screenRect = new RectangleF(cx, cy, cw, ch);

            using (Region dimRegion = new Region(imgScreenRect))
            {
                dimRegion.Exclude(screenRect);
                using (Brush dimBrush = new SolidBrush(Color.FromArgb(155, 0, 0, 0)))
                {
                    g.FillRegion(dimBrush, dimRegion);
                }
            }

            using (Pen borderPen = new Pen(themeColor, 2f))
            {
                g.DrawRectangle(borderPen, cx, cy, cw, ch);
            }

            PointF[] handleCenters = new PointF[]
            {
                new PointF(cx, cy), new PointF(cx + cw * 0.5f, cy), new PointF(cx + cw, cy),
                new PointF(cx, cy + ch * 0.5f), new PointF(cx + cw, cy + ch * 0.5f),
                new PointF(cx, cy + ch), new PointF(cx + cw * 0.5f, cy + ch), new PointF(cx + cw, cy + ch)
            };

            float hs = 5f;
            using (Brush handleFill = new SolidBrush(Color.White))
            using (Pen handleOutline = new Pen(Color.FromArgb(15, 23, 42), 2f))
            {
                for (int i = 0; i < handleCenters.Length; i++)
                {
                    RectangleF hr = new RectangleF(handleCenters[i].X - hs, handleCenters[i].Y - hs, hs * 2f, hs * 2f);
                    g.FillRectangle(handleFill, hr);
                    g.DrawRectangle(handleOutline, hr.X, hr.Y, hr.Width, hr.Height);
                }
            }

            using (Font badgeFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (Brush badgeBg = new SolidBrush(Color.FromArgb(220, 15, 23, 42)))
            using (Brush badgeFg = new SolidBrush(themeColor))
            {
                SizeF lsz = g.MeasureString(labelText, badgeFont);
                float bx = Math.Max(6, cx);
                float by = (cy - lsz.Height - 12 > 6) ? (cy - lsz.Height - 10) : (cy + 8);
                g.FillRectangle(badgeBg, bx, by, lsz.Width + 12, lsz.Height + 4);
                g.DrawString(labelText, badgeFont, badgeFg, bx + 6, by + 2);
            }
        }

        private void Canvas_MouseWheel(object sender, MouseEventArgs e)
        {
            if (currentBitmap == null) return;

            float imgX = (e.X - panX) / zoom;
            float imgY = (e.Y - panY) / zoom;

            float factor = (e.Delta > 0) ? 1.18f : (1.0f / 1.18f);
            float newZoom = zoom * factor;
            if (newZoom < 0.02f) newZoom = 0.02f;
            if (newZoom > 64.0f) newZoom = 64.0f;

            zoom = newZoom;
            panX = e.X - (imgX * zoom);
            panY = e.Y - (imgY * zoom);

            UpdateZoomLabel();
            canvas.Invalidate();
        }

        private void Canvas_MouseDown(object sender, MouseEventArgs e)
        {
            canvas.Focus();
            if (currentBitmap == null) return;

            if (isSplitAB)
            {
                float splitX = canvas.Width * splitFraction;
                if (Math.Abs(e.X - splitX) < 10)
                {
                    isDraggingSplitter = true;
                    return;
                }
            }

            if ((isCropMode || isInpaintMode) && e.Button == MouseButtons.Left)
            {
                Rectangle activeRect = isInpaintMode ? inpaintRectImg : cropRectImg;
                Cursor hitCur;
                activeDragMode = HitTestBoxHandles(activeRect, e.Location, out hitCur);
                canvas.Cursor = hitCur;
                dragStartRect = activeRect;

                if (activeDragMode == DragBoxMode.CreateNew)
                {
                    dragStartImgPt = ScreenToImagePoint(e.Location, true);
                    Rectangle initialBox = new Rectangle((int)dragStartImgPt.X, (int)dragStartImgPt.Y, 1, 1);
                    if (isInpaintMode) inpaintRectImg = initialBox;
                    else cropRectImg = initialBox;
                }
                else
                {
                    dragStartImgPt = ScreenToImagePoint(e.Location, false);
                }
                canvas.Invalidate();
                return;
            }

            if (e.Button == MouseButtons.Left)
            {
                isPanning = true;
                panStartMouse = e.Location;
                panStartOffset = new PointF(panX, panY);
                canvas.Cursor = Cursors.SizeAll;
            }
            else if (e.Button == MouseButtons.Right)
            {
                if (isCropMode || isInpaintMode)
                {
                    isPanning = true;
                    panStartMouse = e.Location;
                    panStartOffset = new PointF(panX, panY);
                    canvas.Cursor = Cursors.SizeAll;
                }
                else
                {
                    rightClickPendingDrag = true;
                    rightClickStartPt = e.Location;
                }
            }
            else if (e.Button == MouseButtons.Middle)
            {
                ToggleFitOr100(e.Location);
            }
            else if (e.Button == MouseButtons.XButton1)
            {
                Navigate(-1);
            }
            else if (e.Button == MouseButtons.XButton2)
            {
                Navigate(1);
            }
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (isSplitAB)
            {
                float splitX = canvas.Width * splitFraction;
                if (isDraggingSplitter && e.Button == MouseButtons.Left)
                {
                    splitFraction = Math.Max(0.05f, Math.Min(0.95f, (float)e.X / canvas.Width));
                    canvas.Invalidate();
                    return;
                }
                else if (Math.Abs(e.X - splitX) < 10 && !isPanning)
                {
                    canvas.Cursor = Cursors.VSplit;
                }
                else if (!isPanning)
                {
                    canvas.Cursor = Cursors.Default;
                }
            }

            if (rightClickPendingDrag && e.Button == MouseButtons.Right)
            {
                if (Math.Abs(e.X - rightClickStartPt.X) > 5 || Math.Abs(e.Y - rightClickStartPt.Y) > 5)
                {
                    rightClickPendingDrag = false;
                    StartExternalFileDrag(GetActiveFileForSharing());
                    return;
                }
            }

            if ((isCropMode || isInpaintMode) && currentBitmap != null)
            {
                if (activeDragMode != DragBoxMode.None && e.Button == MouseButtons.Left)
                {
                    double ratio = isCropMode ? GetSelectedAspectRatio() : 0.0;

                    if (activeDragMode == DragBoxMode.CreateNew)
                    {
                        PointF curPt = ScreenToImagePoint(e.Location, true);
                        int x1 = (int)Math.Min(dragStartImgPt.X, curPt.X);
                        int y1 = (int)Math.Min(dragStartImgPt.Y, curPt.Y);
                        int x2 = (int)Math.Max(dragStartImgPt.X, curPt.X);
                        int y2 = (int)Math.Max(dragStartImgPt.Y, curPt.Y);
                        int w = Math.Max(4, x2 - x1);
                        int h = Math.Max(4, y2 - y1);
                        if (ratio > 0.0) h = (int)Math.Round(w / ratio);

                        Rectangle newBox = new Rectangle(x1, y1, w, h);
                        if (isInpaintMode) inpaintRectImg = newBox;
                        else cropRectImg = newBox;
                    }
                    else
                    {
                        PointF curPt = ScreenToImagePoint(e.Location, false);
                        int dx = (int)Math.Round(curPt.X - dragStartImgPt.X);
                        int dy = (int)Math.Round(curPt.Y - dragStartImgPt.Y);

                        int left = dragStartRect.Left;
                        int top = dragStartRect.Top;
                        int right = dragStartRect.Right;
                        int bottom = dragStartRect.Bottom;
                        int minSize = 6;

                        if (activeDragMode == DragBoxMode.MoveBox)
                        {
                            int w = dragStartRect.Width;
                            int h = dragStartRect.Height;
                            int nx = ClampInt(left + dx, 0, Math.Max(0, currentBitmap.Width - w));
                            int ny = ClampInt(top + dy, 0, Math.Max(0, currentBitmap.Height - h));
                            Rectangle movedBox = new Rectangle(nx, ny, w, h);
                            if (isInpaintMode) inpaintRectImg = movedBox;
                            else cropRectImg = movedBox;
                        }
                        else
                        {
                            if (activeDragMode == DragBoxMode.HandleW || activeDragMode == DragBoxMode.HandleNW || activeDragMode == DragBoxMode.HandleSW)
                                left = ClampInt(left + dx, 0, right - minSize);

                            if (activeDragMode == DragBoxMode.HandleE || activeDragMode == DragBoxMode.HandleNE || activeDragMode == DragBoxMode.HandleSE)
                                right = ClampInt(right + dx, left + minSize, currentBitmap.Width);

                            if (activeDragMode == DragBoxMode.HandleN || activeDragMode == DragBoxMode.HandleNW || activeDragMode == DragBoxMode.HandleNE)
                                top = ClampInt(top + dy, 0, bottom - minSize);

                            if (activeDragMode == DragBoxMode.HandleS || activeDragMode == DragBoxMode.HandleSW || activeDragMode == DragBoxMode.HandleSE)
                                bottom = ClampInt(bottom + dy, top + minSize, currentBitmap.Height);

                            int nw = Math.Max(minSize, right - left);
                            int nh = Math.Max(minSize, bottom - top);
                            if (ratio > 0.0) nh = (int)Math.Round(nw / ratio);

                            Rectangle adjustedBox = new Rectangle(left, top, nw, nh);
                            if (isInpaintMode) inpaintRectImg = adjustedBox;
                            else cropRectImg = adjustedBox;
                        }
                    }
                    canvas.Invalidate();
                    return;
                }
                else if (e.Button == MouseButtons.None)
                {
                    Cursor hoverCursor;
                    Rectangle activeRect = isInpaintMode ? inpaintRectImg : cropRectImg;
                    HitTestBoxHandles(activeRect, e.Location, out hoverCursor);
                    canvas.Cursor = hoverCursor;
                }
            }

            if (isPanning && currentBitmap != null)
            {
                panX = panStartOffset.X + (e.X - panStartMouse.X);
                panY = panStartOffset.Y + (e.Y - panStartMouse.Y);
                canvas.Invalidate();
            }
        }

        private void Canvas_MouseUp(object sender, MouseEventArgs e)
        {
            isDraggingSplitter = false;
            rightClickPendingDrag = false;
            if (activeDragMode != DragBoxMode.None && e.Button == MouseButtons.Left)
            {
                activeDragMode = DragBoxMode.None;
                return;
            }
            if (isPanning)
            {
                isPanning = false;
                if (isCropMode || isInpaintMode)
                {
                    Cursor hoverCursor;
                    Rectangle activeRect = isInpaintMode ? inpaintRectImg : cropRectImg;
                    HitTestBoxHandles(activeRect, e.Location, out hoverCursor);
                    canvas.Cursor = hoverCursor;
                }
                else
                {
                    canvas.Cursor = Cursors.Default;
                }
            }
        }

        private void FitImageToCanvas()
        {
            if (currentBitmap == null) return;
            float availW = Math.Max(50, canvas.Width - 24);
            float availH = Math.Max(50, canvas.Height - 24);

            float scaleX = availW / (float)currentBitmap.Width;
            float scaleY = availH / (float)currentBitmap.Height;
            zoom = Math.Min(scaleX, scaleY);
            if (zoom > 1.0f) zoom = 1.0f;

            panX = (canvas.Width - (currentBitmap.Width * zoom)) / 2f;
            panY = (canvas.Height - (currentBitmap.Height * zoom)) / 2f;

            UpdateZoomLabel();
            canvas.Invalidate();
        }

        private void SetZoom100()
        {
            if (currentBitmap == null) return;
            ToggleFitOr100(new Point(canvas.Width / 2, canvas.Height / 2), true);
        }

        private void ToggleFitOr100(Point anchor, bool force100 = false)
        {
            if (currentBitmap == null) return;
            if (!force100 && Math.Abs(zoom - 1.0f) < 0.01f)
            {
                FitImageToCanvas();
            }
            else
            {
                float imgX = (anchor.X - panX) / zoom;
                float imgY = (anchor.Y - panY) / zoom;
                zoom = 1.0f;
                panX = anchor.X - imgX;
                panY = anchor.Y - imgY;
                UpdateZoomLabel();
                canvas.Invalidate();
            }
        }

        private void UpdateZoomLabel()
        {
            lblZoom.Text = string.Format("Zoom: {0:0}%", zoom * 100f);
        }

        private int GetFilmstripSlotSize(out int thumbBoxSize, out int availHeight)
        {
            availHeight = Math.Max(48, filmstrip.ClientSize.Height - filmScroll.Height);
            thumbBoxSize = Math.Max(36, availHeight - 28);
            return thumbBoxSize + 14;
        }

        private void UpdateFilmstripScrollbar()
        {
            int thumbBox, availH;
            int slotW = GetFilmstripSlotSize(out thumbBox, out availH);
            int totalW = Math.Max(0, imageFiles.Count * slotW + 12);
            int viewW = Math.Max(1, filmstrip.ClientSize.Width);

            if (totalW <= viewW)
            {
                filmScroll.Enabled = false;
                filmScroll.Value = 0;
                filmScroll.Maximum = 0;
            }
            else
            {
                filmScroll.Enabled = true;
                filmScroll.LargeChange = viewW;
                filmScroll.SmallChange = slotW;
                filmScroll.Maximum = totalW;
                if (filmScroll.Value > totalW - viewW)
                    filmScroll.Value = Math.Max(0, totalW - viewW);
            }
        }

        private void EnsureCurrentThumbVisible()
        {
            int activeIdx = isSplitAB ? indexB : currentIndex;
            if (activeIdx < 0 || activeIdx >= imageFiles.Count || !filmScroll.Enabled) return;
            int thumbBox, availH;
            int slotW = GetFilmstripSlotSize(out thumbBox, out availH);
            int itemLeft = 6 + activeIdx * slotW;
            int itemRight = itemLeft + slotW;
            int viewW = filmstrip.ClientSize.Width;

            int newScroll = filmScroll.Value;
            if (itemLeft < filmScroll.Value)
                newScroll = itemLeft - 8;
            else if (itemRight > filmScroll.Value + viewW)
                newScroll = itemRight - viewW + 8;

            int maxVal = Math.Max(0, filmScroll.Maximum - filmScroll.LargeChange + 1);
            if (newScroll < 0) newScroll = 0;
            if (newScroll > maxVal) newScroll = maxVal;
            filmScroll.Value = newScroll;
        }

        private void Filmstrip_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(filmstrip.BackColor);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (imageFiles.Count == 0)
            {
                using (Font f = new Font("Segoe UI", 9.5f, FontStyle.Italic))
                using (Brush b = new SolidBrush(Color.FromArgb(130, 130, 145)))
                {
                    string emptyMsg = (allFolderFiles.Count > 0)
                        ? "0 thumbnails match search filter \"" + txtSearch.Text + "\""
                        : "Filmstrip (Resize by dragging divider above | Left-Click + Drag any thumbnail to share)";
                    g.DrawString(emptyMsg, f, b, 14, 14);
                }
                return;
            }

            int thumbBox, availH;
            int slotW = GetFilmstripSlotSize(out thumbBox, out availH);
            int scrollX = filmScroll.Value;

            int firstIdx = Math.Max(0, (scrollX - 6) / slotW);
            int lastIdx = Math.Min(imageFiles.Count - 1, (scrollX + filmstrip.ClientSize.Width) / slotW + 1);

            using (Font nameFont = new Font("Segoe UI", 8f, FontStyle.Regular))
            using (Brush textBrush = new SolidBrush(Color.FromArgb(200, 200, 210)))
            using (Brush activeBg = new SolidBrush(Color.FromArgb(37, 99, 235)))
            using (Brush activeBGBg = new SolidBrush(Color.FromArgb(220, 38, 38)))
            using (Brush hoverBg = new SolidBrush(Color.FromArgb(42, 42, 50)))
            using (Brush cardBg = new SolidBrush(Color.FromArgb(30, 30, 35)))
            using (Pen activePen = new Pen(Color.FromArgb(96, 165, 250), 2.5f))
            using (Pen activeBPen = new Pen(Color.FromArgb(244, 63, 94), 2.5f))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Near;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;

                for (int i = firstIdx; i <= lastIdx; i++)
                {
                    string path = imageFiles[i];
                    int x = 6 + i * slotW - scrollX;
                    int y = 5;

                    Rectangle cardRect = new Rectangle(x, y, slotW - 6, availH - 8);
                    if (isSplitAB && i == indexB)
                    {
                        g.FillRectangle(activeBGBg, cardRect);
                        g.DrawRectangle(activeBPen, cardRect);
                    }
                    else if (i == currentIndex)
                    {
                        g.FillRectangle(activeBg, cardRect);
                        g.DrawRectangle(activePen, cardRect);
                    }
                    else if (i == hoveredThumbIndex)
                    {
                        g.FillRectangle(hoverBg, cardRect);
                    }
                    else
                    {
                        g.FillRectangle(cardBg, cardRect);
                    }

                    Rectangle imgBox = new Rectangle(x + 4, y + 4, thumbBox - 2, thumbBox - 2);
                    Bitmap thumb = GetOrQueueThumbnail(path);
                    if (thumb != null)
                    {
                        float scale = Math.Min((float)imgBox.Width / thumb.Width, (float)imgBox.Height / thumb.Height);
                        float dw = thumb.Width * scale;
                        float dh = thumb.Height * scale;
                        float dx = imgBox.X + (imgBox.Width - dw) / 2f;
                        float dy = imgBox.Y + (imgBox.Height - dh) / 2f;
                        g.DrawImage(thumb, dx, dy, dw, dh);
                    }
                    else
                    {
                        using (Brush pb = new SolidBrush(Color.FromArgb(20, 20, 24)))
                        {
                            g.FillRectangle(pb, imgBox);
                        }
                    }

                    RectangleF lblRect = new RectangleF(x + 2, y + thumbBox + 3, slotW - 10, 18);
                    g.DrawString(Path.GetFileName(path), nameFont, textBrush, lblRect, sf);
                }
            }
        }

        private void Filmstrip_MouseDown(object sender, MouseEventArgs e)
        {
            if (imageFiles.Count == 0) return;
            int thumbBox, availH;
            int slotW = GetFilmstripSlotSize(out thumbBox, out availH);
            int idx = (e.X + filmScroll.Value - 6) / slotW;
            if (idx >= 0 && idx < imageFiles.Count)
            {
                if (isSplitAB)
                {
                    indexB = idx;
                    LoadBitmapB(imageFiles[indexB]);
                    canvas.Invalidate();
                    filmstrip.Invalidate();
                }
                else
                {
                    if (currentIndex != idx)
                    {
                        currentIndex = idx;
                        DisplayCurrentImage();
                    }
                }

                if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right)
                {
                    filmDragPending = true;
                    filmDragStartPt = e.Location;
                    filmDragFilePath = (idx == currentIndex) ? GetActiveFileForSharing() : imageFiles[idx];
                }
            }
        }

        private void Filmstrip_MouseMove(object sender, MouseEventArgs e)
        {
            if (filmDragPending && (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right))
            {
                if (Math.Abs(e.X - filmDragStartPt.X) > 6 || Math.Abs(e.Y - filmDragStartPt.Y) > 6)
                {
                    filmDragPending = false;
                    StartExternalFileDrag(filmDragFilePath);
                    return;
                }
            }

            if (imageFiles.Count == 0) return;
            int thumbBox, availH;
            int slotW = GetFilmstripSlotSize(out thumbBox, out availH);
            int idx = (e.X + filmScroll.Value - 6) / slotW;
            if (idx < 0 || idx >= imageFiles.Count) idx = -1;
            if (idx != hoveredThumbIndex)
            {
                hoveredThumbIndex = idx;
                filmstrip.Cursor = (idx >= 0) ? Cursors.Hand : Cursors.Default;
                filmstrip.Invalidate();
            }
        }

        private void Filmstrip_MouseUp(object sender, MouseEventArgs e)
        {
            filmDragPending = false;
        }

        private void Filmstrip_MouseWheel(object sender, MouseEventArgs e)
        {
            if (!filmScroll.Enabled) return;
            int thumbBox, availH;
            int slotW = GetFilmstripSlotSize(out thumbBox, out availH);
            int step = slotW * 2;
            int newVal = filmScroll.Value - Math.Sign(e.Delta) * step;
            int maxVal = Math.Max(0, filmScroll.Maximum - filmScroll.LargeChange + 1);
            if (newVal < 0) newVal = 0;
            if (newVal > maxVal) newVal = maxVal;
            filmScroll.Value = newVal;
            filmstrip.Invalidate();
        }

        private Bitmap GetOrQueueThumbnail(string path)
        {
            lock (thumbLock)
            {
                Bitmap cached;
                if (thumbCache.TryGetValue(path, out cached))
                    return cached;

                thumbQueue.Remove(path);
                thumbQueue.Add(path);
                if (thumbQueue.Count > 120)
                    thumbQueue.RemoveAt(0);

                if (!thumbWorkerRunning)
                {
                    thumbWorkerRunning = true;
                    ThreadPool.QueueUserWorkItem(ThumbnailWorkerLoop);
                }
                return null;
            }
        }

        private void ThumbnailWorkerLoop(object state)
        {
            while (true)
            {
                string nextPath = null;
                lock (thumbLock)
                {
                    if (thumbQueue.Count == 0)
                    {
                        thumbWorkerRunning = false;
                        return;
                    }
                    int last = thumbQueue.Count - 1;
                    nextPath = thumbQueue[last];
                    thumbQueue.RemoveAt(last);
                    if (thumbCache.ContainsKey(nextPath)) continue;
                }

                Bitmap thumb = DecodeThumbnailSafe(nextPath, 240);
                if (thumb != null)
                {
                    lock (thumbLock)
                    {
                        if (thumbCache.Count > 500)
                        {
                            foreach (Bitmap old in thumbCache.Values) { try { old.Dispose(); } catch { } }
                            thumbCache.Clear();
                        }
                        thumbCache[nextPath] = thumb;
                    }
                    try
                    {
                        if (!this.IsDisposed && this.IsHandleCreated)
                            this.BeginInvoke((MethodInvoker)delegate { filmstrip.Invalidate(); });
                    }
                    catch { }
                }
            }
        }

        private Bitmap DecodeThumbnailSafe(string path, int maxDim)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                using (MemoryStream ms = new MemoryStream(bytes))
                using (Image img = Image.FromStream(ms, false, false))
                {
                    float scale = Math.Min((float)maxDim / img.Width, (float)maxDim / img.Height);
                    if (scale > 1.0f) scale = 1.0f;
                    int tw = Math.Max(1, (int)(img.Width * scale));
                    int th = Math.Max(1, (int)(img.Height * scale));
                    Bitmap bmp = new Bitmap(tw, th);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                        g.DrawImage(img, 0, 0, tw, th);
                    }
                    return bmp;
                }
            }
            catch { return null; }
        }

        private void StartBackgroundFolderIndexing(List<string> filesToIndex, int loadId)
        {
            ThreadPool.QueueUserWorkItem(delegate {
                int count = 0;
                for (int i = 0; i < filesToIndex.Count; i++)
                {
                    if (loadId != activeFolderLoadId || this.IsDisposed) return;
                    string f = filesToIndex[i];
                    bool alreadyCached = false;
                    lock (metaLock)
                    {
                        alreadyCached = searchCache.ContainsKey(f);
                    }
                    if (!alreadyCached)
                    {
                        string metaText = ExtractFastSearchableText(f);
                        lock (metaLock)
                        {
                            searchCache[f] = metaText;
                        }
                    }
                    count++;
                    if (count % 15 == 0 || count == filesToIndex.Count)
                    {
                        int snapCount = count;
                        int snapTotal = filesToIndex.Count;
                        try
                        {
                            if (!this.IsDisposed && this.IsHandleCreated)
                            {
                                this.BeginInvoke((MethodInvoker)delegate {
                                    if (loadId != activeFolderLoadId) return;
                                    if (snapCount < snapTotal)
                                        lblIndexStatus.Text = string.Format("Indexing: {0}/{1}", snapCount, snapTotal);
                                    else
                                        lblIndexStatus.Text = "Prompts Indexed";
                                });
                            }
                        }
                        catch { }
                    }
                }
            });
        }

        private string ExtractFastSearchableText(string filePath)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(Path.GetFileName(filePath)).Append(" ");
            try
            {
                string ext = Path.GetExtension(filePath).ToLowerInvariant();
                if (ext == ".png")
                {
                    Dictionary<string, string> chunks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        if (fs.Length >= 8)
                        {
                            byte[] sig = new byte[8];
                            fs.Read(sig, 0, 8);
                            if (sig[0] == 137 && sig[1] == 80 && sig[2] == 78 && sig[3] == 71)
                            {
                                byte[] hdr = new byte[8];
                                while (fs.Position + 8 <= fs.Length)
                                {
                                    if (fs.Read(hdr, 0, 8) != 8) break;
                                    int len = (hdr[0] << 24) | (hdr[1] << 16) | (hdr[2] << 8) | hdr[3];
                                    string type = Encoding.ASCII.GetString(hdr, 4, 4);
                                    if (len < 0 || fs.Position + len + 4 > fs.Length) break;

                                    if (type == "tEXt" || type == "iTXt" || type == "zTXt")
                                    {
                                        byte[] buf = new byte[len];
                                        fs.Read(buf, 0, len);
                                        string key, val;
                                        if (TryDecodeKeyValChunk(type, buf, out key, out val) && !string.IsNullOrEmpty(key))
                                        {
                                            chunks[key] = val;
                                        }
                                        fs.Seek(4, SeekOrigin.Current);
                                    }
                                    else if (type == "IEND")
                                    {
                                        break;
                                    }
                                    else
                                    {
                                        fs.Seek(len + 4, SeekOrigin.Current);
                                    }
                                }
                            }
                        }
                    }

                    if (chunks.ContainsKey("parameters"))
                    {
                        sb.Append(chunks["parameters"]).Append(" ");
                    }
                    else if (chunks.ContainsKey("prompt"))
                    {
                        string wfJson = chunks.ContainsKey("workflow") ? chunks["workflow"] : "";
                        string posOut, negOut, specsOut;
                        EvaluateComfyGraphStrings(chunks["prompt"], wfJson, out posOut, out negOut, out specsOut);
                        sb.Append(posOut).Append(" ").Append(negOut).Append(" ").Append(specsOut);
                    }
                    else
                    {
                        foreach (KeyValuePair<string, string> kv in chunks)
                        {
                            sb.Append(kv.Value).Append(" ");
                        }
                    }
                }
                else
                {
                    using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        int readLen = (int)Math.Min(fs.Length, 65536);
                        byte[] buf = new byte[readLen];
                        fs.Read(buf, 0, readLen);
                        string exif = TryExtractExifAscii(buf);
                        if (!string.IsNullOrEmpty(exif)) sb.Append(exif);
                    }
                }
            }
            catch { }
            return sb.ToString().ToLowerInvariant();
        }

        private bool TryDecodeKeyValChunk(string type, byte[] buf, out string key, out string val)
        {
            key = null;
            val = null;
            try
            {
                int nullIdx = Array.IndexOf(buf, (byte)0);
                if (nullIdx < 0) return false;
                key = Encoding.UTF8.GetString(buf, 0, nullIdx);

                if (type == "tEXt")
                {
                    int vLen = buf.Length - (nullIdx + 1);
                    if (vLen > 0) val = Encoding.UTF8.GetString(buf, nullIdx + 1, vLen);
                    return true;
                }
                else if (type == "iTXt" && nullIdx + 3 < buf.Length)
                {
                    byte compFlag = buf[nullIdx + 1];
                    int langNull = Array.IndexOf(buf, (byte)0, nullIdx + 3);
                    if (langNull >= 0)
                    {
                        int transNull = Array.IndexOf(buf, (byte)0, langNull + 1);
                        if (transNull >= 0)
                        {
                            int textStart = transNull + 1;
                            int textLen = buf.Length - textStart;
                            if (textLen > 0)
                            {
                                val = (compFlag == 1 && textLen > 2)
                                    ? DecompressZlib(buf, textStart, textLen)
                                    : Encoding.UTF8.GetString(buf, textStart, textLen);
                                return true;
                            }
                        }
                    }
                }
                else if (type == "zTXt" && nullIdx + 2 < buf.Length)
                {
                    val = DecompressZlib(buf, nullIdx + 2, buf.Length - (nullIdx + 2));
                    return true;
                }
            }
            catch { }
            return false;
        }

        private void ApplySearchFilter(bool resetSelectionIfNeeded, bool showToastFeedback)
        {
            string query = txtSearch.Text.Trim().ToLowerInvariant();
            string previouslySelected = (currentIndex >= 0 && currentIndex < imageFiles.Count) ? imageFiles[currentIndex] : null;

            if (string.IsNullOrEmpty(query))
            {
                imageFiles = new List<string>(allFolderFiles);
            }
            else
            {
                string[] terms = query.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                List<string> matches = new List<string>();
                for (int i = 0; i < allFolderFiles.Count; i++)
                {
                    string f = allFolderFiles[i];
                    string hay = null;
                    lock (metaLock)
                    {
                        searchCache.TryGetValue(f, out hay);
                    }
                    if (hay == null)
                    {
                        hay = ExtractFastSearchableText(f);
                        lock (metaLock)
                        {
                            searchCache[f] = hay;
                        }
                    }

                    bool allMatch = true;
                    for (int t = 0; t < terms.Length; t++)
                    {
                        if (hay.IndexOf(terms[t], StringComparison.Ordinal) < 0)
                        {
                            allMatch = false;
                            break;
                        }
                    }
                    if (allMatch) matches.Add(f);
                }
                imageFiles = matches;
            }

            UpdateFilmstripScrollbar();

            if (imageFiles.Count == 0)
            {
                currentIndex = -1;
                if (currentBitmap != null) { currentBitmap.Dispose(); currentBitmap = null; }
                lblCounter.Text = string.Format("[0 / {0}] No matches", allFolderFiles.Count);
                lblFileInfo.Text = "0 files match search \"" + txtSearch.Text.Trim() + "\"";
                txtPositive.Text = "";
                txtNegative.Text = "";
                txtParams.Text = "";
                filmstrip.Invalidate();
                canvas.Invalidate();
                if (showToastFeedback && allFolderFiles.Count > 0)
                    ShowToast(string.Format("🔍 0 of {0} photos match \"{1}\"", allFolderFiles.Count, txtSearch.Text.Trim()));
                return;
            }

            int preservedIdx = (previouslySelected != null) ? imageFiles.IndexOf(previouslySelected) : -1;
            if (preservedIdx >= 0)
            {
                currentIndex = preservedIdx;
                if (currentBitmap == null)
                    DisplayCurrentImage();
                else
                {
                    UpdateCounterLabel();
                    EnsureCurrentThumbVisible();
                    filmstrip.Invalidate();
                }
            }
            else if (resetSelectionIfNeeded || currentIndex < 0 || currentIndex >= imageFiles.Count)
            {
                currentIndex = 0;
                DisplayCurrentImage();
            }

            if (showToastFeedback)
            {
                if (!string.IsNullOrEmpty(query))
                    ShowToast(string.Format("🔍 Showing {0} of {1} photos matching \"{2}\" (Enter = Next)", imageFiles.Count, allFolderFiles.Count, txtSearch.Text.Trim()));
                else
                    ShowToast(string.Format("Showing all {0} photos in folder", allFolderFiles.Count));
            }
        }

        private void UpdateCounterLabel()
        {
            if (currentIndex < 0 || currentIndex >= imageFiles.Count) return;
            string name = Path.GetFileName(imageFiles[currentIndex]);
            if (imageFiles.Count != allFolderFiles.Count)
                lblCounter.Text = string.Format("[{0} / {1} (Filtered from {2})]  {3}", currentIndex + 1, imageFiles.Count, allFolderFiles.Count, name);
            else
                lblCounter.Text = string.Format("[{0} / {1}]  {2}", currentIndex + 1, imageFiles.Count, name);
        }

        private void OpenFilePrompt()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Image Files|*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif;*.tif;*.tiff|All Files|*.*";
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    LoadPath(ofd.FileName);
                }
            }
        }

        private void OpenFolderPrompt()
        {
            string currentDir = (currentIndex >= 0 && currentIndex < imageFiles.Count)
                ? Path.GetDirectoryName(imageFiles[currentIndex])
                : null;

            string selectedFolder = ModernFolderPicker.ShowDialog(this.Handle, currentDir);
            if (!string.IsNullOrEmpty(selectedFolder))
            {
                LoadPath(selectedFolder);
            }
        }

        private void MainForm_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
        }

        private void MainForm_DragDrop(object sender, DragEventArgs e)
        {
            if (isDraggingOut) return;

            string[] paths = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (paths != null && paths.Length > 0)
            {
                LoadPath(paths[0]);
            }
        }

        private bool IsSupportedFile(string file)
        {
            string ext = Path.GetExtension(file).ToLowerInvariant();
            for (int i = 0; i < SupportedExts.Length; i++)
            {
                if (SupportedExts[i] == ext) return true;
            }
            return false;
        }

        private void LoadPath(string path)
        {
            try
            {
                string targetFile = null;
                string folder = null;

                if (File.Exists(path))
                {
                    targetFile = Path.GetFullPath(path);
                    folder = Path.GetDirectoryName(targetFile);
                }
                else if (Directory.Exists(path))
                {
                    folder = Path.GetFullPath(path);
                }
                else return;

                string[] allFiles = Directory.GetFiles(folder);
                Array.Sort(allFiles, StringComparer.OrdinalIgnoreCase);

                allFolderFiles.Clear();
                for (int i = 0; i < allFiles.Length; i++)
                {
                    if (IsSupportedFile(allFiles[i]))
                        allFolderFiles.Add(allFiles[i]);
                }

                if (allFolderFiles.Count == 0)
                {
                    ShowToast("No supported images found in folder.");
                    return;
                }

                lock (metaLock)
                {
                    searchCache.Clear();
                }

                searchDebounceTimer.Stop();
                txtSearch.Text = "";
                imageFiles = new List<string>(allFolderFiles);

                currentIndex = 0;
                if (targetFile != null)
                {
                    int idx = imageFiles.FindIndex(delegate(string s) { return string.Equals(s, targetFile, StringComparison.OrdinalIgnoreCase); });
                    if (idx >= 0) currentIndex = idx;
                }

                activeFolderLoadId++;
                StartBackgroundFolderIndexing(new List<string>(allFolderFiles), activeFolderLoadId);

                UpdateFilmstripScrollbar();
                DisplayCurrentImage();

                if (chkWatchFolder.Checked)
                    SetupFolderWatcher();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading path: " + ex.Message);
            }
        }

        private void Navigate(int delta)
        {
            if (imageFiles.Count == 0) return;
            ExitCropMode();
            ExitInpaintMode();

            if (isSplitAB)
            {
                indexB = (indexB + delta + imageFiles.Count) % imageFiles.Count;
                LoadBitmapB(imageFiles[indexB]);
                EnsureCurrentThumbVisible();
                canvas.Invalidate();
                filmstrip.Invalidate();
                return;
            }

            currentIndex = (currentIndex + delta + imageFiles.Count) % imageFiles.Count;
            DisplayCurrentImage();
        }

        private void DeleteCurrentImage()
        {
            if (currentIndex < 0 || currentIndex >= imageFiles.Count) return;
            string fileToDelete = imageFiles[currentIndex];

            try
            {
                ExitCropMode();
                ExitInpaintMode();
                if (isSplitAB) ExitSplitABMode();

                if (currentBitmap != null)
                {
                    currentBitmap.Dispose();
                    currentBitmap = null;
                }

                FileSystem.DeleteFile(fileToDelete, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                imageFiles.RemoveAt(currentIndex);
                allFolderFiles.Remove(fileToDelete);
                ShowToast("Moved to Recycle Bin");

                UpdateFilmstripScrollbar();

                if (imageFiles.Count == 0)
                {
                    currentIndex = -1;
                    lblCounter.Text = "Folder / Filter Empty";
                    lblFileInfo.Text = "No file loaded.";
                    txtPositive.Text = "";
                    txtNegative.Text = "";
                    txtParams.Text = "";
                    filmstrip.Invalidate();
                    canvas.Invalidate();
                    return;
                }

                if (currentIndex >= imageFiles.Count)
                    currentIndex = imageFiles.Count - 1;

                DisplayCurrentImage();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not recycle file: " + ex.Message);
                DisplayCurrentImage();
            }
        }

        private void RefreshCurrentFileInfoOnly()
        {
            if (currentIndex < 0 || currentIndex >= imageFiles.Count || currentBitmap == null) return;
            string filePath = imageFiles[currentIndex];
            FileInfo fi = new FileInfo(filePath);
            double mp = (currentBitmap.Width * currentBitmap.Height) / 1000000.0;
            UpdateCounterLabel();
            this.Text = string.Format("{0} ({1}x{2}){3} - AI Photo Scout v3.8.7",
                fi.Name, currentBitmap.Width, currentBitmap.Height, isEditedDirty ? " *UNSAVED*" : "");

            lblFileInfo.Text = string.Format(
                "File:   {0}\r\n" +
                "Res:    {1} x {2} px ({3:0.00} MP){4}\r\n" +
                "Size:   {5}\r\n" +
                "Date:   {6:yyyy-MM-dd HH:mm:ss}",
                fi.Name,
                currentBitmap.Width, currentBitmap.Height, mp,
                isEditedDirty ? " [Edited]" : "",
                fi.Exists ? FormatBytes(fi.Length) : "N/A",
                fi.Exists ? fi.LastWriteTime : DateTime.Now
            );
        }

        private void DisplayCurrentImage()
        {
            if (currentIndex < 0 || currentIndex >= imageFiles.Count) return;
            string filePath = imageFiles[currentIndex];

            ExitCropMode();
            ExitInpaintMode();
            isEditedDirty = false;
            UpdateDirtyStateUI();

            if (currentBitmap != null)
            {
                currentBitmap.Dispose();
                currentBitmap = null;
            }

            try
            {
                currentOriginalBytes = File.ReadAllBytes(filePath);
                using (MemoryStream ms = new MemoryStream(currentOriginalBytes))
                using (Image tempImg = Image.FromStream(ms))
                {
                    currentBitmap = new Bitmap(tempImg);
                }

                RefreshCurrentFileInfoOnly();
                ExtractAIMetadata(filePath, currentOriginalBytes);

                lock (metaLock)
                {
                    searchCache[filePath] = (Path.GetFileName(filePath) + " " + txtPositive.Text + " " + txtNegative.Text + " " + txtParams.Text).ToLowerInvariant();
                }

                FitImageToCanvas();
                EnsureCurrentThumbVisible();
                filmstrip.Invalidate();

                if (!txtSearch.Focused)
                {
                    canvas.Focus();
                }
            }
            catch (Exception ex)
            {
                lblFileInfo.Text = "Error decoding image: " + ex.Message;
                canvas.Invalidate();
            }
        }

        private string FormatBytes(long bytes)
        {
            if (bytes >= 1048576)
                return string.Format("{0:0.00} MB ({1:N0} B)", bytes / 1048576.0, bytes);
            return string.Format("{0:0.0} KB ({1:N0} B)", bytes / 1024.0, bytes);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.F))
            {
                txtSearch.Focus();
                txtSearch.SelectAll();
                return true;
            }
            if (keyData == (Keys.Control | Keys.S))
            {
                SaveOverwriteCurrentFile();
                return true;
            }
            if (keyData == (Keys.Control | Keys.Shift | Keys.S))
            {
                OpenExportCompressDialog();
                return true;
            }
            if (keyData == (Keys.Control | Keys.Shift | Keys.C))
            {
                CopyActiveImageAndFileToClipboard();
                return true;
            }
            if (keyData == Keys.Tab)
            {
                ToggleSplitABMode();
                return true;
            }

            if (IsTextBoxFocused())
                return base.ProcessCmdKey(ref msg, keyData);

            if (isInpaintMode)
            {
                if (keyData == Keys.Enter)
                {
                    ApplyActiveInpaint();
                    return true;
                }
                else if (keyData == Keys.Escape)
                {
                    ExitInpaintMode();
                    return true;
                }
            }

            if (isCropMode)
            {
                if (keyData == Keys.Enter)
                {
                    ApplyActiveCrop();
                    return true;
                }
                else if (keyData == Keys.Escape)
                {
                    ExitCropMode();
                    return true;
                }
            }

            if (keyData == Keys.Right || keyData == Keys.D || keyData == Keys.Space)
            {
                Navigate(1);
                return true;
            }
            else if (keyData == Keys.Left || keyData == Keys.A || keyData == Keys.Back)
            {
                Navigate(-1);
                return true;
            }
            else if (keyData == Keys.Delete)
            {
                DeleteCurrentImage();
                return true;
            }
            else if (keyData == (Keys.Control | Keys.C))
            {
                CopyToClipboard(txtPositive.Text, "Positive Prompt Copied!");
                return true;
            }
            else if (keyData == Keys.W)
            {
                ToggleInpaintMode();
                return true;
            }
            else if (keyData == Keys.E)
            {
                RevealActiveInExplorer();
                return true;
            }
            else if (keyData == Keys.K)
            {
                SaveToKeepersFolder();
                return true;
            }
            else if (keyData == Keys.F2)
            {
                RenameCurrentFilePrompt();
                return true;
            }
            else if (keyData == Keys.C)
            {
                ToggleCropMode();
                return true;
            }
            else if (keyData == Keys.L)
            {
                RotateOrFlipImage(RotateFlipType.Rotate270FlipNone, "Rotated 90° Left");
                return true;
            }
            else if (keyData == Keys.R)
            {
                RotateOrFlipImage(RotateFlipType.Rotate90FlipNone, "Rotated 90° Right");
                return true;
            }
            else if (keyData == Keys.H)
            {
                RotateOrFlipImage(RotateFlipType.RotateNoneFlipX, "Flipped Horizontally");
                return true;
            }
            else if (keyData == Keys.V)
            {
                RotateOrFlipImage(RotateFlipType.RotateNoneFlipY, "Flipped Vertically");
                return true;
            }
            else if (keyData == Keys.O)
            {
                OpenFilePrompt();
                return true;
            }
            else if (keyData == Keys.F)
            {
                OpenFolderPrompt();
                return true;
            }
            else if (keyData == Keys.F11)
            {
                if (this.FormBorderStyle == FormBorderStyle.None)
                {
                    this.FormBorderStyle = FormBorderStyle.Sizable;
                    this.WindowState = FormWindowState.Normal;
                }
                else
                {
                    this.FormBorderStyle = FormBorderStyle.None;
                    this.WindowState = FormWindowState.Maximized;
                }
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void ExtractAIMetadata(string filePath, byte[] bytes)
        {
            rawWorkflowJson = "";
            rawPromptJson = "";
            txtPositive.Text = "";
            txtNegative.Text = "";
            txtParams.Text = "";

            Dictionary<string, string> chunks = ParsePngTextChunks(bytes);

            if (chunks.ContainsKey("parameters"))
            {
                ParseA1111Parameters(chunks["parameters"]);
                return;
            }

            if (chunks.ContainsKey("workflow"))
                rawWorkflowJson = chunks["workflow"];

            if (chunks.ContainsKey("prompt"))
            {
                rawPromptJson = chunks["prompt"];
                ParseComfyUIPromptGraph(rawPromptJson, rawWorkflowJson);
                return;
            }

            if (chunks.Count > 0)
            {
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<string, string> kvp in chunks)
                {
                    sb.AppendLine("[" + kvp.Key + "]");
                    sb.AppendLine(kvp.Value);
                    sb.AppendLine();
                }
                txtPositive.Text = sb.ToString().Trim();
                txtParams.Text = "Extracted custom PNG text chunks.";
                return;
            }

            string exifText = TryExtractExifAscii(bytes);
            if (!string.IsNullOrEmpty(exifText))
            {
                if (exifText.Contains("Steps:") || exifText.Contains("Negative prompt:"))
                    ParseA1111Parameters(exifText);
                else
                    txtPositive.Text = exifText;
                return;
            }

            txtPositive.Text = "(No embedded AI prompt metadata detected in this file)";
            txtParams.Text = "Clean / Standard image file.";
        }

        private Dictionary<string, string> ParsePngTextChunks(byte[] data)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (data == null || data.Length < 8) return result;

            if (data[0] != 137 || data[1] != 80 || data[2] != 78 || data[3] != 71)
                return result;

            int pos = 8;
            while (pos + 8 <= data.Length)
            {
                int length = ((data[pos] << 24) | (data[pos + 1] << 16) | (data[pos + 2] << 8) | data[pos + 3]);
                string type = Encoding.ASCII.GetString(data, pos + 4, 4);
                pos += 8;

                if (length < 0 || pos + length > data.Length) break;

                try
                {
                    if (type == "tEXt")
                    {
                        int nullIdx = Array.IndexOf(data, (byte)0, pos, length);
                        if (nullIdx >= pos)
                        {
                            string key = Encoding.UTF8.GetString(data, pos, nullIdx - pos);
                            int valLen = length - (nullIdx - pos + 1);
                            string val = Encoding.UTF8.GetString(data, nullIdx + 1, valLen);
                            result[key] = val;
                        }
                    }
                    else if (type == "iTXt")
                    {
                        int nullIdx = Array.IndexOf(data, (byte)0, pos, length);
                        if (nullIdx >= pos && nullIdx + 3 < pos + length)
                        {
                            string key = Encoding.UTF8.GetString(data, pos, nullIdx - pos);
                            byte compFlag = data[nullIdx + 1];
                            int langNull = Array.IndexOf(data, (byte)0, nullIdx + 3, (pos + length) - (nullIdx + 3));
                            if (langNull >= 0)
                            {
                                int transNull = Array.IndexOf(data, (byte)0, langNull + 1, (pos + length) - (langNull + 1));
                                if (transNull >= 0)
                                {
                                    int textStart = transNull + 1;
                                    int textLen = (pos + length) - textStart;
                                    if (textLen > 0)
                                    {
                                        if (compFlag == 1 && textLen > 2)
                                            result[key] = DecompressZlib(data, textStart, textLen);
                                        else
                                            result[key] = Encoding.UTF8.GetString(data, textStart, textLen);
                                    }
                                }
                            }
                        }
                    }
                    else if (type == "zTXt")
                    {
                        int nullIdx = Array.IndexOf(data, (byte)0, pos, length);
                        if (nullIdx >= pos && nullIdx + 2 < pos + length)
                        {
                            string key = Encoding.UTF8.GetString(data, pos, nullIdx - pos);
                            int compStart = nullIdx + 2;
                            int compLen = (pos + length) - compStart;
                            result[key] = DecompressZlib(data, compStart, compLen);
                        }
                    }
                }
                catch { }

                pos += length + 4;
                if (type == "IEND") break;
            }
            return result;
        }

        private string DecompressZlib(byte[] data, int start, int len)
        {
            if (len <= 2) return "";
            using (MemoryStream ms = new MemoryStream(data, start + 2, len - 2))
            using (DeflateStream ds = new DeflateStream(ms, CompressionMode.Decompress))
            using (StreamReader sr = new StreamReader(ds, Encoding.UTF8))
            {
                return sr.ReadToEnd();
            }
        }

        private void ParseA1111Parameters(string raw)
        {
            rawPromptJson = raw;
            string pos = raw;
            string neg = "";
            string specs = "";

            int negIdx = raw.IndexOf("Negative prompt:", StringComparison.OrdinalIgnoreCase);
            int stepsIdx = raw.IndexOf("\nSteps:", StringComparison.OrdinalIgnoreCase);
            if (stepsIdx < 0) stepsIdx = raw.IndexOf("Steps:", StringComparison.OrdinalIgnoreCase);

            if (negIdx >= 0)
            {
                pos = raw.Substring(0, negIdx).Trim();
                if (stepsIdx > negIdx)
                {
                    neg = raw.Substring(negIdx + 16, stepsIdx - (negIdx + 16)).Trim();
                    specs = raw.Substring(stepsIdx).Trim();
                }
                else
                {
                    neg = raw.Substring(negIdx + 16).Trim();
                }
            }
            else if (stepsIdx >= 0)
            {
                pos = raw.Substring(0, stepsIdx).Trim();
                specs = raw.Substring(stepsIdx).Trim();
            }

            txtPositive.Text = pos.Replace("\n", "\r\n");
            txtNegative.Text = neg.Replace("\n", "\r\n");
            txtParams.Text = specs.Replace(", ", "\r\n");
        }

        private string ExtractLinkedNodeId(object inputVal)
        {
            if (inputVal is object[])
            {
                object[] arr = (object[])inputVal;
                if (arr.Length > 0 && arr[0] != null)
                    return Convert.ToString(arr[0]);
            }
            else if (inputVal is ArrayList)
            {
                ArrayList list = (ArrayList)inputVal;
                if (list.Count > 0 && list[0] != null)
                    return Convert.ToString(list[0]);
            }
            return null;
        }

        private bool IsResolutionOrUtilityString(string s)
        {
            if (string.IsNullOrEmpty(s)) return true;
            string t = s.Trim();
            if (t.Length < 10) return true;
            if (t.IndexOf("Initial Resolution:", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (t.IndexOf("Final resolution:", StringComparison.OrdinalIgnoreCase) >= 0) return true;

            if (t.Contains("%date:") || t.Contains("%time:") || t.Contains("%seed%") ||
                t.Contains("%batch_num%") || t.Contains("%model%") || t.Contains("[time("))
                return true;

            if (!t.Contains(" ") && (t.Contains("/") || t.Contains("\\")))
                return true;

            if (t.EndsWith(".safetensors", StringComparison.OrdinalIgnoreCase) ||
                t.EndsWith(".ckpt", StringComparison.OrdinalIgnoreCase) ||
                t.EndsWith(".pt", StringComparison.OrdinalIgnoreCase) ||
                t.EndsWith(".pth", StringComparison.OrdinalIgnoreCase) ||
                t.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                t.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }

        private bool IsMultiPromptBank(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            if (s.Contains("{") && s.Contains("|") && s.Contains("}")) return true;

            if (s.IndexOf("Prompt 1", StringComparison.OrdinalIgnoreCase) >= 0 &&
                s.IndexOf("Prompt 2", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            string[] lines = s.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            int longLineCount = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length > 55 && !line.StartsWith("---"))
                    longLineCount++;
            }
            if (longLineCount >= 3) return true;

            return false;
        }

        private void TraceUpstreamNodes(Dictionary<string, object> graph, string startNodeId, int depth, Dictionary<string, int> visitedDepth)
        {
            if (string.IsNullOrEmpty(startNodeId) || !graph.ContainsKey(startNodeId))
                return;

            if (visitedDepth.ContainsKey(startNodeId) && visitedDepth[startNodeId] <= depth)
                return;

            visitedDepth[startNodeId] = depth;
            Dictionary<string, object> node = graph[startNodeId] as Dictionary<string, object>;
            if (node == null || !node.ContainsKey("inputs")) return;

            Dictionary<string, object> inputs = node["inputs"] as Dictionary<string, object>;
            if (inputs == null) return;

            int selectedInputNumber = -1;
            string[] selKeys = new string[] { "select", "index", "choice", "active", "which", "input_mode" };
            for (int i = 0; i < selKeys.Length; i++)
            {
                if (inputs.ContainsKey(selKeys[i]) && !(inputs[selKeys[i]] is IEnumerable))
                {
                    int parsed;
                    if (int.TryParse(Convert.ToString(inputs[selKeys[i]]), out parsed))
                    {
                        selectedInputNumber = parsed;
                        break;
                    }
                }
            }

            foreach (KeyValuePair<string, object> kv in inputs)
            {
                string k = kv.Key.ToLowerInvariant();
                if (k == "clip" || k == "negative" || k == "negative_prompt" || k == "neg" ||
                    k == "model" || k == "vae" || k == "latent_image" || k == "samples" ||
                    k == "pixels" || k == "image" || k == "image1" || k == "image2" || k == "mask")
                    continue;

                if (selectedInputNumber > 0)
                {
                    int trailingNum = ExtractTrailingNumber(k);
                    if (trailingNum > 0 && trailingNum != selectedInputNumber)
                        continue;
                }

                string targetId = ExtractLinkedNodeId(kv.Value);
                if (!string.IsNullOrEmpty(targetId))
                {
                    TraceUpstreamNodes(graph, targetId, depth + 1, visitedDepth);
                }
            }
        }

        private int ExtractTrailingNumber(string keyName)
        {
            int idx = keyName.Length - 1;
            while (idx >= 0 && char.IsDigit(keyName[idx])) idx--;
            if (idx < keyName.Length - 1)
            {
                int num;
                if (int.TryParse(keyName.Substring(idx + 1), out num))
                    return num;
            }
            return -1;
        }

        private string TrySlicePromptBankByIndex(string bankText, int selectorIndex)
        {
            if (string.IsNullOrEmpty(bankText) || selectorIndex < 0) return null;

            string normalized = bankText.Replace("\r\n", "\n");
            string[] lines = normalized.Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            List<string> validPrompts = new List<string>();
            for (int i = 0; i < lines.Length; i++)
            {
                string ln = lines[i].Trim();
                if (ln.Length > 20 && ln != "---")
                    validPrompts.Add(ln);
            }

            if (validPrompts.Count > 1)
            {
                int pick = selectorIndex % validPrompts.Count;
                return validPrompts[pick];
            }
            return null;
        }

        private void ParseComfyUIPromptGraph(string promptJson, string workflowJson)
        {
            try
            {
                string posOut, negOut, specsOut;
                EvaluateComfyGraphStrings(promptJson, workflowJson, out posOut, out negOut, out specsOut);
                txtPositive.Text = posOut;
                txtNegative.Text = negOut;
                txtParams.Text = specsOut;
            }
            catch (Exception ex)
            {
                txtPositive.Text = promptJson;
                txtParams.Text = "Raw JSON shown (Parser note: " + ex.Message + ")";
            }
        }

        private void EvaluateComfyGraphStrings(string promptJson, string workflowJson, out string posResult, out string negResult, out string specsResult)
        {
            posResult = "";
            negResult = "";
            specsResult = "";

            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            Dictionary<string, object> graph = ser.DeserializeObject(promptJson) as Dictionary<string, object>;
            if (graph == null)
            {
                posResult = promptJson;
                return;
            }

            Dictionary<string, int> positiveChainDepth = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, int> negativeChainDepth = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            string[] posLinkKeys = new string[] { "positive", "positive_conditioning", "cond_pos", "base_positive", "conditioning", "guider" };
            string[] negLinkKeys = new string[] { "negative", "negative_conditioning", "cond_neg", "base_negative" };

            foreach (KeyValuePair<string, object> entry in graph)
            {
                Dictionary<string, object> node = entry.Value as Dictionary<string, object>;
                if (node == null || !node.ContainsKey("inputs")) continue;
                Dictionary<string, object> inputs = node["inputs"] as Dictionary<string, object>;
                if (inputs == null) continue;

                for (int i = 0; i < posLinkKeys.Length; i++)
                {
                    if (inputs.ContainsKey(posLinkKeys[i]))
                    {
                        string posId = ExtractLinkedNodeId(inputs[posLinkKeys[i]]);
                        if (!string.IsNullOrEmpty(posId)) TraceUpstreamNodes(graph, posId, 0, positiveChainDepth);
                    }
                }
                for (int i = 0; i < negLinkKeys.Length; i++)
                {
                    if (inputs.ContainsKey(negLinkKeys[i]))
                    {
                        string negId = ExtractLinkedNodeId(inputs[negLinkKeys[i]]);
                        if (!string.IsNullOrEmpty(negId)) TraceUpstreamNodes(graph, negId, 0, negativeChainDepth);
                    }
                }
            }

            HashSet<string> showTextNodeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, object> entry in graph)
            {
                Dictionary<string, object> node = entry.Value as Dictionary<string, object>;
                if (node == null || !node.ContainsKey("inputs")) continue;
                string classType = node.ContainsKey("class_type") ? Convert.ToString(node["class_type"]) : "";
                if (classType.IndexOf("ShowText", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    classType.IndexOf("Preview", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    classType.IndexOf("Display", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Dictionary<string, object> inputs = node["inputs"] as Dictionary<string, object>;
                    if (inputs != null)
                    {
                        foreach (KeyValuePair<string, object> kv in inputs)
                        {
                            string linkedId = ExtractLinkedNodeId(kv.Value);
                            if (!string.IsNullOrEmpty(linkedId) && positiveChainDepth.ContainsKey(linkedId))
                            {
                                positiveChainDepth[entry.Key] = -1;
                                showTextNodeIds.Add(entry.Key);
                            }
                        }
                    }
                }
            }

            List<string> showTextResolved = new List<string>();
            List<string> explicitPositives = new List<string>();
            List<string> singleResolvedPositives = new List<string>();
            List<string> multiBankPositives = new List<string>();
            List<string> negatives = new List<string>();
            List<string> specs = new List<string>();
            int detectedSelectorIndex = -1;

            HashSet<string> ignoredKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ignoredKeys.Add("ckpt_name");
            ignoredKeys.Add("unet_name");
            ignoredKeys.Add("model_name");
            ignoredKeys.Add("lora_name");
            ignoredKeys.Add("sampler_name");
            ignoredKeys.Add("scheduler");
            ignoredKeys.Add("filename_prefix");
            ignoredKeys.Add("filename");
            ignoredKeys.Add("file_prefix");
            ignoredKeys.Add("prefix");
            ignoredKeys.Add("output_path");
            ignoredKeys.Add("filepath");
            ignoredKeys.Add("file_path");
            ignoredKeys.Add("save_path");
            ignoredKeys.Add("custom_path");
            ignoredKeys.Add("subfolder");
            ignoredKeys.Add("folder");
            ignoredKeys.Add("directory");
            ignoredKeys.Add("pattern");
            ignoredKeys.Add("format");
            ignoredKeys.Add("delimiter");
            ignoredKeys.Add("time_format");

            List<string> orderedNodeIds = new List<string>(graph.Keys);
            orderedNodeIds.Sort(delegate(string a, string b) {
                int da = positiveChainDepth.ContainsKey(a) ? positiveChainDepth[a] : 999;
                int db = positiveChainDepth.ContainsKey(b) ? positiveChainDepth[b] : 999;
                return da.CompareTo(db);
            });

            for (int nIdx = 0; nIdx < orderedNodeIds.Count; nIdx++)
            {
                string nodeId = orderedNodeIds[nIdx];
                Dictionary<string, object> node = graph[nodeId] as Dictionary<string, object>;
                if (node == null) continue;

                string classType = node.ContainsKey("class_type") ? Convert.ToString(node["class_type"]) : "";
                string title = "";
                if (node.ContainsKey("_meta"))
                {
                    Dictionary<string, object> meta = node["_meta"] as Dictionary<string, object>;
                    if (meta != null && meta.ContainsKey("title"))
                        title = Convert.ToString(meta["title"]);
                }

                Dictionary<string, object> inputs = node.ContainsKey("inputs") ? (node["inputs"] as Dictionary<string, object>) : null;
                if (inputs == null) continue;

                string[] modelKeys = new string[] { "ckpt_name", "unet_name", "model_name", "lora_name" };
                for (int i = 0; i < modelKeys.Length; i++)
                {
                    if (inputs.ContainsKey(modelKeys[i]) && inputs[modelKeys[i]] is string)
                        specs.Add("Model (" + modelKeys[i] + "): " + Convert.ToString(inputs[modelKeys[i]]));
                }
                if (inputs.ContainsKey("seed") || inputs.ContainsKey("noise_seed"))
                {
                    object sVal = inputs.ContainsKey("seed") ? inputs["seed"] : inputs["noise_seed"];
                    if (!(sVal is IEnumerable) || sVal is string)
                        specs.Add("Seed: " + Convert.ToString(sVal));
                }
                if (inputs.ContainsKey("steps") && !(inputs["steps"] is IEnumerable))
                    specs.Add("Steps: " + Convert.ToString(inputs["steps"]));
                if (inputs.ContainsKey("cfg") && !(inputs["cfg"] is IEnumerable))
                    specs.Add("CFG: " + Convert.ToString(inputs["cfg"]));
                if (inputs.ContainsKey("sampler_name") && inputs["sampler_name"] is string)
                    specs.Add("Sampler: " + Convert.ToString(inputs["sampler_name"]));
                if (inputs.ContainsKey("scheduler") && inputs["scheduler"] is string)
                    specs.Add("Scheduler: " + Convert.ToString(inputs["scheduler"]));

                if (classType.IndexOf("Save", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    classType.IndexOf("Output", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;

                bool isEncoderLike = classType.IndexOf("Encode", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     classType.IndexOf("Qwen", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     classType.IndexOf("Prompt", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     classType.IndexOf("Text", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     classType.IndexOf("Wildcard", StringComparison.OrdinalIgnoreCase) >= 0;

                bool inPosChain = positiveChainDepth.ContainsKey(nodeId) || (positiveChainDepth.Count == 0 && isEncoderLike);
                bool inNegChain = negativeChainDepth.ContainsKey(nodeId) ||
                                  (title.IndexOf("negative", StringComparison.OrdinalIgnoreCase) >= 0) ||
                                  (classType.IndexOf("negative", StringComparison.OrdinalIgnoreCase) >= 0);

                if (inPosChain)
                {
                    string[] idxKeys = new string[] { "index", "line", "line_index", "prompt_index", "selected", "choice" };
                    for (int ik = 0; ik < idxKeys.Length; ik++)
                    {
                        if (inputs.ContainsKey(idxKeys[ik]) && !(inputs[idxKeys[ik]] is IEnumerable))
                        {
                            int parsedIdx;
                            if (int.TryParse(Convert.ToString(inputs[idxKeys[ik]]), out parsedIdx) && parsedIdx >= 0)
                                detectedSelectorIndex = parsedIdx;
                        }
                    }
                }

                foreach (KeyValuePair<string, object> kv in inputs)
                {
                    string k = kv.Key.ToLowerInvariant();
                    if (ignoredKeys.Contains(k)) continue;

                    string val = null;
                    if (kv.Value is string)
                    {
                        val = ((string)kv.Value).Trim();
                    }
                    else if (showTextNodeIds.Contains(nodeId) && kv.Value is IEnumerable)
                    {
                        foreach (object sub in (IEnumerable)kv.Value)
                        {
                            if (sub is string && ((string)sub).Trim().Length > 15)
                            {
                                val = ((string)sub).Trim();
                                break;
                            }
                        }
                    }

                    if (string.IsNullOrEmpty(val) || IsResolutionOrUtilityString(val)) continue;

                    bool isExplicitNegKey = (k == "negative" || k == "negative_prompt" || k == "neg" || k == "neg_prompt" || k == "text_neg");
                    bool isExplicitPosKey = (k == "prompt" || k == "positive" || k == "positive_prompt" || k == "pos" || k == "pos_prompt" || k == "text_pos");

                    if (isExplicitNegKey)
                    {
                        if (!negatives.Contains(val)) negatives.Add(val);
                    }
                    else if (isExplicitPosKey && inPosChain)
                    {
                        if (IsMultiPromptBank(val))
                        {
                            if (!multiBankPositives.Contains(val)) multiBankPositives.Add(val);
                        }
                        else if (!explicitPositives.Contains(val))
                        {
                            explicitPositives.Add(val);
                        }
                    }
                    else if (inNegChain && !inPosChain)
                    {
                        if (!negatives.Contains(val)) negatives.Add(val);
                    }
                    else if (inPosChain)
                    {
                        if (showTextNodeIds.Contains(nodeId))
                        {
                            if (!showTextResolved.Contains(val)) showTextResolved.Add(val);
                        }
                        else if (IsMultiPromptBank(val))
                        {
                            if (!multiBankPositives.Contains(val)) multiBankPositives.Add(val);
                        }
                        else if (!singleResolvedPositives.Contains(val))
                        {
                            singleResolvedPositives.Add(val);
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(workflowJson) && showTextNodeIds.Count > 0)
            {
                try
                {
                    Dictionary<string, object> wf = ser.DeserializeObject(workflowJson) as Dictionary<string, object>;
                    if (wf != null && wf.ContainsKey("nodes") && wf["nodes"] is IEnumerable)
                    {
                        foreach (object nObj in (IEnumerable)wf["nodes"])
                        {
                            Dictionary<string, object> wfNode = nObj as Dictionary<string, object>;
                            if (wfNode == null) continue;

                            string wfId = wfNode.ContainsKey("id") ? Convert.ToString(wfNode["id"]) : "";
                            if (!showTextNodeIds.Contains(wfId)) continue;

                            if (wfNode.ContainsKey("mode"))
                            {
                                int modeVal;
                                if (int.TryParse(Convert.ToString(wfNode["mode"]), out modeVal) && (modeVal == 2 || modeVal == 4))
                                    continue;
                            }

                            if (!wfNode.ContainsKey("widgets_values")) continue;
                            IEnumerable wVals = wfNode["widgets_values"] as IEnumerable;
                            if (wVals == null || wfNode["widgets_values"] is string) continue;

                            foreach (object wItem in wVals)
                            {
                                if (wItem is string)
                                {
                                    string sItem = ((string)wItem).Trim();
                                    if (sItem.Length > 20 && !IsResolutionOrUtilityString(sItem) && !IsMultiPromptBank(sItem))
                                    {
                                        if (!showTextResolved.Contains(sItem)) showTextResolved.Add(sItem);
                                    }
                                }
                                else if (wItem is IEnumerable)
                                {
                                    foreach (object subItem in (IEnumerable)wItem)
                                    {
                                        if (subItem is string)
                                        {
                                            string sSub = ((string)subItem).Trim();
                                            if (sSub.Length > 20 && !IsResolutionOrUtilityString(sSub) && !IsMultiPromptBank(sSub))
                                            {
                                                if (!showTextResolved.Contains(sSub)) showTextResolved.Add(sSub);
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                catch { }
            }

            List<string> finalPositives = new List<string>();
            if (showTextResolved.Count > 0)
                finalPositives.Add(showTextResolved[0]);
            else if (explicitPositives.Count > 0)
                finalPositives.Add(explicitPositives[0]);
            else if (singleResolvedPositives.Count > 0)
                finalPositives.Add(singleResolvedPositives[0]);
            else if (multiBankPositives.Count > 0)
            {
                string sliced = (detectedSelectorIndex >= 0) ? TrySlicePromptBankByIndex(multiBankPositives[0], detectedSelectorIndex) : null;
                finalPositives.Add(!string.IsNullOrEmpty(sliced) ? sliced : multiBankPositives[0]);
            }

            posResult = finalPositives.Count > 0
                ? string.Join("\r\n\r\n---\r\n\r\n", finalPositives.ToArray()).Replace("\r\n", "\n").Replace("\n", "\r\n")
                : "(No positive prompt text found in active ComfyUI graph)";

            negResult = negatives.Count > 0
                ? string.Join("\r\n---\r\n", negatives.ToArray()).Replace("\r\n", "\n").Replace("\n", "\r\n")
                : "(None)";

            specsResult = specs.Count > 0 ? string.Join("\r\n", specs.ToArray()) : "ComfyUI Workflow Embedded";
        }

        // PATCH_V387
        private void OpenBulkPngToJpgDialog()
        {
            if (allFolderFiles.Count == 0)
            {
                ShowToast("Open a folder with PNG images first.");
                return;
            }

            List<string> allPngs = new List<string>();
            for (int i = 0; i < allFolderFiles.Count; i++)
            {
                if (string.Equals(Path.GetExtension(allFolderFiles[i]), ".png", StringComparison.OrdinalIgnoreCase))
                    allPngs.Add(allFolderFiles[i]);
            }

            List<string> filteredPngs = new List<string>();
            for (int i = 0; i < imageFiles.Count; i++)
            {
                if (string.Equals(Path.GetExtension(imageFiles[i]), ".png", StringComparison.OrdinalIgnoreCase))
                    filteredPngs.Add(imageFiles[i]);
            }

            if (allPngs.Count == 0)
            {
                ShowToast("No PNG files found in the current folder.");
                return;
            }

            using (Form dlg = new Form())
            {
                dlg.Text = "Bulk Convert PNG to JPG";
                dlg.Size = new Size(530, 455);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = Color.FromArgb(28, 28, 33);
                dlg.ForeColor = Color.White;

                Font boldF = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                Font regF = new Font("Segoe UI", 9.5f, FontStyle.Regular);

                Label lblScope = new Label();
                lblScope.Text = "Files to Convert:";
                lblScope.Font = boldF;
                lblScope.AutoSize = true;
                lblScope.Location = new Point(20, 18);

                Panel pnlScope = new Panel();
                pnlScope.Location = new Point(206, 12);
                pnlScope.Size = new Size(295, 52);

                RadioButton rbAllFolder = new RadioButton();
                rbAllFolder.Text = string.Format("All PNGs in folder ({0} files)", allPngs.Count);
                rbAllFolder.Font = regF;
                rbAllFolder.AutoSize = true;
                rbAllFolder.Location = new Point(4, 4);
                rbAllFolder.Checked = true;

                RadioButton rbFiltered = new RadioButton();
                rbFiltered.Text = string.Format("Current search filter only ({0} files)", filteredPngs.Count);
                rbFiltered.Font = regF;
                rbFiltered.AutoSize = true;
                rbFiltered.Location = new Point(4, 28);
                rbFiltered.Enabled = (imageFiles.Count != allFolderFiles.Count && filteredPngs.Count > 0);

                pnlScope.Controls.Add(rbAllFolder);
                pnlScope.Controls.Add(rbFiltered);

                Label lblMeta = new Label();
                lblMeta.Text = "Metadata:";
                lblMeta.Font = boldF;
                lblMeta.AutoSize = true;
                lblMeta.Location = new Point(20, 78);

                Panel pnlMeta = new Panel();
                pnlMeta.Location = new Point(206, 72);
                pnlMeta.Size = new Size(295, 52);

                RadioButton rbSaveMeta = new RadioButton();
                rbSaveMeta.Text = "Save AI metadata inside JPG";
                rbSaveMeta.Font = boldF;
                rbSaveMeta.ForeColor = Color.FromArgb(74, 222, 128);
                rbSaveMeta.AutoSize = true;
                rbSaveMeta.Location = new Point(4, 4);
                rbSaveMeta.Checked = true;

                RadioButton rbStripMeta = new RadioButton();
                rbStripMeta.Text = "Remove all metadata (clean JPG)";
                rbStripMeta.Font = boldF;
                rbStripMeta.ForeColor = Color.FromArgb(248, 113, 113);
                rbStripMeta.AutoSize = true;
                rbStripMeta.Location = new Point(4, 28);

                pnlMeta.Controls.Add(rbSaveMeta);
                pnlMeta.Controls.Add(rbStripMeta);

                Label lblQual = new Label();
                lblQual.Text = "JPEG Quality (90%):";
                lblQual.Font = boldF;
                lblQual.AutoSize = true;
                lblQual.Location = new Point(20, 138);

                TrackBar tbQuality = new TrackBar();
                tbQuality.Minimum = 10;
                tbQuality.Maximum = 100;
                tbQuality.Value = 90;
                tbQuality.TickFrequency = 10;
                tbQuality.Location = new Point(205, 132);
                tbQuality.Width = 280;
                tbQuality.ValueChanged += delegate {
                    lblQual.Text = string.Format("JPEG Quality ({0}%):", tbQuality.Value);
                };

                Label lblScale = new Label();
                lblScale.Text = "Resolution Scale:";
                lblScale.Font = boldF;
                lblScale.AutoSize = true;
                lblScale.Location = new Point(20, 188);

                ComboBox cbScale = new ComboBox();
                cbScale.DropDownStyle = ComboBoxStyle.DropDownList;
                cbScale.Font = regF;
                cbScale.Location = new Point(210, 184);
                cbScale.Width = 270;
                cbScale.Items.Add("100% (Original Resolution)");
                cbScale.Items.Add("75% Scale");
                cbScale.Items.Add("50% Scale");
                cbScale.Items.Add("25% Scale");
                cbScale.SelectedIndex = 0;

                CheckBox chkSubfolder = new CheckBox();
                chkSubfolder.Text = "Save into 'JPG_Converted' subfolder (recommended)";
                chkSubfolder.Font = boldF;
                chkSubfolder.ForeColor = Color.FromArgb(96, 165, 250);
                chkSubfolder.AutoSize = true;
                chkSubfolder.Checked = true;
                chkSubfolder.Location = new Point(20, 226);

                CheckBox chkRecycleOrig = new CheckBox();
                chkRecycleOrig.Text = "Move original PNGs to Recycle Bin after converting";
                chkRecycleOrig.Font = boldF;
                chkRecycleOrig.ForeColor = Color.FromArgb(250, 204, 21);
                chkRecycleOrig.AutoSize = true;
                chkRecycleOrig.Checked = false;
                chkRecycleOrig.Location = new Point(20, 256);

                ProgressBar pbProgress = new ProgressBar();
                pbProgress.Location = new Point(20, 294);
                pbProgress.Size = new Size(470, 24);
                pbProgress.Minimum = 0;
                pbProgress.Maximum = 100;

                Label lblProgress = new Label();
                lblProgress.Font = new Font("Consolas", 9.5f, FontStyle.Bold);
                lblProgress.ForeColor = Color.FromArgb(229, 231, 235);
                lblProgress.Location = new Point(20, 326);
                lblProgress.Size = new Size(470, 28);
                lblProgress.Text = "Ready to convert.";

                Button btnStart = CreateButton("Start Bulk Convert", 180, Color.FromArgb(13, 148, 136));
                btnStart.Location = new Point(20, 362);
                btnStart.Height = 38;

                Button btnClose = CreateButton("Close", 110, Color.FromArgb(63, 63, 70));
                btnClose.Location = new Point(380, 362);
                btnClose.Height = 38;

                bool isRunning = false;
                bool cancelRequested = false;

                btnClose.Click += delegate {
                    if (isRunning)
                    {
                        cancelRequested = true;
                        btnClose.Enabled = false;
                        lblProgress.Text = "Stopping after current image...";
                    }
                    else
                    {
                        dlg.Close();
                    }
                };

                dlg.FormClosing += delegate(object s, FormClosingEventArgs e) {
                    if (isRunning)
                    {
                        cancelRequested = true;
                        e.Cancel = true;
                    }
                };

                btnStart.Click += delegate {
                    if (isRunning) return;
                    List<string> targetFiles = rbFiltered.Checked ? new List<string>(filteredPngs) : new List<string>(allPngs);
                    if (targetFiles.Count == 0) return;

                    long qual = (long)tbQuality.Value;
                    double scale = (cbScale.SelectedIndex == 1) ? 0.75 : (cbScale.SelectedIndex == 2) ? 0.50 : (cbScale.SelectedIndex == 3) ? 0.25 : 1.0;
                    bool useSubfolder = chkSubfolder.Checked;
                    bool preserveMeta = rbSaveMeta.Checked;
                    bool recycleOrig = chkRecycleOrig.Checked;

                    isRunning = true;
                    cancelRequested = false;
                    btnStart.Enabled = false;
                    rbAllFolder.Enabled = false;
                    rbFiltered.Enabled = false;
                    rbSaveMeta.Enabled = false;
                    rbStripMeta.Enabled = false;
                    tbQuality.Enabled = false;
                    cbScale.Enabled = false;
                    chkSubfolder.Enabled = false;
                    chkRecycleOrig.Enabled = false;
                    btnClose.Text = "Stop";
                    pbProgress.Maximum = targetFiles.Count;
                    pbProgress.Value = 0;

                    bool wasWatching = (folderWatcher != null && folderWatcher.EnableRaisingEvents);
                    if (wasWatching) folderWatcher.EnableRaisingEvents = false;

                    string sourceFolder = Path.GetDirectoryName(targetFiles[0]);
                    string lastOutDir = useSubfolder ? Path.Combine(sourceFolder, "JPG_Converted") : sourceFolder;

                    ThreadPool.QueueUserWorkItem(delegate {
                        int converted = 0;
                        int errors = 0;
                        long bytesIn = 0;
                        long bytesOut = 0;

                        for (int i = 0; i < targetFiles.Count; i++)
                        {
                            if (cancelRequested || dlg.IsDisposed) break;
                            string srcPath = targetFiles[i];
                            try
                            {
                                byte[] srcBytes = File.ReadAllBytes(srcPath);
                                bytesIn += srcBytes.Length;

                                string promptMeta = preserveMeta ? ExtractPromptTextForJpeg(srcBytes) : null;
                                byte[] jpgBytes = null;

                                using (MemoryStream ms = new MemoryStream(srcBytes))
                                using (Image tmpImg = Image.FromStream(ms))
                                using (Bitmap bmp = new Bitmap(tmpImg))
                                {
                                    jpgBytes = EncodeBitmapToBytes(bmp, ".jpg", qual, scale, true);
                                }

                                if (preserveMeta && !string.IsNullOrEmpty(promptMeta))
                                {
                                    jpgBytes = InjectJpegComment(jpgBytes, promptMeta);
                                }

                                string outDir = useSubfolder ? Path.Combine(Path.GetDirectoryName(srcPath), "JPG_Converted") : Path.GetDirectoryName(srcPath);
                                if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

                                string outPath = Path.Combine(outDir, Path.GetFileNameWithoutExtension(srcPath) + ".jpg");
                                File.WriteAllBytes(outPath, jpgBytes);
                                bytesOut += jpgBytes.Length;

                                if (recycleOrig && File.Exists(outPath))
                                {
                                    try { FileSystem.DeleteFile(srcPath, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin); } catch { }
                                }
                                converted++;
                            }
                            catch
                            {
                                errors++;
                            }

                            int snapIdx = i + 1;
                            int snapTotal = targetFiles.Count;
                            string snapName = Path.GetFileName(srcPath);
                            try
                            {
                                if (!dlg.IsDisposed && dlg.IsHandleCreated)
                                {
                                    dlg.BeginInvoke((MethodInvoker)delegate {
                                        pbProgress.Value = Math.Min(pbProgress.Maximum, snapIdx);
                                        lblProgress.Text = string.Format("Converting {0}/{1}: {2}", snapIdx, snapTotal, snapName);
                                    });
                                }
                            }
                            catch { }
                        }

                        try
                        {
                            if (!dlg.IsDisposed && dlg.IsHandleCreated)
                            {
                                dlg.BeginInvoke((MethodInvoker)delegate {
                                    isRunning = false;
                                    btnClose.Enabled = true;
                                    btnClose.Text = "Done";

                                    long saved = bytesIn - bytesOut;
                                    string savedText = (saved >= 0) ? ("Saved " + FormatBytes(saved)) : ("Size +" + FormatBytes(-saved));
                                    lblProgress.ForeColor = Color.FromArgb(74, 222, 128);
                                    lblProgress.Text = string.Format("Done: {0} converted, {1} errors ({2})", converted, errors, savedText);

                                    if (wasWatching && folderWatcher != null)
                                        folderWatcher.EnableRaisingEvents = true;

                                    if (!useSubfolder || recycleOrig)
                                    {
                                        string[] remaining = Directory.Exists(sourceFolder) ? Directory.GetFiles(sourceFolder) : new string[0];
                                        bool anyLeft = false;
                                        for (int r = 0; r < remaining.Length; r++)
                                        {
                                            if (IsSupportedFile(remaining[r])) { anyLeft = true; break; }
                                        }
                                        if (anyLeft)
                                            LoadPath(sourceFolder);
                                        else if (Directory.Exists(lastOutDir))
                                            LoadPath(lastOutDir);
                                    }

                                    ShowToast(string.Format("Converted {0} PNGs to JPG ({1})", converted, savedText));
                                });
                            }
                        }
                        catch { }
                    });
                };

                dlg.Controls.Add(lblScope);
                dlg.Controls.Add(pnlScope);
                dlg.Controls.Add(lblMeta);
                dlg.Controls.Add(pnlMeta);
                dlg.Controls.Add(lblQual);
                dlg.Controls.Add(tbQuality);
                dlg.Controls.Add(lblScale);
                dlg.Controls.Add(cbScale);
                dlg.Controls.Add(chkSubfolder);
                dlg.Controls.Add(chkRecycleOrig);
                dlg.Controls.Add(pbProgress);
                dlg.Controls.Add(lblProgress);
                dlg.Controls.Add(btnStart);
                dlg.Controls.Add(btnClose);

                dlg.ShowDialog(this);
            }
        }

        private string ExtractPromptTextForJpeg(byte[] pngBytes)
        {
            try
            {
                Dictionary<string, string> chunks = ParsePngTextChunks(pngBytes);
                if (chunks.ContainsKey("parameters"))
                    return chunks["parameters"];

                if (chunks.ContainsKey("prompt"))
                {
                    string wf = chunks.ContainsKey("workflow") ? chunks["workflow"] : "";
                    string posOut, negOut, specsOut;
                    EvaluateComfyGraphStrings(chunks["prompt"], wf, out posOut, out negOut, out specsOut);

                    if (posOut.StartsWith("(No positive prompt")) posOut = "";
                    if (negOut == "(None)") negOut = "";
                    string specsLine = specsOut.Replace("\r\n", ", ");
                    if (specsLine.IndexOf("Steps:", StringComparison.OrdinalIgnoreCase) < 0)
                        specsLine = "Steps: N/A, " + specsLine;

                    if (!string.IsNullOrEmpty(posOut) || !string.IsNullOrEmpty(negOut))
                        return posOut + "\nNegative prompt: " + negOut + "\n" + specsLine;
                }

                if (chunks.Count > 0)
                {
                    StringBuilder sb = new StringBuilder();
                    foreach (KeyValuePair<string, string> kvp in chunks)
                    {
                        sb.AppendLine("[" + kvp.Key + "]");
                        sb.AppendLine(kvp.Value);
                    }
                    return sb.ToString().Trim();
                }
            }
            catch { }
            return null;
        }

        private byte[] InjectJpegComment(byte[] jpgBytes, string comment)
        {
            try
            {
                if (jpgBytes == null || jpgBytes.Length < 4 || string.IsNullOrEmpty(comment)) return jpgBytes;
                if (jpgBytes[0] != 0xFF || jpgBytes[1] != 0xD8) return jpgBytes;

                byte[] cBytes = Encoding.UTF8.GetBytes(comment);
                int cLen = Math.Min(cBytes.Length, 60000);
                int segLen = cLen + 2;

                byte[] output = new byte[jpgBytes.Length + 4 + cLen];
                output[0] = 0xFF;
                output[1] = 0xD8;
                output[2] = 0xFF;
                output[3] = 0xFE;
                output[4] = (byte)((segLen >> 8) & 0xFF);
                output[5] = (byte)(segLen & 0xFF);
                Buffer.BlockCopy(cBytes, 0, output, 6, cLen);
                Buffer.BlockCopy(jpgBytes, 2, output, 6 + cLen, jpgBytes.Length - 2);
                return output;
            }
            catch
            {
                return jpgBytes;
            }
        }

        private string TryExtractExifAscii(byte[] bytes)
        {
            try
            {
                if (bytes != null && bytes.Length > 6 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF && bytes[3] == 0xFE)
                {
                    int segLen = (bytes[4] << 8) | bytes[5];
                    if (segLen > 2 && 4 + segLen <= bytes.Length)
                    {
                        string comText = Encoding.UTF8.GetString(bytes, 6, segLen - 2).Trim();
                        if (comText.Contains("Steps:") || comText.Contains("Negative prompt:") || comText.StartsWith("["))
                            return comText;
                    }
                }

                string raw = Encoding.ASCII.GetString(bytes, 0, Math.Min(bytes.Length, 65536));
                int idx = raw.IndexOf("Steps:");
                if (idx > 0)
                {
                    int start = Math.Max(0, idx - 1500);
                    return raw.Substring(start, Math.Min(raw.Length - start, 3000)).Replace("\0", "").Trim();
                }
            }
            catch { }
            return null;
        }
    }
}