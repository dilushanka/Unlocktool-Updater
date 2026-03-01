using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;

class UnlockToolUpdaterForm : Form
{
    private TextBox txtOutput;
    private Button btnStart;
    private Button btnCancel;
    private Label lblStatus;
    private ProgressBar progressBar;
    private Panel pnlSocial;
    private Process currentProcess;
    private string scriptName = "Update-UnlockTool.ps1";
    private string updateUrl = "https://redfix.lk/unlocktool-updater/";

    public UnlockToolUpdaterForm()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        this.Text = "UnlockTool Updater - RedFix.lk";
        this.Size = new Size(600, 580);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.Icon = SystemIcons.Shield; // Use system icon

        lblStatus = new Label();
        lblStatus.Text = "Ready to update UnlockTool.";
        lblStatus.Location = new Point(20, 20);
        lblStatus.Size = new Size(545, 20);

        btnStart = new Button();
        btnStart.Text = "Start Update";
        btnStart.Location = new Point(20, 50);
        btnStart.Size = new Size(120, 30);
        btnStart.Click += BtnStart_Click;

        btnCancel = new Button();
        btnCancel.Text = "Cancel";
        btnCancel.Location = new Point(150, 50);
        btnCancel.Size = new Size(100, 30);
        btnCancel.Enabled = false;
        btnCancel.Click += BtnCancel_Click;

        progressBar = new ProgressBar();
        progressBar.Location = new Point(260, 50);
        progressBar.Size = new Size(305, 30);
        progressBar.Minimum = 0;
        progressBar.Maximum = 100;

        txtOutput = new TextBox();
        txtOutput.Multiline = true;
        txtOutput.ReadOnly = true;
        txtOutput.ScrollBars = ScrollBars.Vertical;
        txtOutput.Location = new Point(20, 100);
        txtOutput.Size = new Size(545, 340);
        txtOutput.BackColor = Color.Black;
        txtOutput.ForeColor = Color.Lime;
        txtOutput.Font = new Font("Consolas", 10);

        pnlSocial = new Panel();
        pnlSocial.Location = new Point(20, 460);
        pnlSocial.Size = new Size(545, 60);
        
        AddSocialLink("🌐 Website: Redfix.lk", "https://redfix.lk/", 0);
        AddSocialLink("📘 Facebook: RedFixLK", "https://facebook.com/RedFixLK", 180);
        AddSocialLink("🎵 TikTok: @redfix.lk", "https://www.tiktok.com/@redfix.lk", 370);

        this.Controls.Add(lblStatus);
        this.Controls.Add(btnStart);
        this.Controls.Add(btnCancel);
        this.Controls.Add(progressBar);
        this.Controls.Add(txtOutput);
        this.Controls.Add(pnlSocial);
    }

    private void AddSocialLink(string text, string url, int x)
    {
        LinkLabel link = new LinkLabel();
        link.Text = text;
        link.AutoSize = true;
        link.Location = new Point(x, 10);
        link.LinkClicked += (s, e) => Process.Start(url);
        pnlSocial.Controls.Add(link);
    }

    private async void BtnStart_Click(object sender, EventArgs e)
    {
        string scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, scriptName);

        if (!File.Exists(scriptPath))
        {
            ShowUpdateError(string.Format("{0} not found.", scriptName));
            return;
        }

        btnStart.Enabled = false;
        btnCancel.Enabled = true;
        lblStatus.Text = "Updating...";
        txtOutput.Clear();
        progressBar.Value = 0;

        int exitCode = await Task.Run(() => RunScript(scriptPath));

        if (exitCode != 0 && exitCode != -1) // -1 is our custom code for manual cancel
        {
            ShowUpdateError("The update process failed.");
        }
        else if (exitCode == 0)
        {
            lblStatus.Text = "Update completed successfully!";
        }

        btnStart.Enabled = true;
        btnCancel.Enabled = false;
    }

    private void BtnCancel_Click(object sender, EventArgs e)
    {
        if (currentProcess != null && !currentProcess.HasExited)
        {
            try { currentProcess.Kill(); } catch { }
            lblStatus.Text = "Update cancelled by user.";
            AppendOutput("--- UPDATE CANCELLED ---");
        }
    }

    private void ShowUpdateError(string message)
    {
        AppendOutput("\n[ERROR] " + message);
        lblStatus.Text = "Update failed. See log below.";
        
        if (MessageBox.Show(message + "\n\nWould you like to visit the manual update page?", "Update Error", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
        {
            Process.Start(updateUrl);
        }
    }

    private int RunScript(string scriptPath)
    {
        ProcessStartInfo startInfo = new ProcessStartInfo();
        startInfo.FileName = "powershell.exe";
        startInfo.Arguments = string.Format("-NoProfile -ExecutionPolicy Bypass -File \"{0}\"", scriptPath);
        startInfo.UseShellExecute = false;
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;
        startInfo.CreateNoWindow = true;

        try
        {
            using (currentProcess = new Process())
            {
                currentProcess.StartInfo = startInfo;
                currentProcess.OutputDataReceived += (s, ev) => HandleOutput(ev.Data);
                currentProcess.ErrorDataReceived += (s, ev) => HandleOutput(ev.Data);

                currentProcess.Start();
                currentProcess.BeginOutputReadLine();
                currentProcess.BeginErrorReadLine();
                currentProcess.WaitForExit();
                return currentProcess.ExitCode;
            }
        }
        catch (Exception ex)
        {
            AppendOutput("Exception: " + ex.Message);
            return 1;
        }
        finally
        {
            currentProcess = null;
        }
    }

    private void HandleOutput(string text)
    {
        if (text == null) return;

        if (text.StartsWith("PROGRESS:"))
        {
            UpdateProgress(text);
        }
        else
        {
            AppendOutput(text);
        }
    }

    private void UpdateProgress(string progressText)
    {
        if (this.InvokeRequired)
        {
            this.Invoke(new Action<string>(UpdateProgress), progressText);
            return;
        }

        try
        {
            // Format: PROGRESS: 12.5/50.2 (25%)
            string data = progressText.Replace("PROGRESS:", "").Trim();
            string stats = data.Split('(')[0].Trim();
            string percentStr = data.Split('(')[1].Replace("%)", "").Trim();

            int percent = (int)float.Parse(percentStr);
            if (percent > 100) percent = 100;
            progressBar.Value = percent;
            lblStatus.Text = string.Format("Downloading: {0} MB", stats);
        }
        catch { }
    }

    private void AppendOutput(string text)
    {
        if (this.InvokeRequired)
        {
            this.Invoke(new Action<string>(AppendOutput), text);
            return;
        }
        
        txtOutput.AppendText(text + Environment.NewLine);
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new UnlockToolUpdaterForm());
    }
}
