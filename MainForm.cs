using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using AForge.Video;
using AForge.Video.DirectShow;

namespace XP2
{
    public partial class MainForm : Form
    {
        // Для веб-камеры
        private FilterInfoCollection videoDevices;
        private VideoCaptureDevice webcamSource;
        private bool isWebcamRunning = false;
        private int webcamFPS = 30;
        private Size webcamResolution = new Size(640, 480);

        // Для захвата рабочего стола
        private System.Windows.Forms.Timer desktopTimer;
        private bool isDesktopCapturing = false;
        private Bitmap lastDesktopFrame;
        private Size desktopResolution = new Size(1024, 768);
        private int desktopFPS = 5; // Уменьшаем FPS экрана для приоритета видео

        // Для видео файлов (Windows Media Player ActiveX)
        private AxWMPLib.AxWindowsMediaPlayer axWMP1;
        private AxWMPLib.AxWindowsMediaPlayer axWMP2;
        private bool isVideo1Playing = false;
        private bool isVideo2Playing = false;
        private string video1Path = "";
        private string video2Path = "";

        // Настройки производительности
        private PerformanceMode currentPerformanceMode = PerformanceMode.Balanced;

        // Для полноэкранного режима Windows (во весь экран)
        private bool isWindowsFullscreen = false;
        private FormBorderStyle savedBorderStyle;
        private bool savedTopMost;
        private Rectangle savedBounds;
        private FormWindowState savedWindowState;

        // Для полноэкранного режима внутри окна
        private bool isWebcamFullscreen = false;
        private bool isDesktopFullscreen = false;
        private bool isVideo1Fullscreen = false;
        private bool isVideo2Fullscreen = false;

        // Состояния разделителей до полноэкранного режима
        private int savedSplitter1Distance;
        private int savedSplitter2Distance;
        private int savedSplitter3Distance;
        private DockStyle savedPanelWebcamDock;
        private DockStyle savedPanelDesktopDock;
        private DockStyle savedPanelVideo1Dock;
        private DockStyle savedPanelVideo2Dock;

        // Сохраняем родительские контейнеры
        private Control savedPanelWebcamParent;
        private Control savedPanelDesktopParent;
        private Control savedPanelVideo1Parent;
        private Control savedPanelVideo2Parent;

        // Элементы интерфейса
        private SplitContainer splitContainer1;
        private SplitContainer splitContainer2;
        private SplitContainer splitContainer3;

        private Panel panelWebcam;
        private Panel panelDesktop;
        private Panel panelVideo1;
        private Panel panelVideo2;

        private PictureBox pictureBoxWebcam;
        private PictureBox pictureBoxDesktop;

        private MenuStrip menuStrip;
        private ToolStripMenuItem fileMenu;
        private ToolStripMenuItem settingsMenu;
        private ToolStripMenuItem viewMenu;
        private ToolStripMenuItem performanceMenu;
        private ToolStripMenuItem openVideo1Menu;
        private ToolStripMenuItem openVideo2Menu;
        private ToolStripMenuItem startWebcamMenu;
        private ToolStripMenuItem stopWebcamMenu;
        private ToolStripMenuItem startDesktopMenu;
        private ToolStripMenuItem stopDesktopMenu;
        private ToolStripMenuItem selectCameraMenu;
        private ToolStripMenuItem fullscreenWebcamMenu;
        private ToolStripMenuItem fullscreenDesktopMenu;
        private ToolStripMenuItem fullscreenVideo1Menu;
        private ToolStripMenuItem fullscreenVideo2Menu;
        private ToolStripMenuItem exitMenu;
        private ToolStripMenuItem windowsFullscreenMenu;

        private ToolStrip toolStrip;
        private ToolStripButton btnStartWebcam;
        private ToolStripButton btnStopWebcam;
        private ToolStripButton btnStartDesktop;
        private ToolStripButton btnStopDesktop;
        private ToolStripButton btnOpenVideo1;
        private ToolStripButton btnOpenVideo2;
        private ToolStripButton btnStopVideo1;
        private ToolStripButton btnStopVideo2;
        private ToolStripDropDownButton btnSelectCamera;
        private ToolStripButton btnFullscreenWebcam;
        private ToolStripButton btnFullscreenDesktop;
        private ToolStripButton btnFullscreenVideo1;
        private ToolStripButton btnFullscreenVideo2;
        private ToolStripButton btnWindowsFullscreen;
        private ToolStripDropDownButton btnPerformanceMode;

        private StatusStrip statusStrip;
        private ToolStripStatusLabel statusLabel;

        // Панель управления в полноэкранном режиме
        private Panel controlPanel;
        private Button btnExitFullscreen;
        private Button btnToggleWebcam;
        private Button btnToggleDesktop;
        private Button btnToggleVideo1;
        private Button btnToggleVideo2;
        private Timer controlPanelTimer;
        private bool controlsVisible = true;

        // Переменные для выбора камеры
        private string selectedCameraMoniker = "";
        private string selectedCameraName = "Не выбрана";

        // Флаг для отслеживания инициализации WMP
        private bool wmpInitialized = false;

        // Флаг для отслеживания закрытия формы
        private bool isFormClosing = false;

        // Флаг загрузки формы
        private bool isFormLoaded = false;

        // Блокировка для потокобезопасности
        private object imageLock = new object();
        private object desktopLock = new object();

        // Счётчики FPS
        private int webcamFrameCount = 0;
        private int desktopFrameCount = 0;
        private DateTime lastFpsUpdate = DateTime.Now;
        private System.Windows.Forms.Timer fpsTimer;

        // Перечисление режимов производительности
        private enum PerformanceMode
        {
            Balanced,      // Сбалансированный (по умолчанию)
            VideoPriority, // Приоритет видео
            DesktopPriority // Приоритет рабочего стола
        }

        public MainForm()
        {
            // Инициализируем компоненты формы
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Text = "Мультимедиа Плеер - 4 в 1 (Веб-камера + Экран + 2 видео)";
            this.Size = new Size(1024, 768);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(800, 600);
            this.BackColor = Color.FromArgb(45, 45, 48);
            this.ForeColor = Color.White;
            this.KeyPreview = true;

            // Двойная буферизация для уменьшения мерцания
            this.SetStyle(ControlStyles.DoubleBuffer |
                         ControlStyles.UserPaint |
                         ControlStyles.AllPaintingInWmPaint, true);
            this.UpdateStyles();

            // Обработчики событий
            this.Load += MainForm_Load;
            this.FormClosing += MainForm_FormClosing;
            this.KeyDown += MainForm_KeyDown;
            this.Shown += MainForm_Shown;
            this.MouseMove += MainForm_MouseMove;
            this.MouseClick += MainForm_MouseClick;

            // Создаем UI
            CreateMenu();
            CreateToolbar();
            CreateStatusBar();
            CreateSplitContainers();
            CreatePanels();
            CreateControlPanel();

            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            isFormLoaded = true;
            SafeUpdateStatusLabel("Загрузка камер...");
            LoadCameraList();

            // Инициализируем таймер FPS
            fpsTimer = new System.Windows.Forms.Timer();
            fpsTimer.Interval = 1000;
            fpsTimer.Tick += FpsTimer_Tick;
            fpsTimer.Start();
        }

        private void FpsTimer_Tick(object sender, EventArgs e)
        {
            // Обновляем FPS в статус баре
            UpdateFPS();
        }

        private void UpdateFPS()
        {
            try
            {
                if (this.IsDisposed) return;

                string fpsText = "";

                if (isWebcamRunning)
                {
                    fpsText += "Веб-камера: " + webcamFrameCount.ToString() + " fps | ";
                    webcamFrameCount = 0;
                }

                if (isDesktopCapturing)
                {
                    fpsText += "Экран: " + desktopFrameCount.ToString() + " fps | ";
                    desktopFrameCount = 0;
                }

                // Добавляем информацию о режиме производительности
                fpsText += "Режим: " + GetPerformanceModeName();

                if (!string.IsNullOrEmpty(fpsText))
                {
                    SafeUpdateStatusLabel(fpsText);
                }
            }
            catch { }
        }

        private string GetPerformanceModeName()
        {
            switch (currentPerformanceMode)
            {
                case PerformanceMode.Balanced:
                    return "Сбалансированный";
                case PerformanceMode.VideoPriority:
                    return "Приоритет видео";
                case PerformanceMode.DesktopPriority:
                    return "Приоритет экрана";
                default:
                    return "Неизвестно";
            }
        }

        private void MainForm_Shown(object sender, EventArgs e)
        {
            // Инициализируем WMP после показа формы
            SafeUpdateStatusLabel("Инициализация WMP...");
            InitializeWMPControls();
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                if (isWindowsFullscreen)
                {
                    ExitWindowsFullscreen();
                }
                else
                {
                    ExitAllFullscreen();
                }
            }
            else if (e.KeyCode == Keys.F11)
            {
                if (!isWindowsFullscreen)
                {
                    EnterWindowsFullscreen();
                }
                else
                {
                    ExitWindowsFullscreen();
                }
            }
            else if (e.KeyCode == Keys.F1)
            {
                // Показать/скрыть панель управления в полноэкранном режиме
                if (isWindowsFullscreen)
                {
                    ToggleControlPanel();
                }
            }
            else if (e.KeyCode == Keys.F3)
            {
                // Оптимизация производительности - уменьшение качества
                if (isWindowsFullscreen && isVideo1Playing)
                {
                    OptimizeVideoPerformance(1);
                }
                else if (isWindowsFullscreen && isVideo2Playing)
                {
                    OptimizeVideoPerformance(2);
                }
            }
            else if (e.KeyCode == Keys.F4)
            {
                // Переключение режима производительности
                SwitchPerformanceMode();
            }
        }

        private void OptimizeVideoPerformance(int videoNumber)
        {
            try
            {
                if (videoNumber == 1 && axWMP1 != null)
                {
                    // Уменьшаем настройки качества для лучшей производительности
                    axWMP1.settings.rate = 1.0;
                    axWMP1.settings.volume = 100;
                    MessageBox.Show("Оптимизация видео 1 для полноэкранного режима", "Информация");
                }
                else if (videoNumber == 2 && axWMP2 != null)
                {
                    axWMP2.settings.rate = 1.0;
                    axWMP2.settings.volume = 100;
                    MessageBox.Show("Оптимизация видео 2 для полноэкранного режима", "Информация");
                }
            }
            catch { }
        }

