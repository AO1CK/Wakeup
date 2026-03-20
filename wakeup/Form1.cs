using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Configuration;
using System.Xml.Serialization;

namespace wakeup
{
    public partial class Form1 : Form
    {
        private System.Windows.Forms.Timer alarmTimer;
        private int intervalInMinutes = 5; // 默认值
        private TimeSpan startTime;        // 解析后的时间范围
        private TimeSpan endTime;
        private bool isAlarmActive = false; // 标记闹钟是否正在运行
        // 定义配置键名 (Key Names)
        private const string TimeKey = "TimeKeyValue";
        private const string DateKey = "DateKeyValue";
        private const string EventKey = "EventKeyValue";
        // 用于窗体拖动的变量
        private bool isDragging = false;
        private Point lastDragPoint = Point.Empty;


        public Form1()
        {
            InitializeComponent();
            // 初始化 Timer
            alarmTimer = new System.Windows.Forms.Timer();
            alarmTimer.Tick += AlarmTimer_Tick; // 订阅 Tick 事件

            // --- 设置托盘图标 ---
            // 如果你有自定义图标，可以在这里加载
            // notifyIcon1.Icon = new Icon("path/to/your/icon.ico");
            notifyIcon1.Icon = this.Icon; // 使用窗体的图标
            //notifyIcon1.Text = "唤醒程序"; // 悬停提示文字
            notifyIcon1.Visible = false; // 初始时隐藏托盘图标
                                         // --- 订阅窗体拖动事件 ---
                                         // 订阅窗体本身的事件，这样整个窗体空白处都能拖动
            this.MouseDown += Form1_MouseDown;
            this.MouseMove += Form1_MouseMove;
            this.MouseUp += Form1_MouseUp;

        }
        private void Form1_Load(object sender, EventArgs e)
        {
            LoadConfiguration();
        }
        // 用于窗体拖动的事件处理程序
        private void Form1_MouseDown(object sender, MouseEventArgs e)
        {
            // 只有左键按下才开始拖动
            if (e.Button == MouseButtons.Left)
            {
                isDragging = true;
                lastDragPoint = new Point(e.X, e.Y);
            }
        }

        private void Form1_MouseMove(object sender, MouseEventArgs e)
        {
            // 如果正在拖动
            if (isDragging)
            {
                // 计算鼠标移动的偏移量
                int deltaX = e.X - lastDragPoint.X;
                int deltaY = e.Y - lastDragPoint.Y;

                // 更新窗体的位置
                this.Location = new Point(this.Location.X + deltaX, this.Location.Y + deltaY);
            }
        }

        private void Form1_MouseUp(object sender, MouseEventArgs e)
        {
            // 鼠标释放时结束拖动
            if (e.Button == MouseButtons.Left)
            {
                isDragging = false;
            }
        }
        private void AlarmTimer_Tick(object sender, EventArgs e)
        {
            DateTime currentTime = DateTime.Now;
            TimeSpan currentTimeOfDay = currentTime.TimeOfDay; // 获取当天的时间部分

            // 检查当前时间是否在设定的有效时间段内
            // 注意：此逻辑未考虑跨天情况
            if (currentTimeOfDay >= startTime && currentTimeOfDay <= endTime)
            {
                PlayEmbeddedWav("wakeup.123.wav"); // 替换为你的完整资源名，注意扩展名是 wav
            }
            // 如果不在时间段内，则什么都不做，等待下一次 Tick
        }


