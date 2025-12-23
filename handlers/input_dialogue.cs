using System.Windows;
using System.Windows.Controls;

namespace TaskManager.handlers
{
    public class InputDialog : Window
    {
        private TextBox _tb;
        public string? Value => _tb.Text;

        public InputDialog(string prompt)
        {
            Title = prompt;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            SizeToContent = SizeToContent.WidthAndHeight;
            ResizeMode = ResizeMode.NoResize;
            Owner = Application.Current?.MainWindow;

            var panel = new StackPanel { Margin = new Thickness(10) };

            panel.Children.Add(new TextBlock { Text = prompt, Margin = new Thickness(0, 0, 0, 6) });

            _tb = new TextBox { Width = 240 };
            panel.Children.Add(_tb);

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
            var ok = new Button { Content = "OK", Width = 70, IsDefault = true, Margin = new Thickness(0, 0, 6, 0) };
            var cancel = new Button { Content = "Cancel", Width = 70, IsCancel = true };

            ok.Click += (s, e) => { DialogResult = true; Close(); };
            cancel.Click += (s, e) => { DialogResult = false; Close(); };

            buttons.Children.Add(ok);
            buttons.Children.Add(cancel);
            panel.Children.Add(buttons);

            Content = panel;
        }
    }
}