        private void SwitchPerformanceMode()
        {
            // Циклическое переключение режимов производительности
            switch (currentPerformanceMode)
            {
                case PerformanceMode.Balanced:
                    currentPerformanceMode = PerformanceMode.VideoPriority;
                    ApplyVideoPrioritySettings();
                    break;
                case PerformanceMode.VideoPriority:
                    currentPerformanceMode = PerformanceMode.DesktopPriority;
                    ApplyDesktopPrioritySettings();
                    break;
                case PerformanceMode.DesktopPriority:
                    currentPerformanceMode = PerformanceMode.Balanced;
                    ApplyBalancedSettings();
                    break;
            }

            UpdatePerformanceUI();
            SafeUpdateStatusLabel("Режим производительности: " + GetPerformanceModeName());
        }

        private void ApplyVideoPrioritySettings()
        {
            // Приоритет видео: уменьшаем FPS экрана, увеличиваем интервалы
            if (isDesktopCapturing && desktopTimer != null)
            {
                desktopTimer.Interval = 200; // 5 FPS
                desktopFPS = 5;
            }

            // Уменьшаем разрешение экрана для экономии ресурсов
            desktopResolution = new Size(800, 600);

            // Оптимизируем WMP
            OptimizeWMPForPerformance();
        }

        private void ApplyDesktopPrioritySettings()
        {
            // Приоритет экрана: увеличиваем FPS экрана
            if (isDesktopCapturing && desktopTimer != null)
            {
                desktopTimer.Interval = 100; // 10 FPS
                desktopFPS = 10;
            }

            // Восстанавливаем разрешение экрана
            desktopResolution = new Size(1024, 768);
        }

        private void ApplyBalancedSettings()
        {
            // Сбалансированный режим
            if (isDesktopCapturing && desktopTimer != null)
            {
                desktopTimer.Interval = 150; // ~7 FPS
                desktopFPS = 7;
            }

            desktopResolution = new Size(1024, 768);
        }

        private void OptimizeWMPForPerformance()
        {
            try
            {
                if (isVideo1Playing && axWMP1 != null)
                {
                    axWMP1.settings.rate = 1.0;
                    axWMP1.stretchToFit = true;
                }

                if (isVideo2Playing && axWMP2 != null)
                {
                    axWMP2.settings.rate = 1.0;
                    axWMP2.stretchToFit = true;
                }
            }
            catch { }
        }

        private void MainForm_MouseMove(object sender, MouseEventArgs e)
        {
            // В полноэкранном режиме показываем панель управления при движении мыши
            if (isWindowsFullscreen && controlPanel != null && !controlPanel.Visible)
            {
                ShowControlPanel();
                ResetControlPanelTimer();
            }
        }

        private void MainForm_MouseClick(object sender, MouseEventArgs e)
        {
            // В полноэкранном режиме клик переключает видимость панели управления
            if (isWindowsFullscreen && controlPanel != null)
            {
                if (controlPanel.Visible && controlPanel.ClientRectangle.Contains(controlPanel.PointToClient(Cursor.Position)))
                {
                    // Клик внутри панели управления - ничего не делаем
                    return;
                }
                ToggleControlPanel();
            }
        }

        private void ExitAllFullscreen()
        {
            if (isVideo1Fullscreen) ExitFullscreenVideo1();
            if (isVideo2Fullscreen) ExitFullscreenVideo2();
            if (isWebcamFullscreen) ExitFullscreenWebcam();
            if (isDesktopFullscreen) ExitFullscreenDesktop();
        }

        private void CreateMenu()
        {
            menuStrip = new MenuStrip();
            menuStrip.BackColor = Color.FromArgb(30, 30, 30);
            menuStrip.ForeColor = Color.White;

            fileMenu = new ToolStripMenuItem("Файл");
            openVideo1Menu = new ToolStripMenuItem("Открыть видео 1");
            openVideo1Menu.Click += OpenVideo1Menu_Click;
            openVideo2Menu = new ToolStripMenuItem("Открыть видео 2");
            openVideo2Menu.Click += OpenVideo2Menu_Click;
            exitMenu = new ToolStripMenuItem("Выход");
            exitMenu.Click += ExitMenu_Click;

            fileMenu.DropDownItems.Add(openVideo1Menu);
            fileMenu.DropDownItems.Add(openVideo2Menu);
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(exitMenu);

            settingsMenu = new ToolStripMenuItem("Настройки");
            startWebcamMenu = new ToolStripMenuItem("Запустить веб-камеру");
            startWebcamMenu.Click += StartWebcamMenu_Click;
            stopWebcamMenu = new ToolStripMenuItem("Остановить веб-камеру");
            stopWebcamMenu.Click += StopWebcamMenu_Click;
            selectCameraMenu = new ToolStripMenuItem("Выбрать камеру...");
            selectCameraMenu.Click += SelectCameraMenu_Click;
            startDesktopMenu = new ToolStripMenuItem("Запустить захват экрана");
            startDesktopMenu.Click += StartDesktopMenu_Click;
            stopDesktopMenu = new ToolStripMenuItem("Остановить захват экрана");
            stopDesktopMenu.Click += StopDesktopMenu_Click;

            settingsMenu.DropDownItems.Add(startWebcamMenu);
            settingsMenu.DropDownItems.Add(stopWebcamMenu);
            settingsMenu.DropDownItems.Add(new ToolStripSeparator());
            settingsMenu.DropDownItems.Add(selectCameraMenu);
            settingsMenu.DropDownItems.Add(new ToolStripSeparator());
            settingsMenu.DropDownItems.Add(startDesktopMenu);
            settingsMenu.DropDownItems.Add(stopDesktopMenu);

            viewMenu = new ToolStripMenuItem("Вид");
            windowsFullscreenMenu = new ToolStripMenuItem("Полноэкранный режим Windows (F11)");
            windowsFullscreenMenu.Click += (s, e) => ToggleWindowsFullscreen();
            fullscreenWebcamMenu = new ToolStripMenuItem("Веб-камера во весь экран");
            fullscreenWebcamMenu.Click += (s, e) => ToggleFullscreen(1);
            fullscreenDesktopMenu = new ToolStripMenuItem("Рабочий стол во весь экран");
            fullscreenDesktopMenu.Click += (s, e) => ToggleFullscreen(2);
            fullscreenVideo1Menu = new ToolStripMenuItem("Видео 1 во весь экран");
            fullscreenVideo1Menu.Click += (s, e) => ToggleFullscreen(3);
            fullscreenVideo2Menu = new ToolStripMenuItem("Видео 2 во весь экран");
            fullscreenVideo2Menu.Click += (s, e) => ToggleFullscreen(4);

            viewMenu.DropDownItems.Add(windowsFullscreenMenu);
            viewMenu.DropDownItems.Add(new ToolStripSeparator());
            viewMenu.DropDownItems.Add(fullscreenWebcamMenu);
            viewMenu.DropDownItems.Add(fullscreenDesktopMenu);
            viewMenu.DropDownItems.Add(fullscreenVideo1Menu);
            viewMenu.DropDownItems.Add(fullscreenVideo2Menu);

            // Новое меню производительности
            performanceMenu = new ToolStripMenuItem("Производительность");
            ToolStripMenuItem balancedModeMenu = new ToolStripMenuItem("Сбалансированный режим (F4)");
            balancedModeMenu.Click += (s, e) => SetPerformanceMode(PerformanceMode.Balanced);
            ToolStripMenuItem videoPriorityMenu = new ToolStripMenuItem("Приоритет видео (F4)");
            videoPriorityMenu.Click += (s, e) => SetPerformanceMode(PerformanceMode.VideoPriority);
            ToolStripMenuItem desktopPriorityMenu = new ToolStripMenuItem("Приоритет экрана (F4)");
            desktopPriorityMenu.Click += (s, e) => SetPerformanceMode(PerformanceMode.DesktopPriority);

            performanceMenu.DropDownItems.Add(balancedModeMenu);
            performanceMenu.DropDownItems.Add(videoPriorityMenu);
            performanceMenu.DropDownItems.Add(desktopPriorityMenu);

            menuStrip.Items.Add(fileMenu);
            menuStrip.Items.Add(settingsMenu);
            menuStrip.Items.Add(viewMenu);
            menuStrip.Items.Add(performanceMenu);

            this.Controls.Add(menuStrip);
            this.MainMenuStrip = menuStrip;
        }

        private void SetPerformanceMode(PerformanceMode mode)
        {
            currentPerformanceMode = mode;

            switch (mode)
            {
                case PerformanceMode.Balanced:
                    ApplyBalancedSettings();
                    break;
                case PerformanceMode.VideoPriority:
                    ApplyVideoPrioritySettings();
                    break;
                case PerformanceMode.DesktopPriority:
                    ApplyDesktopPrioritySettings();
                    break;
            }

            UpdatePerformanceUI();
            SafeUpdateStatusLabel("Установлен режим: " + GetPerformanceModeName());
        }

        private void UpdatePerformanceUI()
        {
            try
            {
                if (btnPerformanceMode != null)
                {
                    btnPerformanceMode.Text = "Произв: " + GetPerformanceModeName();

                    // Меняем цвет в зависимости от режима
                    switch (currentPerformanceMode)
                    {
                        case PerformanceMode.Balanced:
                            btnPerformanceMode.BackColor = Color.Gray;
                            break;
                        case PerformanceMode.VideoPriority:
                            btnPerformanceMode.BackColor = Color.Green;
                            break;
                        case PerformanceMode.DesktopPriority:
                            btnPerformanceMode.BackColor = Color.Blue;
                            break;
                    }
                }
            }
            catch { }
        }

