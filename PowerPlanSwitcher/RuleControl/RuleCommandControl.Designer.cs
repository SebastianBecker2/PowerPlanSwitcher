namespace PowerPlanSwitcher.RuleControl
{
    partial class RuleCommandControl
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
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

        #region Component Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            tableLayoutPanel1 = new TableLayoutPanel();
            GrpActivation = new GroupBox();
            activationLayout = new TableLayoutPanel();
            ChbEnableActivation = new CheckBox();
            LblActivationPath = new Label();
            TxtActivationPath = new TextBox();
            BtnBrowseActivation = new Button();
            LblActivationArguments = new Label();
            TxtActivationArguments = new TextBox();
            GrpDeactivation = new GroupBox();
            deactivationLayout = new TableLayoutPanel();
            ChbEnableDeactivation = new CheckBox();
            LblDeactivationPath = new Label();
            TxtDeactivationPath = new TextBox();
            BtnBrowseDeactivation = new Button();
            LblDeactivationArguments = new Label();
            TxtDeactivationArguments = new TextBox();
            tableLayoutPanel1.SuspendLayout();
            GrpActivation.SuspendLayout();
            activationLayout.SuspendLayout();
            GrpDeactivation.SuspendLayout();
            deactivationLayout.SuspendLayout();
            SuspendLayout();
            //
            // tableLayoutPanel1
            //
            tableLayoutPanel1.ColumnCount = 1;
            tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanel1.Controls.Add(GrpActivation, 0, 0);
            tableLayoutPanel1.Controls.Add(GrpDeactivation, 0, 1);
            tableLayoutPanel1.Dock = DockStyle.Fill;
            tableLayoutPanel1.Location = new Point(0, 0);
            tableLayoutPanel1.Name = "tableLayoutPanel1";
            tableLayoutPanel1.RowCount = 2;
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tableLayoutPanel1.Size = new Size(645, 196);
            tableLayoutPanel1.TabIndex = 0;
            //
            // GrpActivation
            //
            GrpActivation.Controls.Add(activationLayout);
            GrpActivation.Dock = DockStyle.Fill;
            GrpActivation.Location = new Point(3, 3);
            GrpActivation.Name = "GrpActivation";
            GrpActivation.Size = new Size(639, 92);
            GrpActivation.TabIndex = 0;
            GrpActivation.TabStop = false;
            GrpActivation.Text = "When activated";
            //
            // activationLayout
            //
            activationLayout.ColumnCount = 3;
            activationLayout.ColumnStyles.Add(new ColumnStyle());
            activationLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            activationLayout.ColumnStyles.Add(new ColumnStyle());
            activationLayout.Controls.Add(ChbEnableActivation, 0, 0);
            activationLayout.Controls.Add(LblActivationPath, 0, 1);
            activationLayout.Controls.Add(TxtActivationPath, 1, 1);
            activationLayout.Controls.Add(BtnBrowseActivation, 2, 1);
            activationLayout.Controls.Add(LblActivationArguments, 0, 2);
            activationLayout.Controls.Add(TxtActivationArguments, 1, 2);
            activationLayout.Dock = DockStyle.Fill;
            activationLayout.Location = new Point(3, 19);
            activationLayout.Name = "activationLayout";
            activationLayout.RowCount = 3;
            activationLayout.RowStyles.Add(new RowStyle());
            activationLayout.RowStyles.Add(new RowStyle());
            activationLayout.RowStyles.Add(new RowStyle());
            activationLayout.Size = new Size(633, 70);
            activationLayout.TabIndex = 0;
            //
            // ChbEnableActivation
            //
            ChbEnableActivation.AutoSize = true;
            activationLayout.SetColumnSpan(ChbEnableActivation, 3);
            ChbEnableActivation.Location = new Point(3, 3);
            ChbEnableActivation.Name = "ChbEnableActivation";
            ChbEnableActivation.Size = new Size(133, 19);
            ChbEnableActivation.TabIndex = 0;
            ChbEnableActivation.Text = "Enable command";
            ChbEnableActivation.UseVisualStyleBackColor = true;
            ChbEnableActivation.CheckedChanged += ChbEnableActivation_CheckedChanged;
            //
            // LblActivationPath
            //
            LblActivationPath.AutoSize = true;
            LblActivationPath.Dock = DockStyle.Fill;
            LblActivationPath.Location = new Point(3, 25);
            LblActivationPath.Name = "LblActivationPath";
            LblActivationPath.Size = new Size(70, 23);
            LblActivationPath.TabIndex = 1;
            LblActivationPath.Text = "Executable:";
            LblActivationPath.TextAlign = ContentAlignment.MiddleRight;
            //
            // TxtActivationPath
            //
            TxtActivationPath.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            TxtActivationPath.Location = new Point(79, 28);
            TxtActivationPath.Name = "TxtActivationPath";
            TxtActivationPath.Size = new Size(467, 23);
            TxtActivationPath.TabIndex = 2;
            //
            // BtnBrowseActivation
            //
            BtnBrowseActivation.Location = new Point(552, 28);
            BtnBrowseActivation.Name = "BtnBrowseActivation";
            BtnBrowseActivation.Size = new Size(78, 23);
            BtnBrowseActivation.TabIndex = 3;
            BtnBrowseActivation.Text = "Browse...";
            BtnBrowseActivation.UseVisualStyleBackColor = true;
            BtnBrowseActivation.Click += BtnBrowseActivation_Click;
            //
            // LblActivationArguments
            //
            LblActivationArguments.AutoSize = true;
            LblActivationArguments.Dock = DockStyle.Fill;
            LblActivationArguments.Location = new Point(3, 48);
            LblActivationArguments.Name = "LblActivationArguments";
            LblActivationArguments.Size = new Size(70, 22);
            LblActivationArguments.TabIndex = 4;
            LblActivationArguments.Text = "Arguments:";
            LblActivationArguments.TextAlign = ContentAlignment.MiddleRight;
            //
            // TxtActivationArguments
            //
            TxtActivationArguments.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            activationLayout.SetColumnSpan(TxtActivationArguments, 2);
            TxtActivationArguments.Location = new Point(79, 54);
            TxtActivationArguments.Name = "TxtActivationArguments";
            TxtActivationArguments.Size = new Size(551, 23);
            TxtActivationArguments.TabIndex = 4;
            //
            // GrpDeactivation
            //
            GrpDeactivation.Controls.Add(deactivationLayout);
            GrpDeactivation.Dock = DockStyle.Fill;
            GrpDeactivation.Location = new Point(3, 101);
            GrpDeactivation.Name = "GrpDeactivation";
            GrpDeactivation.Size = new Size(639, 92);
            GrpDeactivation.TabIndex = 1;
            GrpDeactivation.TabStop = false;
            GrpDeactivation.Text = "When deactivated";
            //
            // deactivationLayout
            //
            deactivationLayout.ColumnCount = 3;
            deactivationLayout.ColumnStyles.Add(new ColumnStyle());
            deactivationLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            deactivationLayout.ColumnStyles.Add(new ColumnStyle());
            deactivationLayout.Controls.Add(ChbEnableDeactivation, 0, 0);
            deactivationLayout.Controls.Add(LblDeactivationPath, 0, 1);
            deactivationLayout.Controls.Add(TxtDeactivationPath, 1, 1);
            deactivationLayout.Controls.Add(BtnBrowseDeactivation, 2, 1);
            deactivationLayout.Controls.Add(LblDeactivationArguments, 0, 2);
            deactivationLayout.Controls.Add(TxtDeactivationArguments, 1, 2);
            deactivationLayout.Dock = DockStyle.Fill;
            deactivationLayout.Location = new Point(3, 19);
            deactivationLayout.Name = "deactivationLayout";
            deactivationLayout.RowCount = 3;
            deactivationLayout.RowStyles.Add(new RowStyle());
            deactivationLayout.RowStyles.Add(new RowStyle());
            deactivationLayout.RowStyles.Add(new RowStyle());
            deactivationLayout.Size = new Size(633, 70);
            deactivationLayout.TabIndex = 0;
            //
            // ChbEnableDeactivation
            //
            ChbEnableDeactivation.AutoSize = true;
            deactivationLayout.SetColumnSpan(ChbEnableDeactivation, 3);
            ChbEnableDeactivation.Location = new Point(3, 3);
            ChbEnableDeactivation.Name = "ChbEnableDeactivation";
            ChbEnableDeactivation.Size = new Size(133, 19);
            ChbEnableDeactivation.TabIndex = 0;
            ChbEnableDeactivation.Text = "Enable command";
            ChbEnableDeactivation.UseVisualStyleBackColor = true;
            ChbEnableDeactivation.CheckedChanged += ChbEnableDeactivation_CheckedChanged;
            //
            // LblDeactivationPath
            //
            LblDeactivationPath.AutoSize = true;
            LblDeactivationPath.Dock = DockStyle.Fill;
            LblDeactivationPath.Location = new Point(3, 25);
            LblDeactivationPath.Name = "LblDeactivationPath";
            LblDeactivationPath.Size = new Size(70, 23);
            LblDeactivationPath.TabIndex = 1;
            LblDeactivationPath.Text = "Executable:";
            LblDeactivationPath.TextAlign = ContentAlignment.MiddleRight;
            //
            // TxtDeactivationPath
            //
            TxtDeactivationPath.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            TxtDeactivationPath.Location = new Point(79, 28);
            TxtDeactivationPath.Name = "TxtDeactivationPath";
            TxtDeactivationPath.Size = new Size(467, 23);
            TxtDeactivationPath.TabIndex = 2;
            //
            // BtnBrowseDeactivation
            //
            BtnBrowseDeactivation.Location = new Point(552, 28);
            BtnBrowseDeactivation.Name = "BtnBrowseDeactivation";
            BtnBrowseDeactivation.Size = new Size(78, 23);
            BtnBrowseDeactivation.TabIndex = 3;
            BtnBrowseDeactivation.Text = "Browse...";
            BtnBrowseDeactivation.UseVisualStyleBackColor = true;
            BtnBrowseDeactivation.Click += BtnBrowseDeactivation_Click;
            //
            // LblDeactivationArguments
            //
            LblDeactivationArguments.AutoSize = true;
            LblDeactivationArguments.Dock = DockStyle.Fill;
            LblDeactivationArguments.Location = new Point(3, 48);
            LblDeactivationArguments.Name = "LblDeactivationArguments";
            LblDeactivationArguments.Size = new Size(70, 22);
            LblDeactivationArguments.TabIndex = 4;
            LblDeactivationArguments.Text = "Arguments:";
            LblDeactivationArguments.TextAlign = ContentAlignment.MiddleRight;
            //
            // TxtDeactivationArguments
            //
            TxtDeactivationArguments.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            deactivationLayout.SetColumnSpan(TxtDeactivationArguments, 2);
            TxtDeactivationArguments.Location = new Point(79, 54);
            TxtDeactivationArguments.Name = "TxtDeactivationArguments";
            TxtDeactivationArguments.Size = new Size(551, 23);
            TxtDeactivationArguments.TabIndex = 4;
            //
            // RuleCommandControl
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(tableLayoutPanel1);
            Name = "RuleCommandControl";
            Size = new Size(645, 196);
            tableLayoutPanel1.ResumeLayout(false);
            GrpActivation.ResumeLayout(false);
            activationLayout.ResumeLayout(false);
            activationLayout.PerformLayout();
            GrpDeactivation.ResumeLayout(false);
            deactivationLayout.ResumeLayout(false);
            deactivationLayout.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private TableLayoutPanel tableLayoutPanel1;
        private GroupBox GrpActivation;
        private TableLayoutPanel activationLayout;
        private CheckBox ChbEnableActivation;
        private Label LblActivationPath;
        private TextBox TxtActivationPath;
        private Button BtnBrowseActivation;
        private Label LblActivationArguments;
        private TextBox TxtActivationArguments;
        private GroupBox GrpDeactivation;
        private TableLayoutPanel deactivationLayout;
        private CheckBox ChbEnableDeactivation;
        private Label LblDeactivationPath;
        private TextBox TxtDeactivationPath;
        private Button BtnBrowseDeactivation;
        private Label LblDeactivationArguments;
        private TextBox TxtDeactivationArguments;
    }
}