        private void button1_Click(object sender, EventArgs e)
        {
            if (!isAlarmActive)
            {
                string intervalText = textBox1.Text.Trim();
                string periodText = textBox2.Text.Trim();
                SaveConfiguration();

                if (!int.TryParse(intervalText, out int minutes) || minutes <= 0)
                {
                    MessageBox.Show("请输入一个有效的正整数作为间隔时间（分钟）。", "输入错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                intervalInMinutes = minutes;

                string[] timeParts = periodText.Split('-');
                if (timeParts.Length != 2 ||
                    !TimeSpan.TryParse(timeParts[0], out TimeSpan startTS) ||
                    !TimeSpan.TryParse(timeParts[1], out TimeSpan endTS))
                {
                    MessageBox.Show("请输入有效的时间段，格式为 HH:mm-HH:mm (例如 09:00-18:00)。", "输入错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (startTS >= endTS)
                {
                    MessageBox.Show("开始时间必须早于结束时间。", "输入错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                startTime = startTS;
                endTime = endTS;

                int intervalMs = intervalInMinutes * 60 * 1000;
                alarmTimer.Interval = intervalMs;
                alarmTimer.Start();

                isAlarmActive = true;
                button1.Text = "停止";
            }
            else
            {
                alarmTimer.Stop();
                isAlarmActive = false;
                button1.Text = "启动";
            }
        }


        private void PlayEmbeddedWav(string resourceName)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            // 从嵌入资源中获取流
            using (Stream resourceStream = assembly.GetManifestResourceStream(resourceName))
            {
                if (resourceStream == null)
                {
                    MessageBox.Show($"错误：无法找到嵌入的资源 '{resourceName}'。请检查资源名称和生成操作。", "播放错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                try
                {
                    // 创建 SoundPlayer 实例并加载流
                    using (var player = new SoundPlayer(resourceStream))
                    {
                        // 播放声音 (同步播放，会阻塞当前线程直到播放完毕)
                        // player.PlaySync(); // 如果你想等待播放完成再继续

                        // 播放声音 (异步播放，不阻塞当前线程)
                        player.Play(); // 或者 player.LoadTimeout = 10000; player.Play(); 添加超时
                        // Play() 会在后台播放，UI 线程不会被阻塞
                    } // player.Dispose() 会在 using 语句块结束时自动调用，释放资源
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"播放音频时出错: {ex.Message}");
                    MessageBox.Show($"播放音频时发生错误: {ex.Message}", "播放错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            } // resourceStream 也会在 using 语句块结束时自动关闭
        }

        private void button3_Click(object sender, EventArgs e)
        {
            Environment.Exit(0);
        }

        private void OPENUIToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Show();
            // 激活窗体（使其置于前台）
            this.Activate();
            this.WindowState = FormWindowState.Normal;
            notifyIcon1.Visible = false; 
        }

        private void EXITToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void button2_Click(object sender, EventArgs e)
        {
                this.Hide();
                notifyIcon1.Visible = true;
        }

        private void notifyIcon1_DoubleClick(object sender, EventArgs e)
        {
            this.Show();
            this.Activate();
            this.WindowState = FormWindowState.Normal;
            notifyIcon1.Visible = false;
        }
        private void LoadConfiguration()
        {
            try
            {
                // ConfigurationManager.AppSettings[key] 用于读取 appSettings 部分的值
                // GetConfigValue 是一个辅助方法，处理键不存在的情况
                textBox1.Text = GetConfigValue(TimeKey, ""); // 如果键不存在，默认为空字符串
                textBox2.Text = GetConfigValue(DateKey, "");
                textBox3.Text = GetConfigValue(EventKey, "");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"加载配置时出错: {ex.Message}");
                MessageBox.Show($"加载配置时出错: {ex.Message}", "加载错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // 辅助方法：获取配置值，如果不存在则返回默认值
        private string GetConfigValue(string key, string defaultValue)
        {
            string value = ConfigurationManager.AppSettings[key];
            return string.IsNullOrEmpty(value) ? defaultValue : value;
        }

        private void SaveConfiguration()
        {
            try
            {
                Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                var settings = config.AppSettings.Settings;

                if (settings[TimeKey] != null)
                {
                    settings[TimeKey].Value = textBox1.Text;
                }
                else
                {
                    settings.Add(TimeKey, textBox1.Text);
                }

                if (settings[DateKey] != null)
                {
                    settings[DateKey].Value = textBox2.Text;
                }
                else
                {
                    settings.Add(DateKey, textBox2.Text);
                }
                
                if (settings[EventKey] != null)
                {
                    settings[EventKey].Value = textBox3.Text;
                }
                else
                {
                    settings.Add(EventKey, textBox3.Text);
                }
                config.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");
            }
            catch (Exception ex)
            {
                MessageBox.Show( $"保存配置时出错: {ex.Message}", "保存错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

    }
}


       



