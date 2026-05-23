using Microsoft.Win32;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using TagLib;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace Messenger
{
    public partial class Form1 : Form
    {
        public string FileToAutoPlay {  get; set; }
        private List<string> playlist = new List<string>();
        private int currentIndex = -1;
        private bool isPlaying = false;
        private Timer progressTimer = new Timer();
        // At the top - store the default image
        private Image defaultImage = null; // don't load here
        private Image bgImage;

        public Form1()
        {
            InitializeComponent();
            SetupPlayer();

            string imagePath = Path.Combine(Application.StartupPath, "Logo.png");

            if (System.IO.File.Exists(imagePath))
            {
                defaultImage = Image.FromFile(imagePath);
            }
            else
            {
                // No image file found - use a blank/system icon as fallback
                defaultImage = SystemIcons.Information.ToBitmap();
            }

            pictureBox2.Image = defaultImage;
           // pictureBox1.Image = defaultImage;
        }
        private void LoadAlbumArt(string filePath)
        {
            // Get the dominant color from the album art
            Color dominant = GetDominantColor(defaultImage);
            this.BackColor = dominant;
            trackBarVolume.BackColor = dominant;
            trackBarProgress.BackColor = dominant;

            try
            {
                TagLib.File tagFile = TagLib.File.Create(filePath);

                if (tagFile.Tag.Pictures.Length > 0)
                {
                    var pic = tagFile.Tag.Pictures[0];
                    using (MemoryStream ms = new MemoryStream(pic.Data.Data))
                    {
                        Image albumArt = Image.FromStream(ms);
                        pictureBox2.Image = albumArt; // ✅ your existing line (slightly modified)
                        bgImage = albumArt;           // ✅ ADD THIS
                        this.Invalidate();            // ✅ ADD THIS
                    }
                }
                else
                {
                    pictureBox2.Image = defaultImage;

                    // ✅ ADD THESE - fallback to Logo.png when no album art
                    string imagePath = Path.Combine(Application.StartupPath, "Logo.png");
                    bgImage = System.IO.File.Exists(imagePath)
                        ? Image.FromFile(imagePath)
                        : SystemIcons.Information.ToBitmap();
                    this.Invalidate();
                }
            }
            catch
            {
                pictureBox2.Image = defaultImage;

                // ✅ ADD THESE - fallback on error too
                string imagePath = Path.Combine(Application.StartupPath, "Logo.png");
                bgImage = System.IO.File.Exists(imagePath)
                    ? Image.FromFile(imagePath)
                    : SystemIcons.Information.ToBitmap();
                this.Invalidate();
            }
        }

        private Color GetDominantColor(Image image)
        {
            Bitmap bmp = new Bitmap(image, new Size(50, 50)); // shrink for speed
            long r = 0, g = 0, b = 0;
            int total = 0;

            for (int x = 0; x < bmp.Width; x++)
            {
                for (int y = 0; y < bmp.Height; y++)
                {
                    Color pixel = bmp.GetPixel(x, y);
                    r += pixel.R;
                    g += pixel.G;
                    b += pixel.B;
                    total++;
                }
            }

            return Color.FromArgb((int)(r / total), (int)(g / total), (int)(b / total));
        }


        private void SetupPlayer()
        {
            axWindowsMediaPlayer1.uiMode = "none"; // hide default WMP controls
            axWindowsMediaPlayer1.settings.autoStart = false;

            progressTimer.Interval = 500;
            progressTimer.Tick += (s, e) => UpdateProgress();

            axWindowsMediaPlayer1.PlayStateChange += OnPlayStateChange;
        }

        private void btnAddFiles_Click(object sender, EventArgs e)
        {

        }

        // ── Load files ─────────────────────────────────────

        private void btnAddFiles_Click(object sender, EventArgs e, OpenFileDialog ofd)
        {
            btnAddFiles_Click(sender, e, new OpenFileDialog
            {
                Multiselect = true,
                Filter = "Audio Files|*.mp3;*.wav;*.wma;*.aac;*.flac"
            });

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                foreach (string file in ofd.FileNames)
                {
                    playlist.Add(file);
                    listBoxPlaylist.Items.Add(Path.GetFileNameWithoutExtension(file));
                }

                if (currentIndex == -1 && playlist.Count > 0)
                    LoadTrack(0);
            }
        }

        private void LoadTrack(int index)
        {
            if (index < 0 || index >= playlist.Count) return;

            currentIndex = index;
            string path = playlist[index];

            //axWindowsMediaPlayer1.URL = path;
            PlayCurrentSong();
            lblTrackName.Text = Path.GetFileNameWithoutExtension(path);
            lblTrackInfo.Text = Path.GetExtension(path).TrimStart('.').ToUpper();
            LoadAlbumArt(playlist[currentIndex]);

            listBoxPlaylist.SelectedIndex = index;
            trackBarProgress.Value = 0;
            lblCurrentTime.Text = "0:00";

            if (isPlaying)
                Play();
        }

        // ── Playback controls ──────────────────────────────

        private void Play()
        {
            axWindowsMediaPlayer1.Ctlcontrols.play();
            isPlaying = true;
            btnPlayPause.Text = "⏸ Pause";
            progressTimer.Start();
        }

        private void Pause()
        {
            axWindowsMediaPlayer1.Ctlcontrols.pause();
            isPlaying = false;
            btnPlayPause.Text = "▶ Play";
            progressTimer.Stop();
        }

        private void btnPlayPause_Click(object sender, EventArgs e)
        {
            if (playlist.Count == 0) return;
            if (currentIndex == -1) LoadTrack(0);

            if (isPlaying) Pause();
            else Play();
        }

        private void btnPrev_Click(object sender, EventArgs e)
        {
            if (currentIndex > 0)
                LoadTrack(currentIndex - 1);
        }

        private void btnNext_Click(object sender, EventArgs e)
        {
            if (currentIndex < playlist.Count - 1)
                LoadTrack(currentIndex + 1);
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            axWindowsMediaPlayer1.Ctlcontrols.stop();
            isPlaying = false;
            btnPlayPause.Text = "▶ Play";
            progressTimer.Stop();
            trackBarProgress.Value = 0;
            lblCurrentTime.Text = "0:00";
        }

        // ── Progress bar ───────────────────────────────────

        private void UpdateProgress()
        {
            try
            {
                double duration = axWindowsMediaPlayer1.currentMedia?.duration ?? 0;
                double position = axWindowsMediaPlayer1.Ctlcontrols.currentPosition;

                if (duration > 0)
                {
                    trackBarProgress.Value = (int)(position / duration * 100);
                    lblCurrentTime.Text = FormatTime(position);
                    lblTotalTime.Text = FormatTime(duration);
                }
            }
            catch { }
        }

        private void trackBarProgress_Scroll(object sender, EventArgs e)
        {
            double duration = axWindowsMediaPlayer1.currentMedia?.duration ?? 0;
            if (duration > 0)
                axWindowsMediaPlayer1.Ctlcontrols.currentPosition =
                    duration * trackBarProgress.Value / 100;
        }

        // ── Volume ─────────────────────────────────────────

        private void trackBarVolume_Scroll(object sender, EventArgs e)
        {
            axWindowsMediaPlayer1.settings.volume = trackBarVolume.Value;
        }

        // ── Auto-advance playlist ──────────────────────────

        private void OnPlayStateChange(object sender,
            AxWMPLib._WMPOCXEvents_PlayStateChangeEvent e)
        {
            // State 8 = MediaEnded
            if (e.newState == 8 && currentIndex < playlist.Count - 1)
                LoadTrack(currentIndex + 1);
        }

        // ── Playlist click ─────────────────────────────────

        private void listBoxPlaylist_DoubleClick(object sender, EventArgs e)
        {
            if (listBoxPlaylist.SelectedIndex >= 0)
            {
                LoadTrack(listBoxPlaylist.SelectedIndex);
                Play();
            }
        }

        // ── Helper ─────────────────────────────────────────

        private string FormatTime(double seconds)
        {
            var t = TimeSpan.FromSeconds(seconds);
            return t.Hours > 0
                ? $"{t.Hours}:{t.Minutes:D2}:{t.Seconds:D2}"
                : $"{t.Minutes}:{t.Seconds:D2}";
        }

        private void listBoxPlaylist_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
            else
                e.Effect = DragDropEffects.None;
        }

        private void listBoxPlaylist_DragDrop(object sender, DragEventArgs e)
        {
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);

            foreach (string file in files)
            {
                string ext = Path.GetExtension(file).ToLower();

                if (ext == ".mp3" || ext == ".wav" || ext == ".wma" || ext == ".aac" || ext == ".flac")
                {
                    playlist.Add(file);
                    listBoxPlaylist.Items.Add(Path.GetFileNameWithoutExtension(file));
                }
            }
        }

        private void btnAddFiles_Click_1(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Multiselect = true;
                ofd.Filter = "Audio Files|*.mp3;*.wav;*.wma;*.aac;*.flac";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    foreach (string file in ofd.FileNames)
                    {
                        playlist.Add(file);

                        listBoxPlaylist.Items.Add(
                            Path.GetFileNameWithoutExtension(file)
                        );
                    }

                    // Load first track automatically
                    if (currentIndex == -1 && playlist.Count > 0)
                    {
                        LoadTrack(0);
                    }
                  //  MessageBox.Show("Add Files Is Clicked");
                }
            }
        }

        private void btnPrev_Click_1(object sender, EventArgs e)
        {
            if (currentIndex > 0)
                LoadTrack(currentIndex - 1);
        }

        private void btnPlayPause_Click_1(object sender, EventArgs e)
        {
            if (playlist.Count == 0) return;
            if (currentIndex == -1) LoadTrack(0);

            if (isPlaying) Pause();
            else Play();
        }

        private void btnStop_Click_1(object sender, EventArgs e)
        {
            axWindowsMediaPlayer1.Ctlcontrols.stop();
            isPlaying = false;
            btnPlayPause.Text = "▶ Play";
            progressTimer.Stop();
            trackBarProgress.Value = 0;
            lblCurrentTime.Text = "0:00";
        }

        private void btnNext_Click_1(object sender, EventArgs e)
        {
            LoadAlbumArt(playlist[currentIndex]);
            if (currentIndex < playlist.Count - 1)
                LoadTrack(currentIndex + 1);

        }
        public void LoadAndPlay(string filePath)
        {
            LoadAlbumArt(playlist[currentIndex]);
           // axWindowsMediaPlayer1.URL = filePath;
            PlayCurrentSong();
            axWindowsMediaPlayer1.Ctlcontrols.play();

            this.Text = "Saucy Player - " + Path.GetFileName(filePath);
           
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            groupBox1.Text = "";
            // In your Form_Load
            // pictureBox1.Image = defaultImage;
            lblTrackInfo.Text = "";
            lblTrackName.Text = "";
            // Make labels transparent
            lblTrackName.BackColor = Color.Transparent;
            lblTrackInfo.BackColor = Color.Transparent;

            // Make groupbox transparent
            groupBox1.BackColor = Color.Transparent;

            // Make trackbars transparent
            // trackBarVolume.BackColor = Color.Transparent;
            // trackBarProgress.BackColor = Color.Transparent; // your seek bar - use your actual name

            // Make pictureBox background transparent
            //  pictureBox1.BackColor = Color.Transparent;
            pictureBox2.BackColor = Color.Transparent;
            lblCurrentTime.BackColor = Color.Transparent;
            label2.BackColor = Color.Transparent;
            label3.BackColor = Color.Transparent;
            label4.BackColor = Color.Transparent;
            lblTotalTime.BackColor = Color.Transparent;
            label1.BackColor = Color.Transparent;

            string imagePath = Path.Combine(Application.StartupPath, "Logo.png");
            if (System.IO.File.Exists(imagePath))
            {
                bgImage = Image.FromFile(imagePath);
            }
            else
            {
                bgImage = SystemIcons.Information.ToBitmap();
            }
            this.ResizeRedraw = true;
            this.Invalidate();

            if (!string.IsNullOrEmpty(FileToAutoPlay))
            {
                //axWindowsMediaPlayer1.URL = FileToAutoPlay;
                PlayCurrentSong();
                axWindowsMediaPlayer1.Ctlcontrols.play();
                lblTrackName.Text = Path.GetFileNameWithoutExtension(FileToAutoPlay);
                LoadAlbumArt(playlist[currentIndex]);
                // Registration check
                if (Properties.Settings.Default.IsRegistered == false)
                {
                    RegisterFileAssociations();
                    Properties.Settings.Default.IsRegistered = true;
                    Properties.Settings.Default.Save();
                }

                if (!string.IsNullOrEmpty(FileToAutoPlay) && System.IO.File.Exists(FileToAutoPlay))
                {
                    playlist.Add(FileToAutoPlay);   // ← add to playlist FIRST
                    currentIndex = 0;               // ← set index
                    PlayCurrentSong();
                }

           
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);

            if (bgImage != null)
            {
                using (var attributes = new System.Drawing.Imaging.ImageAttributes())
                {
                    var matrix = new System.Drawing.Imaging.ColorMatrix();
                    matrix.Matrix33 = 0.2f; // opacity: 0.0 invisible → 1.0 full

                    attributes.SetColorMatrix(matrix,
                        System.Drawing.Imaging.ColorMatrixFlag.Default,
                        System.Drawing.Imaging.ColorAdjustType.Bitmap);

                    e.Graphics.DrawImage(
                        bgImage,
                        new Rectangle(0, 0, this.Width, this.Height),
                        0, 0, bgImage.Width, bgImage.Height,
                        GraphicsUnit.Pixel,
                        attributes
                    );
                }
            }
        }
        private void trackBarVolume_Scroll_1(object sender, EventArgs e)
        {
            axWindowsMediaPlayer1.settings.volume = trackBarVolume.Value;
        }
        private void PlayCurrentSong()
        {
            try
            {
                if (playlist.Count == 0)
                {
                   // MessageBox.Show("No songs in playlist.");
                    return;
                }

                axWindowsMediaPlayer1.URL = playlist[currentIndex];
                LoadAlbumArt(playlist[currentIndex]);
            }
            catch (FileNotFoundException)
            {
                MessageBox.Show("Song not found: " + playlist[currentIndex]);
                playlist.RemoveAt(currentIndex);
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("Cannot access this file. Permission denied.");
            }
            catch (System.Runtime.InteropServices.COMException)
            {
                MessageBox.Show("Media player failed to load the song.");
            }
            catch (ArgumentOutOfRangeException)
            {
                currentIndex = 0;
            }
            catch (Exception ex)
            {
                // Catch-all for anything unexpected
                MessageBox.Show("Unexpected error: " + ex.Message);
            }
        }

            
            private void RegisterFileAssociations()
            {
            try
            {
                // Get the path to your .exe
                string exePath = Assembly.GetExecutingAssembly().Location;

                // List of audio formats you want to support
                string[] extensions = { ".mp3", ".wav", ".wma", ".flac", ".aac", ".ogg" };

                foreach (string ext in extensions)
                {
                    // Step 1: Register the extension
                    Registry.SetValue(@"HKEY_CURRENT_USER\Software\Classes\" + ext,
                        "", "MyMusicPlayer" + ext);

                    // Step 2: Register the app command for that extension
                    Registry.SetValue(
                        @"HKEY_CURRENT_USER\Software\Classes\MyMusicPlayer" + ext + @"\shell\open\command",
                        "",
                        "\"" + exePath + "\" \"%1\""  // %1 = the file path passed by Windows
                    );

                    // Step 3: Add to "Open With" list in File Explorer
                    Registry.SetValue(
                        @"HKEY_CURRENT_USER\Software\Classes\" + ext + @"\OpenWithProgids",
                        "MyMusicPlayer" + ext,
                        ""
                    );
                    Registry.SetValue(
        @"HKEY_CURRENT_USER\Software\Classes\MyMusicPlayer" + ext + @"\DefaultIcon",
        "",
        "\"" + exePath + "\",0"); // ,0 means use the first icon in the exe
                }

                MessageBox.Show("App registered successfully! You can now open audio files with this player.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Registration failed: " + ex.Message);
            }
        }

        private void btnSetDefault_Click(object sender, EventArgs e)
        {
            RegisterFileAssociations();
            btnSetDefault.Visible = false;
        }

        private void btnPrev_MouseEnter(object sender, EventArgs e)
        {
            btnPrev.BackColor = Color.Tomato;
            btnPrev.ForeColor = Color.Azure;
        }

        private void btnPrev_MouseLeave(object sender, EventArgs e)
        {
            btnPrev.BackColor = Color.Azure;
            btnPrev.ForeColor = Color.Tomato;
        }

        private void btnPlayPause_MouseEnter(object sender, EventArgs e)
        {
            btnPlayPause.BackColor = Color.Tomato;
            btnPlayPause.ForeColor = Color.Azure;
        }

        private void btnPlayPause_MouseLeave(object sender, EventArgs e)
        {
            btnPlayPause.BackColor = Color.Azure;
            btnPlayPause.ForeColor = Color.Tomato;
        }

        private void btnNext_MouseEnter(object sender, EventArgs e)
        {
            btnNext.BackColor = Color.Tomato;
            btnNext.ForeColor = Color.Azure;
        }

        private void btnNext_MouseLeave(object sender, EventArgs e)
        {
            btnNext.BackColor = Color.Azure;
            btnNext.ForeColor = Color.Tomato;
        }

        private void btnStop_MouseEnter(object sender, EventArgs e)
        {
            btnStop.BackColor = Color.Tomato;
            btnStop.ForeColor = Color.Azure;
        }

        private void btnStop_MouseLeave(object sender, EventArgs e)
        {
            btnStop.BackColor = Color.Azure;
            btnStop.ForeColor = Color.Tomato;
        }

        // ── Sidebar hover effects ──
        private void SidebarItem_MouseEnter(object sender, EventArgs e)
        {
            Label lbl = (Label)sender;
            lbl.BackColor = Color.FromArgb(160, 82, 45); // slightly lighter on hover
        }

        private void SidebarItem_MouseLeave(object sender, EventArgs e)
        {
            Label lbl = (Label)sender;
            lbl.BackColor = Color.FromArgb(139, 69, 19); // back to dark brown
        }

        // ── Library: shows all songs in playlist ──
        //private void lblLibrary_Click(object sender, EventArgs e)
        //{
        //    // Show a ListBox with all songs if you have one
        //    // Or just highlight the current view
        //    MessageBox.Show("Library: " + playlist.Count + " songs loaded.");
        //}

        // ── Playlist: scrolls to / focuses playlist listbox ──
        //private void lblPlaylist_Click(object sender, EventArgs e)
        //{
        //    listBoxPlaylist.Focus(); // focus your existing playlist listbox
        //}

        // ── Favorites: filter songs marked as favourite ──
        //private void lblFavorites_Click(object sender, EventArgs e)
        //{
        //    MessageBox.Show("Favorites coming soon!");
        //    // Later: maintain a List<string> favorites and display them
        //}

        // ── Add Music: same as your existing Add Files button ──
        //private void lblAddMusic_Click(object sender, EventArgs e)
        //{
        //    MessageBox.Show("Clicked");
        //    btnAddFiles.PerformClick(); // triggers your existing Add Files button
        //}

        private void btnAddFiles_MouseEnter(object sender, EventArgs e)
        {
            btnAddFiles.BackColor = Color.LawnGreen;
        }

        private void btnAddFiles_MouseLeave(object sender, EventArgs e)
        {
            btnAddFiles.BackColor = Color.GhostWhite;
        }
    }
    
}
