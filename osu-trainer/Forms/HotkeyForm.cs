using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace osu_trainer.Forms
{
    public partial class HotkeyForm : Form
    {
        // TODO: move this to a separate class
        private static Dictionary<Keys, string> AcceptedKeysToString = new Dictionary<Keys, string>() {
            [Keys.A] = "A",
            [Keys.B] = "B",
            [Keys.C] = "C",
            [Keys.D] = "D",
            [Keys.E] = "E",
            [Keys.F] = "F",
            [Keys.G] = "G",
            [Keys.H] = "H",
            [Keys.I] = "I",
            [Keys.J] = "J",
            [Keys.K] = "K",
            [Keys.L] = "L",
            [Keys.M] = "M",
            [Keys.N] = "N",
            [Keys.O] = "O",
            [Keys.P] = "P",
            [Keys.Q] = "Q",
            [Keys.R] = "R",
            [Keys.S] = "S",
            [Keys.T] = "T",
            [Keys.U] = "U",
            [Keys.V] = "V",
            [Keys.W] = "W",
            [Keys.X] = "X",
            [Keys.Y] = "Y",
            [Keys.Z] = "Z",
            [Keys.D1] = "1",
            [Keys.D2] = "2",
            [Keys.D3] = "3",
            [Keys.D4] = "4",
            [Keys.D5] = "5",
            [Keys.D6] = "6",
            [Keys.D7] = "7",
            [Keys.D8] = "8",
            [Keys.D9] = "9",
            [Keys.D0] = "0",
            [Keys.OemMinus] = "-",
            [Keys.Oemplus] = "=",
            [Keys.OemOpenBrackets] = "[",
            [Keys.OemCloseBrackets] = "]",
            [Keys.OemPipe] = @"\",
            [Keys.OemSemicolon] = ";",
            [Keys.OemQuotes] = "'",
            [Keys.Oemtilde] = "`",
            [Keys.Oemcomma] = ",",
            [Keys.OemPeriod] = ".",
            [Keys.OemQuestion] = "/"
        };
        private int desiredStartLocationX;
        private int desiredStartLocationY;
        private bool WaitingForKeypress = false;
        private int WhichHotkey = 0; // 0: Generate Map, // 1-4: Execute Profile 1-4
        private List<Button> buttons;
        private List<Label> pressLabels;
        public List<Keys> Hotkeys;
        public HotkeyForm(int x, int y, List<Keys> hotkeys)
        {
            InitializeComponent();
            ClientSize = new Size(321, 313);
            pressLabels = new List<Label>() { pressAKeyLabel5, pressAKeyLabel1, pressAKeyLabel2, pressAKeyLabel3, pressAKeyLabel4 };
            buttons = new List<Button>() { button5, button1, button2, button3, button4 };
            buttons.Add(AddHotkeyRow("Spike", 177));
            buttons.Add(AddHotkeyRow("Onward", 209));
            buttons.Add(AddHotkeyRow("Remove maps", 241));

            desiredStartLocationX = x;
            desiredStartLocationY = y;

            if (hotkeys.Count != buttons.Count)
                throw new ArgumentException("bad hotkey list length");
            Hotkeys = hotkeys;

            UpdateButtonLabels();
            foreach (var label in pressLabels)
                label.Visible = false;
            Focus();
        }

        Button AddHotkeyRow(string caption, int y)
        {
            var name = new Label
            {
                Text = caption,
                Location = new Point(14, y),
                AutoSize = true,
                ForeColor = SpeedLabel.ForeColor,
                Font = SpeedLabel.Font,
                BackColor = Color.Transparent,
            };
            var chord = new Label
            {
                Text = "Ctrl + Shift + ",
                Location = new Point(118, y),
                Size = new Size(88, 24),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = label5.ForeColor,
                Font = label5.Font,
                BackColor = Color.Transparent,
            };
            var button = new Button
            {
                FlatStyle = FlatStyle.Flat,
                Font = button5.Font,
                ForeColor = button5.ForeColor,
                Location = new Point(209, y - 3),
                Size = button5.Size,
                BackColor = Color.Transparent,
            };
            button.FlatAppearance.BorderSize = 0;
            int index = buttons.Count;
            button.Click += (s, e) => StartEditingHotkey(index);
            var press = new Label
            {
                Text = "press a key...",
                Location = new Point(233, y),
                AutoSize = true,
                Visible = false,
                ForeColor = pressAKeyLabel5.ForeColor,
                Font = pressAKeyLabel5.Font,
                BackColor = Color.Transparent,
            };
            panel2.Controls.Add(name);
            panel2.Controls.Add(chord);
            panel2.Controls.Add(button);
            panel2.Controls.Add(press);
            pressLabels.Add(press);
            return button;
        }

        private void DisableAllButtons()
        {
            Console.WriteLine(button1.FlatAppearance.MouseDownBackColor);
            foreach (var button in buttons)
            {
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(48, 44, 67);
                button.FlatAppearance.MouseDownBackColor = Color.FromArgb(48, 44, 67);
                button.ForeColor = Color.DarkGray;
            }
        }
        private void EnableAllButtons()
        {
            foreach (var button in buttons)
            {
                button.FlatAppearance.MouseOverBackColor = Color.Empty;
                button.FlatAppearance.MouseDownBackColor = Color.Empty;
                button.ForeColor = Color.FromArgb(241, 250, 140);
            }
        }

        private void minimizeButton_Click(object sender, EventArgs e) => WindowState = FormWindowState.Minimized;
        private void closeButton_Click(object sender, EventArgs e) => Close();

        #region borderless window title bar
        private bool Drag;
        private int MouseX;
        private int MouseY;
        private void titlePanel_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            e.Graphics.DrawString(Text, new Font(Font, FontStyle.Regular), Brushes.White, 8, 8);
            ControlPaint.DrawBorder(e.Graphics, titlePanel.ClientRectangle,
                Color.Black, 1, ButtonBorderStyle.Solid, // left
                Color.Black, 1, ButtonBorderStyle.Solid, // top
                Color.Black, 1, ButtonBorderStyle.Solid, // right
                Color.FromArgb(43, 32, 56), 1, ButtonBorderStyle.Solid); // bottom
        }

        private void titlePanel_MouseDown(object sender, MouseEventArgs e)
        {
            Drag = true;
            MouseX = Cursor.Position.X - this.Left;
            MouseY = Cursor.Position.Y - this.Top;
        }

        private void titlePanel_MouseMove(object sender, MouseEventArgs e)
        {
            if (Drag)
            {
                this.Top = Cursor.Position.Y - MouseY;
                this.Left = Cursor.Position.X - MouseX;
            }
        }
        private void titlePanel_MouseUp(object sender, MouseEventArgs e) => Drag = false;
        #endregion

        private void HotkeyForm_Paint(object sender, PaintEventArgs e)
        {
            var borderRect = new Rectangle(ClientRectangle.X - 1, ClientRectangle.Y - 1, ClientRectangle.Width + 2, ClientRectangle.Height + 2);
            ControlPaint.DrawBorder(e.Graphics, borderRect, Color.Black, ButtonBorderStyle.Solid);
        }

        private void HotkeyForm_Load(object sender, EventArgs e)
        {
            DesktopLocation = new Point(desiredStartLocationX, desiredStartLocationY);
        }

        private void button1_Click(object sender, EventArgs e) => StartEditingHotkey(1);
        private void button2_Click(object sender, EventArgs e) => StartEditingHotkey(2);
        private void button3_Click(object sender, EventArgs e) => StartEditingHotkey(3);
        private void button4_Click(object sender, EventArgs e) => StartEditingHotkey(4);
        private void button5_Click(object sender, EventArgs e) => StartEditingHotkey(0);
        private void StartEditingHotkey(int whichHotkey)
        {
            if (WaitingForKeypress)
                return;
            WaitingForKeypress = true;
            WhichHotkey = whichHotkey;
            DisableAllButtons();
            buttons[WhichHotkey].ForeColor = Color.FromArgb(241, 250, 140);
            pressLabels[whichHotkey].Visible = true;
        }
        private void StopEditingHotkey()
        {
            WaitingForKeypress = false;
            EnableAllButtons();
            foreach (var label in pressLabels)
                label.Visible = false;
        }
        private void UpdateButtonLabels()
        {
            for (int i = 0; i < buttons.Count; i++)
                buttons[i].Text = AcceptedKeysToString[Hotkeys[i]];
        }


        private void HotkeyForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                if (WaitingForKeypress)
                    StopEditingHotkey();
                else
                    Close();
                return;
            }

            if (WaitingForKeypress)
            {
                // check for profile hotkey conflict
                if (WhichHotkey >= 0)
                {
                    for (int i = 0; i < Hotkeys.Count; i++)
                    {
                        if (WhichHotkey == i)
                            continue;
                        if (Hotkeys[i] == e.KeyCode)
                        {
                            foreach (var button in buttons)
                            {
                                if (button.ForeColor == Color.Red)
                                    button.ForeColor = Color.DarkGray;
                            }
                            buttons[i].ForeColor = Color.Red;
                            return;
                        }
                    }
                }
                if (AcceptedKeysToString.Keys.Contains(e.KeyCode))
                {
                    Hotkeys[WhichHotkey] = e.KeyCode;
                    UpdateButtonLabels();
                    StopEditingHotkey();
                }
            }
        }

        private void panel2_Paint(object sender, PaintEventArgs e)
        {
            ControlPaint.DrawBorder(e.Graphics, panel2.ClientRectangle,
                Color.Black, 1, ButtonBorderStyle.Solid, // left
                Color.FromArgb(48, 44, 67), 1, ButtonBorderStyle.Solid, // top
                Color.Black, 1, ButtonBorderStyle.Solid, // right
                Color.Black, 1, ButtonBorderStyle.Solid); // bottom
        }
    }
}