        private void CreateToolbar()
        {
            toolStrip = new ToolStrip();
            toolStrip.Padding = new Padding(2);
            toolStrip.BackColor = Color.FromArgb(60, 60, 60);
            toolStrip.ForeColor = Color.White;

            btnSelectCamera = new ToolStripDropDownButton("Камера: " + selectedCameraName);
            btnSelectCamera.Click += SelectCameraMenu_Click;

            btnStartWebcam = new ToolStripButton("▶ Веб-камера");
            btnStartWebcam.Click += StartWebcamMenu_Click;
            btnStopWebcam = new ToolStripButton("⏹ Веб-камера");
            btnStopWebcam.Click += StopWebcamMenu_Click;
            btnStopWebcam.Enabled = false;

            btnStartDesktop = new ToolStripButton("▶ Экран");
            btnStartDesktop.Click += StartDesktopMenu_Click;
            btnStopDesktop = new ToolStripButton("⏹ Экран");
            btnStopDesktop.Click += StopDesktopMenu_Click;
            btnStopDesktop.Enabled = false;

            btnOpenVideo1 = new ToolStripButton("📁 Видео 1");
            btnOpenVideo1.Click += OpenVideo1Menu_Click;
            btnOpenVideo1.Enabled = false;
            btnOpenVideo2 = new ToolStripButton("📁 Видео 2");
            btnOpenVideo2.Click += OpenVideo2Menu_Click;
            btnOpenVideo2.Enabled = false;

            btnStopVideo1 = new ToolStripButton("⏹ Видео 1");
            btnStopVideo1.Click += (s, e) => StopVideo(1);
            btnStopVideo1.Enabled = false;
            btnStopVideo2 = new ToolStripButton("⏹ Видео 2");
            btnStopVideo2.Click += (s, e) => StopVideo(2);
            btnStopVideo2.Enabled = false;

            btnFullscreenWebcam = new ToolStripButton("⛶ Веб-камера");
            btnFullscreenWebcam.Click += (s, e) => ToggleFullscreen(1);
            btnFullscreenWebcam.Enabled = false;
            btnFullscreenDesktop = new ToolStripButton("⛶ Экран");
            btnFullscreenDesktop.Click += (s, e) => ToggleFullscreen(2);
            btnFullscreenDesktop.Enabled = false;
            btnFullscreenVideo1 = new ToolStripButton("⛶ Видео 1");
            btnFullscreenVideo1.Click += (s, e) => ToggleFullscreen(3);
            btnFullscreenVideo1.Enabled = false;
            btnFullscreenVideo2 = new ToolStripButton("⛶ Видео 2");
            btnFullscreenVideo2.Click += (s, e) => ToggleFullscreen(4);
            btnFullscreenVideo2.Enabled = false;

            btnWindowsFullscreen = new ToolStripButton("⛶ ПОЛНЫЙ ЭКРАН");
            btnWindowsFullscreen.Click += (s, e) => ToggleWindowsFullscreen();
            btnWindowsFullscreen.BackColor = Color.DarkBlue;
            btnWindowsFullscreen.ForeColor = Color.White;

            // Новая кнопка режима производительности
            btnPerformanceMode = new ToolStripDropDownButton("Произв: " + GetPerformanceModeName());
            btnPerformanceMode.DropDownItems.Add("Сбалансированный (F4)", null, (s, e) => SetPerformanceMode(PerformanceMode.Balanced));
            btnPerformanceMode.DropDownItems.Add("Приоритет видео (F4)", null, (s, e) => SetPerformanceMode(PerformanceMode.VideoPriority));
            btnPerformanceMode.DropDownItems.Add("Приоритет экрана (F4)", null, (s, e) => SetPerformanceMode(PerformanceMode.DesktopPriority));

            toolStrip.Items.Add(btnSelectCamera);
            toolStrip.Items.Add(new ToolStripSeparator());
            toolStrip.Items.Add(btnStartWebcam);
            toolStrip.Items.Add(btnStopWebcam);
            toolStrip.Items.Add(btnFullscreenWebcam);
            toolStrip.Items.Add(new ToolStripSeparator());
            toolStrip.Items.Add(btnStartDesktop);
            toolStrip.Items.Add(btnStopDesktop);
            toolStrip.Items.Add(btnFullscreenDesktop);
            toolStrip.Items.Add(new ToolStripSeparator());
            toolStrip.Items.Add(btnOpenVideo1);
            toolStrip.Items.Add(btnStopVideo1);
            toolStrip.Items.Add(btnFullscreenVideo1);
            toolStrip.Items.Add(new ToolStripSeparator());
            toolStrip.Items.Add(btnOpenVideo2);
            toolStrip.Items.Add(btnStopVideo2);
            toolStrip.Items.Add(btnFullscreenVideo2);
            toolStrip.Items.Add(new ToolStripSeparator());
            toolStrip.Items.Add(btnPerformanceMode);
            toolStrip.Items.Add(new ToolStripSeparator());
            toolStrip.Items.Add(btnWindowsFullscreen);

            this.Controls.Add(toolStrip);
        }

        private void CreateStatusBar()
        {
            statusStrip = new StatusStrip();
            statusStrip.BackColor = Color.FromArgb(30, 30, 30);
            statusStrip.ForeColor = Color.White;

            statusLabel = new ToolStripStatusLabel("Инициализация...");
            statusStrip.Items.Add(statusLabel);
            this.Controls.Add(statusStrip);
        }

        private void CreateControlPanel()
        {
            controlPanel = new Panel();
            controlPanel.BackColor = Color.FromArgb(80, 80, 80, 200); // Полупрозрачный
            controlPanel.Height = 60;
            controlPanel.Dock = DockStyle.Bottom;
            controlPanel.Visible = false;
            controlPanel.Padding = new Padding(10);

            btnExitFullscreen = new Button();
            btnExitFullscreen.Text = "Выйти из полноэкранного режима (ESC)";
            btnExitFullscreen.BackColor = Color.Red;
            btnExitFullscreen.ForeColor = Color.White;
            btnExitFullscreen.Height = 40;
            btnExitFullscreen.Width = 250;
            btnExitFullscreen.Click += (s, e) => ExitWindowsFullscreen();

            btnToggleWebcam = new Button();
            btnToggleWebcam.Text = "Веб-камера";
            btnToggleWebcam.BackColor = Color.Gray;
            btnToggleWebcam.ForeColor = Color.White;
            btnToggleWebcam.Height = 40;
            btnToggleWebcam.Width = 120;
            btnToggleWebcam.Click += (s, e) => ToggleFullscreen(1);

            btnToggleDesktop = new Button();
            btnToggleDesktop.Text = "Рабочий стол";
            btnToggleDesktop.BackColor = Color.Gray;
            btnToggleDesktop.ForeColor = Color.White;
            btnToggleDesktop.Height = 40;
            btnToggleDesktop.Width = 120;
            btnToggleDesktop.Click += (s, e) => ToggleFullscreen(2);

            btnToggleVideo1 = new Button();
            btnToggleVideo1.Text = "Видео 1";
            btnToggleVideo1.BackColor = Color.Gray;
            btnToggleVideo1.ForeColor = Color.White;
            btnToggleVideo1.Height = 40;
            btnToggleVideo1.Width = 120;
            btnToggleVideo1.Click += (s, e) => ToggleFullscreen(3);

            btnToggleVideo2 = new Button();
            btnToggleVideo2.Text = "Видео 2";
            btnToggleVideo2.BackColor = Color.Gray;
            btnToggleVideo2.ForeColor = Color.White;
            btnToggleVideo2.Height = 40;
            btnToggleVideo2.Width = 120;
            btnToggleVideo2.Click += (s, e) => ToggleFullscreen(4);

            FlowLayoutPanel flowPanel = new FlowLayoutPanel();
            flowPanel.Dock = DockStyle.Fill;
            flowPanel.FlowDirection = FlowDirection.LeftToRight;
            flowPanel.Controls.Add(btnExitFullscreen);
            flowPanel.Controls.Add(btnToggleWebcam);
            flowPanel.Controls.Add(btnToggleDesktop);
            flowPanel.Controls.Add(btnToggleVideo1);
            flowPanel.Controls.Add(btnToggleVideo2);

            controlPanel.Controls.Add(flowPanel);
            this.Controls.Add(controlPanel);

            // Таймер для автоматического скрытия панели управления
            controlPanelTimer = new Timer();
            controlPanelTimer.Interval = 3000; // 3 секунды
            controlPanelTimer.Tick += (s, e) =>
            {
                if (isWindowsFullscreen && controlPanel.Visible)
                {
                    HideControlPanel();
                }
            };
        }

        private void ShowControlPanel()
        {
            if (controlPanel != null && isWindowsFullscreen)
            {
                controlPanel.Visible = true;
                controlsVisible = true;
            }
        }

        private void HideControlPanel()
        {
            if (controlPanel != null)
            {
                controlPanel.Visible = false;
                controlsVisible = false;
            }
        }

        private void ToggleControlPanel()
        {
            if (controlPanel != null && isWindowsFullscreen)
            {
                if (controlsVisible)
                {
                    HideControlPanel();
                }
                else
                {
                    ShowControlPanel();
                    ResetControlPanelTimer();
                }
            }
        }

        private void ResetControlPanelTimer()
        {
            if (controlPanelTimer != null)
            {
                controlPanelTimer.Stop();
                controlPanelTimer.Start();
            }
        }

        private void CreateSplitContainers()
        {
            splitContainer1 = new SplitContainer();
            splitContainer1.Dock = DockStyle.Fill;
            splitContainer1.Orientation = Orientation.Vertical;
            splitContainer1.SplitterDistance = this.ClientSize.Width / 2;
            splitContainer1.SplitterWidth = 8;
            splitContainer1.BackColor = Color.FromArgb(60, 60, 60);
            splitContainer1.ForeColor = Color.White;

            splitContainer2 = new SplitContainer();
            splitContainer2.Dock = DockStyle.Fill;
            splitContainer2.Orientation = Orientation.Horizontal;
            splitContainer2.SplitterDistance = this.ClientSize.Height / 2;
            splitContainer2.SplitterWidth = 8;
            splitContainer2.BackColor = Color.FromArgb(60, 60, 60);
            splitContainer2.ForeColor = Color.White;

            splitContainer3 = new SplitContainer();
            splitContainer3.Dock = DockStyle.Fill;
            splitContainer3.Orientation = Orientation.Horizontal;
            splitContainer3.SplitterDistance = this.ClientSize.Height / 2;
            splitContainer3.SplitterWidth = 8;
            splitContainer3.BackColor = Color.FromArgb(60, 60, 60);
            splitContainer3.ForeColor = Color.White;

            splitContainer1.Panel1.Controls.Add(splitContainer2);
            splitContainer1.Panel2.Controls.Add(splitContainer3);

            this.Resize += (s, e) =>
            {
                if (splitContainer1 != null && !splitContainer1.IsDisposed)
                {
                    // В обычном режиме сохраняем пропорции
                    if (!isWebcamFullscreen && !isDesktopFullscreen && !isVideo1Fullscreen && !isVideo2Fullscreen && !isWindowsFullscreen)
                    {
                        splitContainer1.SplitterDistance = this.ClientSize.Width / 2;
                        if (splitContainer2 != null) splitContainer2.SplitterDistance = this.ClientSize.Height / 2;
                        if (splitContainer3 != null) splitContainer3.SplitterDistance = this.ClientSize.Height / 2;
                    }
                }
            };

            this.Controls.Add(splitContainer1);
            splitContainer1.BringToFront();
        }

