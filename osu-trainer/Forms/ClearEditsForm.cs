using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace osu_trainer.Forms
{
    sealed class ClearEditsForm : Form
    {
        public ClearEditsForm(IList<string> files)
        {
            Text = "Remove trainer maps";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(440, 380);
            BackColor = Colors.FormBg;
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 9f, FontStyle.Regular);

            var label = new Label
            {
                Text = "These difficulties were made by the trainer. Originals stay.",
                ForeColor = Colors.PaleBlue,
                BackColor = Colors.FormBg,
                Location = new Point(16, 12),
                Size = new Size(408, 32),
            };
            var list = new ListBox
            {
                Location = new Point(16, 48),
                Size = new Size(408, 268),
                BackColor = Color.FromArgb(28, 25, 40),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.None,
                IntegralHeight = false,
            };
            foreach (string file in files)
                list.Items.Add(Path.GetFileName(file));
            var clear = new Button
            {
                Text = "Clear",
                DialogResult = DialogResult.OK,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(255, 102, 170),
                Location = new Point(248, 332),
                Size = new Size(84, 32),
            };
            var cancel = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Colors.PaleBlue,
                BackColor = Colors.FormBg,
                Location = new Point(340, 332),
                Size = new Size(84, 32),
            };
            clear.FlatAppearance.BorderSize = 0;
            cancel.FlatAppearance.BorderSize = 0;
            AcceptButton = cancel;
            CancelButton = cancel;
            Controls.Add(label);
            Controls.Add(list);
            Controls.Add(clear);
            Controls.Add(cancel);
        }
    }
}
