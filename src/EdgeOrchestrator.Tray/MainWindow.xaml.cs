using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.IO.Pipes;
using System.Text;

namespace EdgeOrchestrator.Tray;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        AddActivity("Monitoring is running. Safe actions will appear here.");
    }

    private void ChatButton_Click(object sender, RoutedEventArgs e)
    {
        var question = ChatInput.Text.Trim();
        if (question.Length == 0)
            return;
        AddActivity($"You: {question}");
        AddActivity("The local manager is not loaded yet. The chat channel is reserved for the on-demand llama.cpp server.");
        ChatInput.Clear();
    }

    private void AddActivity(string text)
    {
        ActivityFeed.Children.Add(new TextBlock
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 4)
        });
    }
}