        private void CreatePanels()
        {
            // Панель для веб-камеры
            panelWebcam = new Panel();
            panelWebcam.Dock = DockStyle.Fill;
            panelWebcam.BackColor = Color.FromArgb(30, 30, 30);
            panelWebcam.BorderStyle = BorderStyle.FixedSingle;
            panelWebcam.ForeColor = Color.White;
            panelWebcam.Name = "panelWebcam";

            Label labelWebcam = new Label();
            labelWebcam.Name = "lblWebcam";
            labelWebcam.Text = "Веб-камера: " + selectedCameraName;
            labelWebcam.ForeColor = Color.White;
            labelWebcam.BackColor = Color.FromArgb(70, 70, 70);
            labelWebcam.Dock = DockStyle.Top;
            labelWebcam.TextAlign = ContentAlignment.MiddleCenter;
            labelWebcam.Height = 30;
            labelWebcam.Font = new Font("Arial", 9, FontStyle.Bold);

            pictureBoxWebcam = new PictureBox();
            pictureBoxWebcam.Dock = DockStyle.Fill;
            pictureBoxWebcam.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBoxWebcam.BackColor = Color.Black;
            pictureBoxWebcam.BorderStyle = BorderStyle.Fixed3D;

            // Включаем двойную буферизацию
            SetDoubleBuffered(pictureBoxWebcam);

            panelWebcam.Controls.Add(pictureBoxWebcam);
            panelWebcam.Controls.Add(labelWebcam);
            splitContainer2.Panel1.Controls.Add(panelWebcam);

            // Панель для рабочего стола
            panelDesktop = new Panel();
            panelDesktop.Dock = DockStyle.Fill;
            panelDesktop.BackColor = Color.FromArgb(30, 30, 30);
            panelDesktop.BorderStyle = BorderStyle.FixedSingle;
            panelDesktop.ForeColor = Color.White;
            panelDesktop.Name = "panelDesktop";

            Label labelDesktop = new Label();
            labelDesktop.Name = "lblDesktop";
            labelDesktop.Text = "Рабочий стол";
            labelDesktop.ForeColor = Color.White;
            labelDesktop.BackColor = Color.FromArgb(70, 70, 70);
            labelDesktop.Dock = DockStyle.Top;
            labelDesktop.TextAlign = ContentAlignment.MiddleCenter;
            labelDesktop.Height = 30;
            labelDesktop.Font = new Font("Arial", 9, FontStyle.Bold);

            pictureBoxDesktop = new PictureBox();
            pictureBoxDesktop.Dock = DockStyle.Fill;
            pictureBoxDesktop.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBoxDesktop.BackColor = Color.Black;
            pictureBoxDesktop.BorderStyle = BorderStyle.Fixed3D;

            // Включаем двойную буферизацию
            SetDoubleBuffered(pictureBoxDesktop);

            panelDesktop.Controls.Add(pictureBoxDesktop);
            panelDesktop.Controls.Add(labelDesktop);
            splitContainer2.Panel2.Controls.Add(panelDesktop);

            // Панель для видео 1
            panelVideo1 = new Panel();
            panelVideo1.Dock = DockStyle.Fill;
            panelVideo1.BackColor = Color.FromArgb(30, 30, 30);
            panelVideo1.BorderStyle = BorderStyle.FixedSingle;
            panelVideo1.ForeColor = Color.White;
            panelVideo1.Name = "panelVideo1";

            Label labelVideo1 = new Label();
            labelVideo1.Name = "lblVideo1";
            labelVideo1.Text = "Видео 1 (Ожидание WMP...)";
            labelVideo1.ForeColor = Color.White;
            labelVideo1.BackColor = Color.FromArgb(70, 70, 70);
            labelVideo1.Dock = DockStyle.Top;
            labelVideo1.TextAlign = ContentAlignment.MiddleCenter;
            labelVideo1.Height = 30;
            labelVideo1.Font = new Font("Arial", 9, FontStyle.Bold);

            panelVideo1.Controls.Add(labelVideo1);
            splitContainer3.Panel1.Controls.Add(panelVideo1);

            // Панель для видео 2
            panelVideo2 = new Panel();
            panelVideo2.Dock = DockStyle.Fill;
            panelVideo2.BackColor = Color.FromArgb(30, 30, 30);
            panelVideo2.BorderStyle = BorderStyle.FixedSingle;
            panelVideo2.ForeColor = Color.White;
            panelVideo2.Name = "panelVideo2";

            Label labelVideo2 = new Label();
            labelVideo2.Name = "lblVideo2";
            labelVideo2.Text = "Видео 2 (Ожидание WMP...)";
            labelVideo2.ForeColor = Color.White;
            labelVideo2.BackColor = Color.FromArgb(70, 70, 70);
            labelVideo2.Dock = DockStyle.Top;
            labelVideo2.TextAlign = ContentAlignment.MiddleCenter;
            labelVideo2.Height = 30;
            labelVideo2.Font = new Font("Arial", 9, FontStyle.Bold);

            panelVideo2.Controls.Add(labelVideo2);
            splitContainer3.Panel2.Controls.Add(panelVideo2);
        }

        // Метод для включения двойной буферизации
        private void SetDoubleBuffered(Control control)
        {
            if (System.Windows.Forms.SystemInformation.TerminalServerSession)
                return;

            System.Reflection.PropertyInfo aProp =
                typeof(Control).GetProperty(
                    "DoubleBuffered",
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance);

            aProp.SetValue(control, true, null);
        }

