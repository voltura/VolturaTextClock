namespace VolturaTextClock;

partial class VolturaTextClockForm
{
    private System.ComponentModel.IContainer components;
    private System.Windows.Forms.Timer clockTimer;
    private System.Windows.Forms.PictureBox clockPicBox;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        clockTimer = new System.Windows.Forms.Timer(components);
        clockPicBox = new System.Windows.Forms.PictureBox();
        ((System.ComponentModel.ISupportInitialize)clockPicBox).BeginInit();
        SuspendLayout();

        clockTimer.Tick += ClockTimer_Tick;
        clockPicBox.Dock = System.Windows.Forms.DockStyle.Fill;
        clockPicBox.Name = "clockPicBox";
        clockPicBox.TabStop = false;

        AutoScaleDimensions = new System.Drawing.SizeF(96, 96);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        ClientSize = new System.Drawing.Size(480, 480);
        ControlBox = false;
        Controls.Add(clockPicBox);
        DoubleBuffered = true;
        FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
        MaximizeBox = false;
        MinimizeBox = true;
        Name = "VolturaTextClockForm";
        StartPosition = System.Windows.Forms.FormStartPosition.Manual;
        Location = new System.Drawing.Point(40, 40);
        Text = "Voltura TextClock";
        FormClosing += VolturaTextClockForm_FormClosing;
        Load += VolturaTextClockForm_Load;

        ((System.ComponentModel.ISupportInitialize)clockPicBox).EndInit();
        ResumeLayout(false);
    }
}
