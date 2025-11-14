using System;
using System.Windows.Forms;

public class InputDialog : Form
{
    private TextBox textBox;
    private Button okButton;
    private Button cancelButton;

    public string InputText { get; private set; }

    public InputDialog(string prompt, string title, string defaultValue = "")
    {
        // Form beállításai
        this.Text = title;
        this.Width = 300;
        this.Height = 150;

        // Label a prompt szöveggel
        Label label = new Label();
        label.Text = prompt;
        label.Location = new System.Drawing.Point(10, 20);
        label.Width = 260;
        this.Controls.Add(label);

        // TextBox a felhasználói inputhoz
        textBox = new TextBox();
        textBox.Text = defaultValue;
        textBox.Location = new System.Drawing.Point(10, 50);
        textBox.Width = 260;
        this.Controls.Add(textBox);

        // OK gomb
        okButton = new Button();
        okButton.Text = "OK";
        okButton.Location = new System.Drawing.Point(60, 80);
        okButton.DialogResult = DialogResult.OK;
        okButton.Click += (sender, e) => { this.InputText = textBox.Text; this.Close(); };
        this.Controls.Add(okButton);

        // Még egy Cancel gomb
        cancelButton = new Button();
        cancelButton.Text = "Cancel";
        cancelButton.Location = new System.Drawing.Point(150, 80);
        cancelButton.DialogResult = DialogResult.Cancel;
        cancelButton.Click += (sender, e) => { this.Close(); };
        this.Controls.Add(cancelButton);

        // Form beállítások
        this.AcceptButton = okButton;
        this.CancelButton = cancelButton;
    }
}