        private void InitializeWMPControls()
        {
            if (wmpInitialized || !isFormLoaded) return;

            try
            {
                SafeUpdateStatusLabel("Инициализация Windows Media Player...");

                if (this.IsHandleCreated && !this.IsDisposed)
                {
                    this.Invoke(new Action(() =>
                    {
                        try
                        {
                            // Создаем WMP контрол для видео 1
                            axWMP1 = new AxWMPLib.AxWindowsMediaPlayer();
                            ((System.ComponentModel.ISupportInitialize)axWMP1).BeginInit();

                            axWMP1.Name = "axWMP1";
                            axWMP1.Dock = DockStyle.Fill;
                            axWMP1.Enabled = true;
                            axWMP1.Visible = false;

                            try
                            {
                                // Оптимизация WMP для лучшей производительности
                                axWMP1.uiMode = "none";
                                axWMP1.stretchToFit = true;
                                axWMP1.settings.autoStart = false;
                                axWMP1.settings.enableErrorDialogs = false;
                                axWMP1.settings.setMode("loop", false);
                                axWMP1.settings.volume = 100;

                                // Отключаем визуальные эффекты для производительности
                                try { axWMP1.settings.setMode("shuffle", false); }
                                catch { }
                                try { axWMP1.settings.setMode("autoRewind", false); }
                                catch { }
                            }
                            catch { }

                            panelVideo1.Controls.Add(axWMP1);
                            axWMP1.BringToFront();
                            ((System.ComponentModel.ISupportInitialize)axWMP1).EndInit();

                            // Создаем WMP контрол для видео 2
                            axWMP2 = new AxWMPLib.AxWindowsMediaPlayer();
                            ((System.ComponentModel.ISupportInitialize)axWMP2).BeginInit();

                            axWMP2.Name = "axWMP2";
                            axWMP2.Dock = DockStyle.Fill;
                            axWMP2.Enabled = true;
                            axWMP2.Visible = false;

                            try
                            {
                                axWMP2.uiMode = "none";
                                axWMP2.stretchToFit = true;
                                axWMP2.settings.autoStart = false;
                                axWMP2.settings.enableErrorDialogs = false;
                                axWMP2.settings.setMode("loop", false);
                                axWMP2.settings.volume = 100;

                                try { axWMP2.settings.setMode("shuffle", false); }
                                catch { }
                                try { axWMP2.settings.setMode("autoRewind", false); }
                                catch { }
                            }
                            catch { }

                            panelVideo2.Controls.Add(axWMP2);
                            axWMP2.BringToFront();
                            ((System.ComponentModel.ISupportInitialize)axWMP2).EndInit();

                            wmpInitialized = true;

                            // Включаем кнопки видео
                            btnOpenVideo1.Enabled = true;
                            btnOpenVideo2.Enabled = true;

                            // Обновляем метки
                            SafeUpdateVideoLabels("Готов");

                            SafeUpdateStatusLabel("WMP плееры готовы к работе");
                        }
                        catch (Exception ex)
                        {
                            string errorMsg = "Ошибка инициализации WMP: " + ex.Message;
                            MessageBox.Show(errorMsg, "Ошибка WMP", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            SafeUpdateStatusLabel("Ошибка WMP");
                            SafeUpdateVideoLabels("Ошибка");
                        }
                    }));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Критическая ошибка WMP: " + ex.Message, "Ошибка");
            }
        }

        private void SafeUpdateStatusLabel(string text)
        {
            if (statusLabel == null || this.IsDisposed) return;

            if (this.InvokeRequired)
            {
                try
                {
                    this.Invoke(new Action(() =>
                    {
                        if (statusLabel != null && !statusLabel.IsDisposed)
                            statusLabel.Text = text;
                    }));
                }
                catch { }
            }
            else
            {
                if (statusLabel != null && !statusLabel.IsDisposed)
                    statusLabel.Text = text;
            }
        }

        private void SafeUpdateVideoLabels(string status)
        {
            try
            {
                if (panelVideo1 == null || panelVideo2 == null || this.IsDisposed) return;

                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() =>
                    {
                        UpdateVideoLabelsInternal(status);
                    }));
                }
                else
                {
                    UpdateVideoLabelsInternal(status);
                }
            }
            catch { }
        }

        private void UpdateVideoLabelsInternal(string status)
        {
            try
            {
                foreach (Control ctrl in panelVideo1.Controls)
                {
                    if (ctrl is Label && ctrl.Name == "lblVideo1")
                    {
                        ((Label)ctrl).Text = "Видео 1 (" + status + ")";
                        break;
                    }
                }
                foreach (Control ctrl in panelVideo2.Controls)
                {
                    if (ctrl is Label && ctrl.Name == "lblVideo2")
                    {
                        ((Label)ctrl).Text = "Видео 2 (" + status + ")";
                        break;
                    }
                }
            }
            catch { }
        }

        private bool IsWMPReady(AxWMPLib.AxWindowsMediaPlayer wmp)
        {
            try
            {
                return wmp != null && !wmp.IsDisposed && wmpInitialized;
            }
            catch
            {
                return false;
            }
        }

        #region Полноэкранный режим Windows (во весь экран)

        private void ToggleWindowsFullscreen()
        {
            if (isWindowsFullscreen)
                ExitWindowsFullscreen();
            else
                EnterWindowsFullscreen();
        }

        private void EnterWindowsFullscreen()
        {
            try
            {
                // Выходим из всех внутренних полноэкранных режимов
                ExitAllFullscreen();

                // Сохраняем текущее состояние окна
                savedBorderStyle = this.FormBorderStyle;
                savedTopMost = this.TopMost;
                savedBounds = this.Bounds;
                savedWindowState = this.WindowState;

                // Скрываем меню, тулбар и статус бар
                menuStrip.Visible = false;
                toolStrip.Visible = false;
                statusStrip.Visible = false;

                // Устанавливаем окно во весь экран
                this.FormBorderStyle = FormBorderStyle.None;
                this.WindowState = FormWindowState.Normal;
                this.TopMost = true;

                // Получаем разрешение экрана
                Rectangle screenBounds = Screen.PrimaryScreen.Bounds;
                this.Bounds = screenBounds;

                // Оптимизация для видео в полноэкранном режиме
                OptimizeForFullscreen();

                // Показываем панель управления
                ShowControlPanel();
                ResetControlPanelTimer();

                // Обновляем статус
                isWindowsFullscreen = true;
                UpdateFullscreenUI();
                SafeUpdateStatusLabel("Полноэкранный режим Windows (ESC для выхода)");

                // Фокус на форму для обработки клавиш
                this.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка входа в полноэкранный режим Windows: " + ex.Message, "Ошибка");
            }
        }

        private void OptimizeForFullscreen()
        {
            try
            {
                // Автоматически переключаемся в режим приоритета видео при полноэкранном режиме
                if (isVideo1Playing || isVideo2Playing)
                {
                    SetPerformanceMode(PerformanceMode.VideoPriority);
                }

                // Оптимизация для WMP в полноэкранном режиме
                if (isVideo1Playing && axWMP1 != null && IsWMPReady(axWMP1))
                {
                    // Принудительная перерисовка и сброс буферов
                    axWMP1.Invalidate();
                    axWMP1.Update();

                    // Устанавливаем оптимальные настройки
                    axWMP1.settings.rate = 1.0;
                    axWMP1.settings.volume = 100;

                    // Применяем настройки растягивания
                    axWMP1.stretchToFit = true;

                    // Пробуем включить аппаратное ускорение если доступно
                    try
                    {
                        axWMP1.settings.enableErrorDialogs = false;
                    }
                    catch { }
                }

                if (isVideo2Playing && axWMP2 != null && IsWMPReady(axWMP2))
                {
                    axWMP2.Invalidate();
                    axWMP2.Update();
                    axWMP2.settings.rate = 1.0;
                    axWMP2.settings.volume = 100;
                    axWMP2.stretchToFit = true;

                    try
                    {
                        axWMP2.settings.enableErrorDialogs = false;
                    }
                    catch { }
                }

                // Уменьшаем интервал таймера захвата рабочего стола для лучшего FPS
                if (isDesktopCapturing && desktopTimer != null)
                {
                    // В полноэкранном режиме уменьшаем FPS экрана еще больше
                    desktopTimer.Interval = 250; // 4 FPS
                }
            }
            catch { }
        }

        private void ExitWindowsFullscreen()
        {
            try
            {
                // Восстанавливаем состояние окна
                this.FormBorderStyle = savedBorderStyle;
                this.TopMost = savedTopMost;
                this.WindowState = savedWindowState;
                this.Bounds = savedBounds;

                // Показываем меню, тулбар и статус бар
                menuStrip.Visible = true;
                toolStrip.Visible = true;
                statusStrip.Visible = true;

                // Восстанавливаем настройки производительности
                RestorePerformanceSettings();

                // Скрываем панель управления
                HideControlPanel();
                if (controlPanelTimer != null)
                    controlPanelTimer.Stop();

                // Обновляем статус
                isWindowsFullscreen = false;
                UpdateFullscreenUI();
                SafeUpdateStatusLabel("Обычный режим");

                // Фокус на форму
                this.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка выхода из полноэкранного режима Windows: " + ex.Message, "Ошибка");
            }
        }

        private void RestorePerformanceSettings()
        {
            // Восстанавливаем нормальные настройки производительности
            switch (currentPerformanceMode)
            {
                case PerformanceMode.Balanced:
                    ApplyBalancedSettings();
                    break;
                case PerformanceMode.VideoPriority:
                    ApplyVideoPrioritySettings();
                    break;
                case PerformanceMode.DesktopPriority:
                    ApplyDesktopPrioritySettings();
                    break;
            }
        }

        #endregion

        #region Улучшенный полноэкранный режим внутри окна

        private void ToggleFullscreen(int windowNumber)
        {
            switch (windowNumber)
            {
                case 1:
                    if (!isWebcamRunning)
                    {
                        MessageBox.Show("Веб-камера не запущена!", "Ошибка");
                        return;
                    }

                    if (isWebcamFullscreen)
                        ExitFullscreenWebcam();
                    else
                        EnterFullscreenWebcam();
                    break;

                case 2:
                    if (!isDesktopCapturing)
                    {
                        MessageBox.Show("Захват экрана не запущен!", "Ошибка");
                        return;
                    }

                    if (isDesktopFullscreen)
                        ExitFullscreenDesktop();
                    else
                        EnterFullscreenDesktop();
                    break;

                case 3:
                    if (!isVideo1Playing || axWMP1 == null || !IsWMPReady(axWMP1))
                    {
                        MessageBox.Show("Видео 1 не загружено или WMP не готов!", "Ошибка");
                        return;
                    }

                    if (isVideo1Fullscreen)
                        ExitFullscreenVideo1();
                    else
                        EnterFullscreenVideo1();
                    break;

                case 4:
                    if (!isVideo2Playing || axWMP2 == null || !IsWMPReady(axWMP2))
                    {
                        MessageBox.Show("Видео 2 не загружено или WMP не готов!", "Ошибка");
                        return;
                    }

                    if (isVideo2Fullscreen)
                        ExitFullscreenVideo2();
                    else
                        EnterFullscreenVideo2();
                    break;
            }
        }

        private void EnterFullscreenWebcam()
        {
            try
            {
                // Выходим из других полноэкранных режимов
                ExitAllFullscreen();

                // Сохраняем текущее состояние
                SaveCurrentLayout();

                // Скрываем другие панели
                panelDesktop.Visible = false;
                panelVideo1.Visible = false;
                panelVideo2.Visible = false;

                // Скрываем сплитконтейнеры
                splitContainer1.Visible = false;
                splitContainer2.Visible = false;
                splitContainer3.Visible = false;

                // Переносим панель веб-камеры прямо на форму
                panelWebcam.Parent = this;
                panelWebcam.Dock = DockStyle.Fill;
                panelWebcam.BringToFront();

                // Обновляем статус
                isWebcamFullscreen = true;
                UpdateFullscreenUI();
                SafeUpdateStatusLabel("Веб-камера: полноэкранный режим (ESC для выхода)");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка входа в полноэкранный режим: " + ex.Message, "Ошибка");
            }
        }

        private void ExitFullscreenWebcam()
        {
            try
            {
                // Возвращаем панель обратно в splitContainer2.Panel1
                panelWebcam.Parent = splitContainer2.Panel1;
                panelWebcam.Dock = DockStyle.Fill;

                // Показываем сплитконтейнеры
                splitContainer1.Visible = true;
                splitContainer2.Visible = true;
                splitContainer3.Visible = true;

                // Восстанавливаем состояние
                RestoreLayout();

                // Показываем все панели
                panelDesktop.Visible = true;
                panelVideo1.Visible = true;
                panelVideo2.Visible = true;

                // Обновляем статус
                isWebcamFullscreen = false;
                UpdateFullscreenUI();
                SafeUpdateStatusLabel("Веб-камера: обычный режим");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка выхода из полноэкранного режима: " + ex.Message, "Ошибка");
            }
        }

        private void EnterFullscreenDesktop()
        {
            try
            {
                // Выходим из других полноэкранных режимов
                ExitAllFullscreen();

                // Сохраняем текущее состояние
                SaveCurrentLayout();

                // Скрываем другие панели
                panelWebcam.Visible = false;
                panelVideo1.Visible = false;
                panelVideo2.Visible = false;

                // Скрываем сплитконтейнеры
                splitContainer1.Visible = false;
                splitContainer2.Visible = false;
                splitContainer3.Visible = false;

                // Переносим панель рабочего стола прямо на форму
                panelDesktop.Parent = this;
                panelDesktop.Dock = DockStyle.Fill;
                panelDesktop.BringToFront();

                // Обновляем статус
                isDesktopFullscreen = true;
                UpdateFullscreenUI();
                SafeUpdateStatusLabel("Рабочий стол: полноэкранный режим (ESC для выхода)");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка входа в полноэкранный режим: " + ex.Message, "Ошибка");
            }
        }

        private void ExitFullscreenDesktop()
        {
            try
            {
                // Возвращаем панель обратно в splitContainer2.Panel2
                panelDesktop.Parent = splitContainer2.Panel2;
                panelDesktop.Dock = DockStyle.Fill;

                // Показываем сплитконтейнеры
                splitContainer1.Visible = true;
                splitContainer2.Visible = true;
                splitContainer3.Visible = true;

                // Восстанавливаем состояние
                RestoreLayout();

                // Показываем все панели
                panelWebcam.Visible = true;
                panelVideo1.Visible = true;
                panelVideo2.Visible = true;

                // Обновляем статус
                isDesktopFullscreen = false;
                UpdateFullscreenUI();
                SafeUpdateStatusLabel("Рабочий стол: обычный режим");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка выхода из полноэкранного режима: " + ex.Message, "Ошибка");
            }
        }

        private void EnterFullscreenVideo1()
        {
            if (!isVideo1Playing || axWMP1 == null || !IsWMPReady(axWMP1))
            {
                MessageBox.Show("Видео 1 не загружено или WMP не готов!", "Ошибка");
                return;
            }

            try
            {
                // Автоматически переключаемся в режим приоритета видео
                SetPerformanceMode(PerformanceMode.VideoPriority);

                // Выходим из других полноэкранных режимов
                ExitAllFullscreen();

                // Сохраняем текущее состояние
                SaveCurrentLayout();

                // Скрываем другие панели
                panelWebcam.Visible = false;
                panelDesktop.Visible = false;
                panelVideo2.Visible = false;

                // Скрываем сплитконтейнеры
                splitContainer1.Visible = false;
                splitContainer2.Visible = false;
                splitContainer3.Visible = false;

                // Переносим панель видео 1 прямо на форму
                panelVideo1.Parent = this;
                panelVideo1.Dock = DockStyle.Fill;
                panelVideo1.BringToFront();

                // Показываем WMP контрол
                if (axWMP1 != null)
                {
                    axWMP1.Visible = true;
                    axWMP1.BringToFront();

                    // Оптимизация для полноэкранного режима
                    try
                    {
                        axWMP1.stretchToFit = true;
                        axWMP1.settings.rate = 1.0;
                    }
                    catch { }
                }

                // Обновляем статус
                isVideo1Fullscreen = true;
                UpdateFullscreenUI();
                SafeUpdateStatusLabel("Видео 1: полноэкранный режим (ESC для выхода)");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка входа в полноэкранный режим: " + ex.Message, "Ошибка");
            }
        }

        private void ExitFullscreenVideo1()
        {
            try
            {
                // Возвращаем панель обратно в splitContainer3.Panel1
                panelVideo1.Parent = splitContainer3.Panel1;
                panelVideo1.Dock = DockStyle.Fill;

                // Показываем сплитконтейнеры
                splitContainer1.Visible = true;
                splitContainer2.Visible = true;
                splitContainer3.Visible = true;

                // Восстанавливаем состояние
                RestoreLayout();

                // Показываем все панели
                panelWebcam.Visible = true;
                panelDesktop.Visible = true;
                panelVideo2.Visible = true;

                // Скрываем WMP контрол
                if (axWMP1 != null && !isVideo1Playing)
                {
                    axWMP1.Visible = false;
                }

                // Обновляем статус
                isVideo1Fullscreen = false;
                UpdateFullscreenUI();
                SafeUpdateStatusLabel("Видео 1: обычный режим");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка выхода из полноэкранного режима: " + ex.Message, "Ошибка");
            }
        }

        private void EnterFullscreenVideo2()
        {
            if (!isVideo2Playing || axWMP2 == null || !IsWMPReady(axWMP2))
            {
                MessageBox.Show("Видео 2 не загружено или WMP не готов!", "Ошибка");
                return;
            }

            try
            {
                // Автоматически переключаемся в режим приоритета видео
                SetPerformanceMode(PerformanceMode.VideoPriority);

                // Выходим из других полноэкранных режимов
                ExitAllFullscreen();

                // Сохраняем текущее состояние
                SaveCurrentLayout();

                // Скрываем другие панели
                panelWebcam.Visible = false;
                panelDesktop.Visible = false;
                panelVideo1.Visible = false;

                // Скрываем сплитконтейнеры
                splitContainer1.Visible = false;
                splitContainer2.Visible = false;
                splitContainer3.Visible = false;

                // Переносим панель видео 2 прямо на форму
                panelVideo2.Parent = this;
                panelVideo2.Dock = DockStyle.Fill;
                panelVideo2.BringToFront();

                // Показываем WMP контрол
                if (axWMP2 != null)
                {
                    axWMP2.Visible = true;
                    axWMP2.BringToFront();

                    try
                    {
                        axWMP2.stretchToFit = true;
                        axWMP2.settings.rate = 1.0;
                    }
                    catch { }
                }

                // Обновляем статус
                isVideo2Fullscreen = true;
                UpdateFullscreenUI();
                SafeUpdateStatusLabel("Видео 2: полноэкранный режим (ESC для выхода)");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка входа в полноэкранный режим: " + ex.Message, "Ошибка");
            }
        }

        private void ExitFullscreenVideo2()
        {
            try
            {
                // Возвращаем панель обратно в splitContainer3.Panel2
                panelVideo2.Parent = splitContainer3.Panel2;
                panelVideo2.Dock = DockStyle.Fill;

                // Показываем сплитконтейнеры
                splitContainer1.Visible = true;
                splitContainer2.Visible = true;
                splitContainer3.Visible = true;

                // Восстанавливаем состояние
                RestoreLayout();

                // Показываем все панели
                panelWebcam.Visible = true;
                panelDesktop.Visible = true;
                panelVideo1.Visible = true;

                // Скрываем WMP контрол
                if (axWMP2 != null && !isVideo2Playing)
                {
                    axWMP2.Visible = false;
                }

                // Обновляем статус
                isVideo2Fullscreen = false;
                UpdateFullscreenUI();
                SafeUpdateStatusLabel("Видео 2: обычный режим");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка выхода из полноэкранного режима: " + ex.Message, "Ошибка");
            }
        }

        private void SaveCurrentLayout()
        {
            // Сохраняем позиции разделителей
            if (splitContainer1 != null) savedSplitter1Distance = splitContainer1.SplitterDistance;
            if (splitContainer2 != null) savedSplitter2Distance = splitContainer2.SplitterDistance;
            if (splitContainer3 != null) savedSplitter3Distance = splitContainer3.SplitterDistance;

            // Сохраняем состояние панелей
            if (panelWebcam != null)
            {
                savedPanelWebcamParent = panelWebcam.Parent;
                savedPanelWebcamDock = panelWebcam.Dock;
            }
            if (panelDesktop != null)
            {
                savedPanelDesktopParent = panelDesktop.Parent;
                savedPanelDesktopDock = panelDesktop.Dock;
            }
            if (panelVideo1 != null)
            {
                savedPanelVideo1Parent = panelVideo1.Parent;
                savedPanelVideo1Dock = panelVideo1.Dock;
            }
            if (panelVideo2 != null)
            {
                savedPanelVideo2Parent = panelVideo2.Parent;
                savedPanelVideo2Dock = panelVideo2.Dock;
            }
        }

        private void RestoreLayout()
        {
            // Восстанавливаем позиции разделителей
            if (splitContainer1 != null)
            {
                splitContainer1.SplitterDistance = savedSplitter1Distance;
                splitContainer1.Visible = true;
            }
            if (splitContainer2 != null)
            {
                splitContainer2.SplitterDistance = savedSplitter2Distance;
                splitContainer2.Visible = true;
            }
            if (splitContainer3 != null)
            {
                splitContainer3.SplitterDistance = savedSplitter3Distance;
                splitContainer3.Visible = true;
            }

            // Восстанавливаем состояние панелей
            if (panelWebcam != null && savedPanelWebcamParent != null)
            {
                panelWebcam.Parent = savedPanelWebcamParent;
                panelWebcam.Dock = savedPanelWebcamDock;
                panelWebcam.Visible = true;
            }
            if (panelDesktop != null && savedPanelDesktopParent != null)
            {
                panelDesktop.Parent = savedPanelDesktopParent;
                panelDesktop.Dock = savedPanelDesktopDock;
                panelDesktop.Visible = true;
            }
            if (panelVideo1 != null && savedPanelVideo1Parent != null)
            {
                panelVideo1.Parent = savedPanelVideo1Parent;
                panelVideo1.Dock = savedPanelVideo1Dock;
                panelVideo1.Visible = true;
            }
            if (panelVideo2 != null && savedPanelVideo2Parent != null)
            {
                panelVideo2.Parent = savedPanelVideo2Parent;
                panelVideo2.Dock = savedPanelVideo2Dock;
                panelVideo2.Visible = true;
            }
        }

        private void UpdateFullscreenUI()
        {
            try
            {
                if (!this.IsHandleCreated || this.IsDisposed) return;

                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() =>
                    {
                        UpdateFullscreenUIInternal();
                    }));
                }
                else
                {
                    UpdateFullscreenUIInternal();
                }
            }
            catch { }
        }

        private void UpdateFullscreenUIInternal()
        {
            try
            {
                // Обновляем кнопки в зависимости от режима
                if (btnFullscreenWebcam != null)
                    btnFullscreenWebcam.Enabled = isWebcamRunning && !isWebcamFullscreen && !isWindowsFullscreen;
                if (btnFullscreenDesktop != null)
                    btnFullscreenDesktop.Enabled = isDesktopCapturing && !isDesktopFullscreen && !isWindowsFullscreen;
                if (btnFullscreenVideo1 != null)
                    btnFullscreenVideo1.Enabled = isVideo1Playing && IsWMPReady(axWMP1) && !isVideo1Fullscreen && !isWindowsFullscreen;
                if (btnFullscreenVideo2 != null)
                    btnFullscreenVideo2.Enabled = isVideo2Playing && IsWMPReady(axWMP2) && !isVideo2Fullscreen && !isWindowsFullscreen;
                if (btnWindowsFullscreen != null)
                    btnWindowsFullscreen.Enabled = !isWindowsFullscreen;

                if (fullscreenWebcamMenu != null)
                    fullscreenWebcamMenu.Enabled = isWebcamRunning && !isWebcamFullscreen && !isWindowsFullscreen;
                if (fullscreenDesktopMenu != null)
                    fullscreenDesktopMenu.Enabled = isDesktopCapturing && !isDesktopFullscreen && !isWindowsFullscreen;
                if (fullscreenVideo1Menu != null)
                    fullscreenVideo1Menu.Enabled = isVideo1Playing && IsWMPReady(axWMP1) && !isVideo1Fullscreen && !isWindowsFullscreen;
                if (fullscreenVideo2Menu != null)
                    fullscreenVideo2Menu.Enabled = isVideo2Playing && IsWMPReady(axWMP2) && !isVideo2Fullscreen && !isWindowsFullscreen;
                if (windowsFullscreenMenu != null)
                    windowsFullscreenMenu.Enabled = !isWindowsFullscreen;

                // Обновляем текст кнопки полноэкранного режима Windows
                if (btnWindowsFullscreen != null)
                {
                    if (isWindowsFullscreen)
                    {
                        btnWindowsFullscreen.Text = "ВЫЙТИ ИЗ ПОЛНОГО ЭКРАНА (ESC)";
                        btnWindowsFullscreen.BackColor = Color.Red;
                    }
                    else
                    {
                        btnWindowsFullscreen.Text = "⛶ ПОЛНЫЙ ЭКРАН (F11)";
                        btnWindowsFullscreen.BackColor = Color.DarkBlue;
                    }
                }
            }
            catch { }
        }

        #endregion

        #region Управление камерами

        private void LoadCameraList()
        {
            try
            {
                videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);

                if (videoDevices != null && videoDevices.Count > 0)
                {
                    selectedCameraMoniker = videoDevices[0].MonikerString;
                    selectedCameraName = videoDevices[0].Name;

                    UpdateCameraSelectionUI();
                    SafeUpdateStatusLabel("Найдено камер: " + videoDevices.Count.ToString());

                    btnStartWebcam.Enabled = true;
                    startWebcamMenu.Enabled = true;
                }
                else
                {
                    selectedCameraMoniker = "";
                    selectedCameraName = "Не найдено";
                    UpdateCameraSelectionUI();
                    SafeUpdateStatusLabel("Камеры не найдены");

                    btnStartWebcam.Enabled = false;
                    startWebcamMenu.Enabled = false;
                }
            }
            catch (Exception ex)
            {
                SafeUpdateStatusLabel("Ошибка загрузки камер: " + ex.Message);
            }
        }

        private void SelectCameraMenu_Click(object sender, EventArgs e)
        {
            ShowCameraSelectionDialog();
        }

        private void ShowCameraSelectionDialog()
        {
            try
            {
                if (videoDevices == null || videoDevices.Count == 0)
                {
                    MessageBox.Show("Камеры не найдены!", "Ошибка");
                    return;
                }

                Form selectDialog = new Form();
                selectDialog.Text = "Выберите камеру";
                selectDialog.Size = new Size(400, 300);
                selectDialog.StartPosition = FormStartPosition.CenterParent;
                selectDialog.MinimizeBox = false;
                selectDialog.MaximizeBox = false;
                selectDialog.FormBorderStyle = FormBorderStyle.FixedDialog;

                ListBox listBoxCameras = new ListBox();
                listBoxCameras.Dock = DockStyle.Fill;
                listBoxCameras.Font = new Font("Microsoft Sans Serif", 10);

                foreach (FilterInfo device in videoDevices)
                {
                    listBoxCameras.Items.Add(device.Name);
                }

                int currentIndex = -1;
                for (int i = 0; i < videoDevices.Count; i++)
                {
                    if (videoDevices[i].MonikerString == selectedCameraMoniker)
                    {
                        currentIndex = i;
                        break;
                    }
                }

                if (currentIndex >= 0)
                {
                    listBoxCameras.SelectedIndex = currentIndex;
                }

                Button btnOk = new Button();
                btnOk.Text = "OK";
                btnOk.DialogResult = DialogResult.OK;
                btnOk.Location = new Point(220, 230);
                btnOk.Size = new Size(75, 25);

                Button btnCancel = new Button();
                btnCancel.Text = "Отмена";
                btnCancel.DialogResult = DialogResult.Cancel;
                btnCancel.Location = new Point(300, 230);
                btnCancel.Size = new Size(75, 25);

                selectDialog.Controls.Add(listBoxCameras);
                selectDialog.Controls.Add(btnOk);
                selectDialog.Controls.Add(btnCancel);

                selectDialog.AcceptButton = btnOk;
                selectDialog.CancelButton = btnCancel;

                if (selectDialog.ShowDialog(this) == DialogResult.OK)
                {
                    if (listBoxCameras.SelectedIndex >= 0)
                    {
                        if (isWebcamRunning)
                        {
                            StopWebcam();
                        }

                        selectedCameraMoniker = videoDevices[listBoxCameras.SelectedIndex].MonikerString;
                        selectedCameraName = videoDevices[listBoxCameras.SelectedIndex].Name;

                        UpdateCameraSelectionUI();
                        SafeUpdateStatusLabel("Выбрана камера: " + selectedCameraName);
                    }
                }

                selectDialog.Dispose();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка выбора камеры: " + ex.Message, "Ошибка");
            }
        }

        private void UpdateCameraSelectionUI()
        {
            try
            {
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() => UpdateCameraSelectionUIInternal()));
                }
                else
                {
                    UpdateCameraSelectionUIInternal();
                }
            }
            catch { }
        }

        private void UpdateCameraSelectionUIInternal()
        {
            try
            {
                btnSelectCamera.Text = "Камера: " + selectedCameraName;

                foreach (Control ctrl in panelWebcam.Controls)
                {
                    if (ctrl is Label && ctrl.Name == "lblWebcam")
                    {
                        ((Label)ctrl).Text = "Веб-камера: " + selectedCameraName;
                        break;
                    }
                }
            }
            catch { }
        }

        #endregion

        #region Веб-камера

        private void StartWebcamMenu_Click(object sender, EventArgs e)
        {
            StartWebcam();
        }

        private void StartWebcam()
        {
            if (isWebcamRunning) return;

            if (string.IsNullOrEmpty(selectedCameraMoniker))
            {
                MessageBox.Show("Сначала выберите камеру!", "Ошибка");
                return;
            }

            try
            {
                webcamSource = new VideoCaptureDevice(selectedCameraMoniker);
                webcamSource.NewFrame += Webcam_NewFrame;

                // Устанавливаем оптимальные настройки камеры
                try
                {
                    if (webcamSource.VideoCapabilities != null && webcamSource.VideoCapabilities.Length > 0)
                    {
                        // Выбираем разрешение с хорошим балансом качества/производительности
                        var capabilities = webcamSource.VideoCapabilities;
                        webcamSource.VideoResolution = capabilities[0]; // Первое доступное разрешение

                        // Пробуем найти оптимальное разрешение
                        foreach (var cap in capabilities)
                        {
                            if (cap.FrameSize.Width <= 640 && cap.FrameSize.Height <= 480)
                            {
                                webcamSource.VideoResolution = cap;
                                break;
                            }
                        }
                    }
                }
                catch { }

                webcamSource.Start();
                isWebcamRunning = true;

                UpdateWebcamUI(true);
                UpdateFullscreenUI();
                SafeUpdateStatusLabel("Веб-камера запущена: " + selectedCameraName);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка запуска веб-камеры: " + ex.Message, "Ошибка");
                SafeUpdateStatusLabel("Ошибка запуска веб-камеры");
            }
        }

        private void Webcam_NewFrame(object sender, NewFrameEventArgs eventArgs)
        {
            try
            {
                if (eventArgs.Frame != null && !isFormClosing)
                {
                    Bitmap frame = null;
                    try
                    {
                        frame = (Bitmap)eventArgs.Frame.Clone();
                        webcamFrameCount++;
                    }
                    catch
                    {
                        return;
                    }

                    if (pictureBoxWebcam.InvokeRequired)
                    {
                        pictureBoxWebcam.BeginInvoke(new Action<Bitmap>(UpdateWebcamImage), frame);
                    }
                    else
                    {
                        UpdateWebcamImage(frame);
                    }
                }
            }
            catch { }
        }

        private void UpdateWebcamImage(Bitmap image)
        {
            try
            {
                lock (imageLock)
                {
                    if (pictureBoxWebcam.Image != null)
                    {
                        var oldImage = pictureBoxWebcam.Image;
                        pictureBoxWebcam.Image = null;
                        oldImage.Dispose();
                    }
                    pictureBoxWebcam.Image = image;

                    // Принудительная перерисовка для лучшего FPS
                    pictureBoxWebcam.Invalidate();
                    pictureBoxWebcam.Update();
                }
            }
            catch
            {
                if (image != null)
                {
                    image.Dispose();
                }
            }
        }

        private void StopWebcamMenu_Click(object sender, EventArgs e)
        {
            StopWebcam();
        }

        private void StopWebcam()
        {
            if (!isWebcamRunning) return;

            try
            {
                if (webcamSource != null)
                {
                    if (webcamSource.IsRunning)
                    {
                        webcamSource.SignalToStop();
                        webcamSource.NewFrame -= Webcam_NewFrame;
                        webcamSource = null;
                    }
                }

                isWebcamRunning = false;

                lock (imageLock)
                {
                    if (pictureBoxWebcam.Image != null)
                    {
                        var oldImage = pictureBoxWebcam.Image;
                        pictureBoxWebcam.Image = null;
                        oldImage.Dispose();
                    }
                }

                if (isWebcamFullscreen)
                {
                    ExitFullscreenWebcam();
                }

                UpdateWebcamUI(false);
                UpdateFullscreenUI();
                SafeUpdateStatusLabel("Веб-камера остановлена");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка остановки веб-камеры: " + ex.Message, "Ошибка");
                SafeUpdateStatusLabel("Ошибка остановки веб-камеры");
            }
        }

        private void UpdateWebcamUI(bool isRunning)
        {
            try
            {
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() => UpdateWebcamUIInternal(isRunning)));
                }
                else
                {
                    UpdateWebcamUIInternal(isRunning);
                }
            }
            catch { }
        }

        private void UpdateWebcamUIInternal(bool isRunning)
        {
            try
            {
                btnStartWebcam.Enabled = !isRunning;
                btnStopWebcam.Enabled = isRunning;
                startWebcamMenu.Enabled = !isRunning;
                stopWebcamMenu.Enabled = isRunning;
                selectCameraMenu.Enabled = !isRunning;
            }
            catch { }
        }

        #endregion

        #region Захват рабочего стола

        private void StartDesktopMenu_Click(object sender, EventArgs e)
        {
            StartDesktopCapture();
        }

        private void StartDesktopCapture()
        {
            if (isDesktopCapturing) return;

            try
            {
                if (desktopTimer == null)
                {
                    desktopTimer = new System.Windows.Forms.Timer();

                    // Устанавливаем интервал в зависимости от режима производительности
                    switch (currentPerformanceMode)
                    {
                        case PerformanceMode.Balanced:
                            desktopTimer.Interval = 150; // ~7 FPS
                            break;
                        case PerformanceMode.VideoPriority:
                            desktopTimer.Interval = 200; // 5 FPS
                            break;
                        case PerformanceMode.DesktopPriority:
                            desktopTimer.Interval = 100; // 10 FPS
                            break;
                    }

                    desktopTimer.Tick += DesktopTimer_Tick;
                }

                desktopTimer.Start();
                isDesktopCapturing = true;

                UpdateDesktopUI(true);
                UpdateFullscreenUI();
                SafeUpdateStatusLabel("Захват экрана запущен (FPS: " + desktopFPS.ToString() + ")");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка запуска захвата экрана: " + ex.Message, "Ошибка");
            }
        }

        private void DesktopTimer_Tick(object sender, EventArgs e)
        {
            CaptureDesktop();
        }

        private void CaptureDesktop()
        {
            try
            {
                Bitmap screenshot = null;
                try
                {
                    // Создаем скриншот с уменьшенным разрешением для лучшей производительности
                    screenshot = new Bitmap(desktopResolution.Width, desktopResolution.Height);

                    using (Graphics g = Graphics.FromImage(screenshot))
                    {
                        // Устанавливаем настройки для лучшей производительности
                        g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighSpeed;
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Low;
                        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighSpeed;

                        g.CopyFromScreen(Screen.PrimaryScreen.Bounds.X,
                                       Screen.PrimaryScreen.Bounds.Y,
                                       0, 0,
                                       desktopResolution,
                                       CopyPixelOperation.SourceCopy);
                    }

                    desktopFrameCount++;
                }
                catch
                {
                    if (screenshot != null)
                    {
                        screenshot.Dispose();
                    }
                    return;
                }

                if (pictureBoxDesktop.InvokeRequired)
                {
                    pictureBoxDesktop.BeginInvoke(new Action<Bitmap>(UpdateDesktopImage), screenshot);
                }
                else
                {
                    UpdateDesktopImage(screenshot);
                }
            }
            catch { }
        }

        private void UpdateDesktopImage(Bitmap image)
        {
            try
            {
                lock (desktopLock)
                {
                    if (pictureBoxDesktop.Image != null)
                    {
                        var oldImage = pictureBoxDesktop.Image;
                        pictureBoxDesktop.Image = null;

                        // Утилизируем старое изображение в отдельном потоке
                        System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                        {
                            try { oldImage.Dispose(); }
                            catch { }
                        });
                    }
                    pictureBoxDesktop.Image = image;

                    // Принудительная перерисовка
                    pictureBoxDesktop.Invalidate();
                    pictureBoxDesktop.Update();
                }
            }
            catch
            {
                if (image != null)
                {
                    image.Dispose();
                }
            }
        }

        private void StopDesktopMenu_Click(object sender, EventArgs e)
        {
            StopDesktopCapture();
        }

        private void StopDesktopCapture()
        {
            if (!isDesktopCapturing) return;

            try
            {
                if (desktopTimer != null)
                {
                    desktopTimer.Stop();
                }

                isDesktopCapturing = false;

                lock (desktopLock)
                {
                    if (pictureBoxDesktop.Image != null)
                    {
                        var oldImage = pictureBoxDesktop.Image;
                        pictureBoxDesktop.Image = null;

                        System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                        {
                            try { oldImage.Dispose(); }
                            catch { }
                        });
                    }
                }

                if (isDesktopFullscreen)
                {
                    ExitFullscreenDesktop();
                }

                UpdateDesktopUI(false);
                UpdateFullscreenUI();
                SafeUpdateStatusLabel("Захват экрана остановлен");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка остановки захвата экрана: " + ex.Message, "Ошибка");
            }
        }

        private void UpdateDesktopUI(bool isRunning)
        {
            try
            {
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() => UpdateDesktopUIInternal(isRunning)));
                }
                else
                {
                    UpdateDesktopUIInternal(isRunning);
                }
            }
            catch { }
        }

        private void UpdateDesktopUIInternal(bool isRunning)
        {
            try
            {
                btnStartDesktop.Enabled = !isRunning;
                btnStopDesktop.Enabled = isRunning;
                startDesktopMenu.Enabled = !isRunning;
                stopDesktopMenu.Enabled = isRunning;
            }
            catch { }
        }

        #endregion

        #region Воспроизведение видео файлов через WMP

        private void OpenVideo1Menu_Click(object sender, EventArgs e)
        {
            OpenVideoFile(1);
        }

        private void OpenVideo2Menu_Click(object sender, EventArgs e)
        {
            OpenVideoFile(2);
        }

        private void OpenVideoFile(int videoNumber)
        {
            try
            {
                if (!wmpInitialized)
                {
                    MessageBox.Show("WMP еще не инициализирован.", "Ошибка");
                    return;
                }

                OpenFileDialog openDialog = new OpenFileDialog();
                openDialog.Filter = "Видео файлы|*.avi;*.wmv;*.mpg;*.mpeg;*.mp4;*.mov;*.flv;*.mkv;*.3gp;*.divx;*.mp3;*.wav;*.wma|Все файлы|*.*";
                openDialog.Title = "Выберите видео файл " + videoNumber.ToString();
                openDialog.CheckFileExists = true;
                openDialog.CheckPathExists = true;

                if (openDialog.ShowDialog() == DialogResult.OK)
                {
                    PlayVideoFile(openDialog.FileName, videoNumber);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка открытия диалога: " + ex.Message, "Ошибка");
            }
        }

        private void PlayVideoFile(string filePath, int videoNumber)
        {
            if (!File.Exists(filePath))
            {
                MessageBox.Show("Файл не существует!", "Ошибка");
                return;
            }

            if (!wmpInitialized)
            {
                MessageBox.Show("WMP не инициализирован!", "Ошибка");
                return;
            }

            try
            {
                // Автоматически переключаемся в режим приоритета видео при воспроизведении
                if (isDesktopCapturing)
                {
                    SetPerformanceMode(PerformanceMode.VideoPriority);
                }

                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() => PlayVideoFileInternal(filePath, videoNumber)));
                }
                else
                {
                    PlayVideoFileInternal(filePath, videoNumber);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка воспроизведения видео: " + ex.Message, "Ошибка");
            }
        }

        private void PlayVideoFileInternal(string filePath, int videoNumber)
        {
            try
            {
                if (videoNumber == 1)
                {
                    StopVideo(1);

                    if (axWMP1 != null && IsWMPReady(axWMP1))
                    {
                        try
                        {
                            axWMP1.Visible = false;

                            // Оптимизация перед воспроизведением
                            axWMP1.stretchToFit = true;
                            axWMP1.settings.autoStart = false;
                            axWMP1.settings.enableErrorDialogs = false;

                            axWMP1.URL = filePath;

                            System.Threading.Thread.Sleep(100);
                            axWMP1.Visible = true;

                            // Воспроизводим видео с небольшой задержкой
                            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                            {
                                System.Threading.Thread.Sleep(300);
                                try
                                {
                                    if (this.InvokeRequired)
                                    {
                                        this.Invoke(new Action(() =>
                                        {
                                            try
                                            {
                                                if (axWMP1 != null && IsWMPReady(axWMP1))
                                                {
                                                    axWMP1.Ctlcontrols.play();

                                                    // Устанавливаем оптимальную скорость воспроизведения
                                                    axWMP1.settings.rate = 1.0;
                                                }
                                            }
                                            catch { }
                                        }));
                                    }
                                }
                                catch { }
                            });

                            video1Path = filePath;
                            isVideo1Playing = true;

                            btnStopVideo1.Enabled = true;
                            UpdateFullscreenUI();
                            SafeUpdateStatusLabel("Видео 1 воспроизводится: " + Path.GetFileName(filePath));
                            SafeUpdateVideoLabels("Воспроизведение");
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("Ошибка воспроизведения: " + ex.Message, "Ошибка");
                        }
                    }
                }
                else if (videoNumber == 2)
                {
                    StopVideo(2);

                    if (axWMP2 != null && IsWMPReady(axWMP2))
                    {
                        try
                        {
                            axWMP2.Visible = false;

                            axWMP2.stretchToFit = true;
                            axWMP2.settings.autoStart = false;
                            axWMP2.settings.enableErrorDialogs = false;

                            axWMP2.URL = filePath;

                            System.Threading.Thread.Sleep(100);
                            axWMP2.Visible = true;

                            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                            {
                                System.Threading.Thread.Sleep(300);
                                try
                                {
                                    if (this.InvokeRequired)
                                    {
                                        this.Invoke(new Action(() =>
                                        {
                                            try
                                            {
                                                if (axWMP2 != null && IsWMPReady(axWMP2))
                                                {
                                                    axWMP2.Ctlcontrols.play();
                                                    axWMP2.settings.rate = 1.0;
                                                }
                                            }
                                            catch { }
                                        }));
                                    }
                                }
                                catch { }
                            });

                            video2Path = filePath;
                            isVideo2Playing = true;

                            btnStopVideo2.Enabled = true;
                            UpdateFullscreenUI();
                            SafeUpdateStatusLabel("Видео 2 воспроизводится: " + Path.GetFileName(filePath));
                            SafeUpdateVideoLabels("Воспроизведение");
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("Ошибка воспроизведения: " + ex.Message, "Ошибка");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка воспроизведения видео: " + ex.Message, "Ошибка");
            }
        }

        private void StopVideo(int videoNumber)
        {
            try
            {
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() => StopVideoInternal(videoNumber)));
                }
                else
                {
                    StopVideoInternal(videoNumber);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка остановки видео: " + ex.Message, "Ошибка");
            }
        }

        private void StopVideoInternal(int videoNumber)
        {
            if (videoNumber == 1 && isVideo1Playing)
            {
                if (axWMP1 != null && IsWMPReady(axWMP1))
                {
                    try { axWMP1.Ctlcontrols.stop(); }
                    catch { }
                    axWMP1.Visible = false;
                }

                isVideo1Playing = false;
                btnStopVideo1.Enabled = false;

                if (isVideo1Fullscreen)
                {
                    ExitFullscreenVideo1();
                }

                UpdateFullscreenUI();
                SafeUpdateVideoLabels("Остановлено");
                SafeUpdateStatusLabel("Видео 1 остановлено");
            }
            else if (videoNumber == 2 && isVideo2Playing)
            {
                if (axWMP2 != null && IsWMPReady(axWMP2))
                {
                    try { axWMP2.Ctlcontrols.stop(); }
                    catch { }
                    axWMP2.Visible = false;
                }

                isVideo2Playing = false;
                btnStopVideo2.Enabled = false;

                if (isVideo2Fullscreen)
                {
                    ExitFullscreenVideo2();
                }

                UpdateFullscreenUI();
                SafeUpdateVideoLabels("Остановлено");
                SafeUpdateStatusLabel("Видео 2 остановлено");
            }
        }

        #endregion

        #region Обработка событий формы

        private void ExitMenu_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            isFormClosing = true;

            try
            {
                // Выходим из полноэкранного режима Windows
                if (isWindowsFullscreen)
                {
                    ExitWindowsFullscreen();
                }

                // Останавливаем все внутренние полноэкранные режимы
                ExitAllFullscreen();

                System.Threading.Thread.Sleep(100);

                // Останавливаем все источники
                StopWebcam();
                StopDesktopCapture();

                // Останавливаем видео
                if (isVideo1Playing) StopVideo(1);
                if (isVideo2Playing) StopVideo(2);

                // Освобождаем ресурсы
                if (desktopTimer != null)
                {
                    desktopTimer.Stop();
                    desktopTimer.Dispose();
                    desktopTimer = null;
                }

                if (controlPanelTimer != null)
                {
                    controlPanelTimer.Stop();
                    controlPanelTimer.Dispose();
                    controlPanelTimer = null;
                }

                if (fpsTimer != null)
                {
                    fpsTimer.Stop();
                    fpsTimer.Dispose();
                    fpsTimer = null;
                }

                if (webcamSource != null)
                {
                    if (webcamSource.IsRunning)
                    {
                        webcamSource.SignalToStop();
                        webcamSource.NewFrame -= Webcam_NewFrame;
                    }
                    webcamSource = null;
                }

                // Освобождаем WMP контролы
                if (axWMP1 != null)
                {
                    try { axWMP1.Ctlcontrols.stop(); }
                    catch { }
                    try { axWMP1.Dispose(); }
                    catch { }
                    axWMP1 = null;
                }

                if (axWMP2 != null)
                {
                    try { axWMP2.Ctlcontrols.stop(); }
                    catch { }
                    try { axWMP2.Dispose(); }
                    catch { }
                    axWMP2 = null;
                }

                // Освобождаем изображения
                lock (imageLock)
                {
                    if (pictureBoxWebcam.Image != null)
                    {
                        pictureBoxWebcam.Image.Dispose();
                        pictureBoxWebcam.Image = null;
                    }
                }

                lock (desktopLock)
                {
                    if (pictureBoxDesktop.Image != null)
                    {
                        pictureBoxDesktop.Image.Dispose();
                        pictureBoxDesktop.Image = null;
                    }
                }
            }
            catch { }
        }

        #endregion

        #region Точка входа в приложение

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Устанавливаем STA
            System.Threading.Thread.CurrentThread.SetApartmentState(
                System.Threading.ApartmentState.STA);

            // Обработка исключений
            Application.ThreadException += (sender, e) =>
            {
                MessageBox.Show("Ошибка: " + e.Exception.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
            {
                MessageBox.Show("Критическая ошибка: " +
                    ((Exception)e.ExceptionObject).Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка запуска приложения: " + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion
    }
}