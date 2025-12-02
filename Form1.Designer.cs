using System.Windows.Forms;

namespace GBACartBackup
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            lblStatus = new Label();
            listBackups = new ListView();
            Game = new ColumnHeader();
            LastBackup = new ColumnHeader();
            btnBackupNow = new Button();
            btnCloneCard = new Button();
            lblDestination = new Label();
            picGBA = new PictureBox();
            btnAbout = new Button();
            txtDestination = new TextBox();
            btnBrowse = new Button();
            Settings = new Button();
            ((System.ComponentModel.ISupportInitialize)picGBA).BeginInit();
            SuspendLayout();
            // 
            // lblStatus
            // 
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(625, 20);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(163, 15);
            lblStatus.TabIndex = 0;
            lblStatus.Text = "GBACart Status: Not Detected";
            // 
            // listBackups
            // 
            listBackups.Columns.AddRange(new ColumnHeader[] { Game, LastBackup });
            listBackups.Location = new Point(12, 41);
            listBackups.Name = "listBackups";
            listBackups.Size = new Size(553, 316);
            listBackups.TabIndex = 1;
            listBackups.UseCompatibleStateImageBehavior = false;
            listBackups.UseWaitCursor = true;
            listBackups.View = View.Details;
            listBackups.SelectedIndexChanged += listBackups_SelectedIndexChanged;
            // 
            // Game
            // 
            Game.Text = "Game";
            Game.Width = 200;
            // 
            // LastBackup
            // 
            LastBackup.Text = "Last Backup";
            LastBackup.Width = 200;
            // 
            // btnBackupNow
            // 
            btnBackupNow.Location = new Point(12, 363);
            btnBackupNow.Name = "btnBackupNow";
            btnBackupNow.Size = new Size(128, 23);
            btnBackupNow.TabIndex = 2;
            btnBackupNow.Text = "Backup Now";
            btnBackupNow.UseVisualStyleBackColor = true;
            btnBackupNow.Click += button1_Click;
            // 
            // btnCloneCard
            // 
            btnCloneCard.Location = new Point(146, 363);
            btnCloneCard.Name = "btnCloneCard";
            btnCloneCard.Size = new Size(128, 23);
            btnCloneCard.TabIndex = 3;
            btnCloneCard.Text = "Clone SD Card";
            btnCloneCard.UseVisualStyleBackColor = true;
            btnCloneCard.Click += btnCloneCard_Click;
            // 
            // lblDestination
            // 
            lblDestination.AutoSize = true;
            lblDestination.Location = new Point(12, 397);
            lblDestination.Name = "lblDestination";
            lblDestination.Size = new Size(70, 15);
            lblDestination.TabIndex = 4;
            lblDestination.Text = "Destination:";
            // 
            // picGBA
            // 
            picGBA.Location = new Point(571, 12);
            picGBA.Name = "picGBA";
            picGBA.Size = new Size(48, 48);
            picGBA.SizeMode = PictureBoxSizeMode.StretchImage;
            picGBA.TabIndex = 7;
            picGBA.TabStop = false;
            picGBA.Visible = false;
            // 
            // btnAbout
            // 
            btnAbout.Location = new Point(713, 414);
            btnAbout.Name = "btnAbout";
            btnAbout.Size = new Size(75, 23);
            btnAbout.TabIndex = 8;
            btnAbout.Text = "About";
            btnAbout.UseVisualStyleBackColor = true;
            btnAbout.Click += btnAbout_Click;
            // 
            // txtDestination
            // 
            txtDestination.Location = new Point(12, 415);
            txtDestination.Name = "txtDestination";
            txtDestination.Size = new Size(360, 23);
            txtDestination.TabIndex = 5;
            // 
            // btnBrowse
            // 
            btnBrowse.Location = new Point(378, 415);
            btnBrowse.Name = "btnBrowse";
            btnBrowse.Size = new Size(75, 23);
            btnBrowse.TabIndex = 6;
            btnBrowse.Text = "Browse...";
            btnBrowse.UseVisualStyleBackColor = true;
            btnBrowse.Click += btnBrowse_Click;
            // 
            // Settings
            // 
            Settings.Location = new Point(635, 411);
            Settings.Name = "Settings";
            Settings.Size = new Size(68, 26);
            Settings.TabIndex = 9;
            Settings.Text = "Settings";
            Settings.UseVisualStyleBackColor = true;
            Settings.Click += button1_Click_1;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(Settings);
            Controls.Add(btnAbout);
            Controls.Add(btnBrowse);
            Controls.Add(txtDestination);
            Controls.Add(lblDestination);
            Controls.Add(btnCloneCard);
            Controls.Add(btnBackupNow);
            Controls.Add(listBackups);
            Controls.Add(lblStatus);
            Controls.Add(picGBA);
            Name = "Form1";
            Text = "Form1";
            Load += Form1_Load;
            ((System.ComponentModel.ISupportInitialize)picGBA).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblStatus;
        private ListView listBackups;
        private ColumnHeader Game;
        private ColumnHeader LastBackup;
        private Button btnBackupNow;
        private Button btnCloneCard;
        private Label lblDestination;
        private PictureBox picGBA;
        private Button btnAbout;
        private TextBox txtDestination;
        private Button btnBrowse;
        private Button Settings;
    }
}
