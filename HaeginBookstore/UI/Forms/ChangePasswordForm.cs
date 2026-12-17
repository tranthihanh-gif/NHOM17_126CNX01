using HaeginBookstore.Models;
using HaeginBookstore.Services;

namespace HaeginBookstore.UI.Forms;

public class ChangePasswordForm : Form
{
    private readonly ServiceContainer _services;
    private readonly User _currentUser;
    private readonly TextBox _txtOld;
    private readonly TextBox _txtNew;
    private readonly TextBox _txtConfirm;

    public ChangePasswordForm(ServiceContainer services, User currentUser)
    {
        _services = services;
        _currentUser = currentUser;

        Text = "Đổi mật khẩu - HAEGIN BOOKSTORE";
        Size = new Size(430, 335);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.PageBg;
        Font = Theme.FontBase;
        Padding = new Padding(18);

        var card = Theme.CreateCardPanel(new Padding(20));
        card.Dock = DockStyle.Fill;

        var lblHeader = Theme.CreateSectionHeader("Cập nhật mật khẩu tài khoản");
        lblHeader.Dock = DockStyle.Top;
        lblHeader.Height = 32;

        var stack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        _txtOld = Theme.CreateTextBox("Nhập mật khẩu hiện tại", 336);
        _txtOld.UseSystemPasswordChar = true;

        _txtNew = Theme.CreateTextBox("Nhập mật khẩu mới (tối thiểu 4 ký tự)", 336);
        _txtNew.UseSystemPasswordChar = true;

        _txtConfirm = Theme.CreateTextBox("Nhập lại mật khẩu mới", 336);
        _txtConfirm.UseSystemPasswordChar = true;

        var actions = new FlowLayoutPanel { Width = 336, Height = 46, FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0, 14, 0, 0) };
        var btnSave = Theme.CreateButton("Lưu mật khẩu", Theme.Accent, 138, 36, Theme.Icons.Check);
        btnSave.Click += (_, _) => SavePassword();
        var btnCancel = Theme.CreateOutlineButton("Hủy", 84, 36);
        btnCancel.Click += (_, _) => Close();
        actions.Controls.AddRange(new Control[] { btnSave, btnCancel });

        stack.Controls.AddRange(new Control[]
        {
            Theme.CreateFieldLabel("Mật khẩu hiện tại"), _txtOld,
            Theme.CreateFieldLabel("Mật khẩu mới"), _txtNew,
            Theme.CreateFieldLabel("Xác nhận mật khẩu mới"), _txtConfirm,
            actions
        });

        card.Controls.Add(stack);
        card.Controls.Add(lblHeader);
        Controls.Add(card);
        AcceptButton = btnSave;
    }

    private void SavePassword()
    {
        if (_txtNew.Text != _txtConfirm.Text)
        {
            Theme.ShowWarning("Mật khẩu mới và xác nhận mật khẩu không khớp.");
            return;
        }

        try
        {
            _services.Users.ChangePassword(_currentUser.Id, _txtOld.Text, _txtNew.Text);
            Theme.ShowInfo("Đổi mật khẩu thành công!");
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Theme.ShowError(ex.Message);
        }
    }
}
