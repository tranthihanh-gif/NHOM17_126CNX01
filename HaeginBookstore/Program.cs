using HaeginBookstore.Services;
using HaeginBookstore.UI;
using HaeginBookstore.UI.Forms;

namespace HaeginBookstore;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            XmlRepositoryBase.RecoveryLogs.Clear();
            var services = new ServiceContainer();
            SampleDataSeeder.EnsureSampleData(services);

            if (XmlRepositoryBase.RecoveryLogs.Count > 0)
            {
                Theme.ShowWarning(
                    "Phát hiện tệp XML lỗi cú pháp khi khởi động. Hệ thống đã tự động sao lưu bản lỗi và tái tạo cấu trúc hợp lệ:\n\n• " +
                    string.Join("\n• ", XmlRepositoryBase.RecoveryLogs),
                    "Tự động phục hồi dữ liệu XML");
            }

            while (true)
            {
                using var loginForm = new LoginForm(services);
                if (loginForm.ShowDialog() != DialogResult.OK || loginForm.AuthenticatedUser == null)
                {
                    break;
                }

                using var mainForm = new MainForm(services, loginForm.AuthenticatedUser);
                Application.Run(mainForm);

                if (!mainForm.RequestedLogout)
                {
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            Theme.ShowError($"Đã xảy ra lỗi khởi động hệ thống:\n{ex.Message}", "Lỗi hệ thống HAEGIN");
        }
    }
}
