using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

[assembly: AssemblyTitle("Analisador de armazenamento")]
[assembly: AssemblyProduct("Analisador de armazenamento")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]

public sealed class App
{
    // Moldura, interior e texto de cada cor do mapa.
    static readonly Brush[][] Palette =
    {
        Colors("#9FC6EC", "#CFE3F7", "#08294A"),
        Colors("#F2C766", "#FBE3AD", "#3D2800"),
        Colors("#9BD3B1", "#CDEBD9", "#0B301D"),
        Colors("#EDAF9B", "#F9DCD2", "#4A1B0C"),
        Colors("#BDB5EC", "#E2DEFA", "#26215C"),
        Colors("#EBA9C2", "#F9DAE5", "#4B1528"),
    };

    readonly Window window;
    readonly Button selectButton, scanButton, upButton;
    readonly TextBlock pathText, totalText, diskText, statusText, warningText, mapPathText, mapMessage, scanText;
    readonly StackPanel summary, scanPanel;
    readonly ProgressBar scanBar;
    readonly TreeView tree;
    readonly Canvas map;
    readonly DispatcherTimer progress = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };

    string path;
    Node mapFolder;
    Scanner scanner;
    CancellationTokenSource running; // null quando não há análise em andamento

    [STAThread]
    static void Main(string[] args)
    {
        new Application().Run(new App(args).window);
    }

    App(string[] args)
    {
        using (Stream xaml = Assembly.GetExecutingAssembly().GetManifestResourceStream("MainWindow.xaml"))
            window = (Window)XamlReader.Load(xaml);
        selectButton = Find<Button>("SelectButton");
        scanButton = Find<Button>("ScanButton");
        upButton = Find<Button>("UpButton");
        pathText = Find<TextBlock>("PathText");
        totalText = Find<TextBlock>("TotalText");
        diskText = Find<TextBlock>("DiskText");
        statusText = Find<TextBlock>("StatusText");
        warningText = Find<TextBlock>("WarningText");
        mapPathText = Find<TextBlock>("MapPathText");
        mapMessage = Find<TextBlock>("MapMessage");
        scanText = Find<TextBlock>("ScanText");
        scanBar = Find<ProgressBar>("ScanBar");
        summary = Find<StackPanel>("Summary");
        scanPanel = Find<StackPanel>("ScanPanel");
        tree = Find<TreeView>("Tree");
        map = Find<Canvas>("Map");

        selectButton.Click += delegate
        {
            string chosen = FolderPicker.Show(window);
            if (chosen != null) Scan(chosen);
        };
        scanButton.Click += delegate { if (running != null) running.Cancel(); else Scan(path); };
        upButton.Click += delegate { OpenInMap(mapFolder.Parent); };
        map.SizeChanged += delegate { DrawMap(); };
        tree.ContextMenuOpening += OpenFolderMenu;
        progress.Tick += delegate { ShowProgress(); };
        if (args.Length > 0 && Directory.Exists(args[0]))
            window.Loaded += delegate { Scan(Path.GetFullPath(args[0])); };
    }

    T Find<T>(string name) { return (T)window.FindName(name); }

    async void Scan(string folder)
    {
        string previousPath = path;
        path = folder;
        pathText.Text = folder;
        pathText.ToolTip = folder;
        warningText.Text = "";
        selectButton.IsEnabled = false;
        scanButton.Content = "Cancelar";
        scanButton.Visibility = Visibility.Visible;
        scanner = new Scanner();
        running = new CancellationTokenSource();
        scanBar.Value = 0;
        summary.Visibility = Visibility.Collapsed;
        scanPanel.Visibility = Visibility.Visible;
        ShowProgress();
        progress.Start();
        try
        {
            CancellationToken token = running.Token;
            Node root = await Task.Run(() => scanner.Run(folder, token));
            root.Expanded = true;
            tree.ItemsSource = new[] { root };
            totalText.Text = root.SizeText;
            ShowDiskUsage(root);
            statusText.Text = "Escaneamento concluído, " + Count(scanner.Items, "item", "itens");
            if (root.Note != null)
                warningText.Text = "Não foi possível abrir esta pasta";
            else if (scanner.Unreadable > 0)
                warningText.Text = Count(scanner.Unreadable, "pasta", "pastas") + " sem acesso, total incompleto";
            OpenInMap(root);
        }
        catch (OperationCanceledException)
        {
            // O resultado na tela continua sendo o da análise anterior.
            statusText.Text = "Escaneamento cancelado";
            if (tree.ItemsSource != null) pathText.Text = path = previousPath;
            pathText.ToolTip = path;
        }
        finally
        {
            progress.Stop();
            scanPanel.Visibility = Visibility.Collapsed;
            summary.Visibility = Visibility.Visible;
            running.Dispose();
            running = null;
            selectButton.IsEnabled = true;
            scanButton.Content = "Escanear de novo";
        }
    }

    // O Windows só informa o espaço em uso do disco inteiro, não de uma pasta.
    void ShowDiskUsage(Node root)
    {
        diskText.Visibility = Visibility.Collapsed;
        if (root.Note != null || root.Name.Length != 3 || !root.Name.EndsWith(":\\")) return;
        try
        {
            var drive = new DriveInfo(root.Name);
            diskText.Text = Node.DiskUsageText(root.Size, drive.TotalSize - drive.TotalFreeSpace);
            diskText.Visibility = Visibility.Visible;
        }
        catch (IOException) { } // disco removido depois da análise
        catch (UnauthorizedAccessException) { }
    }

    void ShowProgress()
    {
        // A estimativa pode recuar; a barra, não.
        scanBar.Value = Math.Max(scanBar.Value, scanner.Progress * 100);
        scanText.Text = "Escaneando… " + Math.Floor(scanBar.Value).ToString("0") + "%";
        statusText.Text = Count(scanner.Items, "item", "itens") + ", " + Node.Format(scanner.Bytes);
    }

    void OpenFolderMenu(object sender, ContextMenuEventArgs e)
    {
        e.Handled = true;
        var source = e.OriginalSource as DependencyObject;
        while (source != null && !(source is TreeViewItem)) source = VisualTreeHelper.GetParent(source);
        var row = source as TreeViewItem;
        var node = row == null ? null : row.DataContext as Node;
        if (node == null || !node.IsFolder) return;

        row.IsSelected = true;
        var open = new MenuItem { Header = "Abrir pasta" };
        open.Click += delegate { OpenFolder(node.FullPath); };
        var scan = new MenuItem { Header = "Escanear só esta pasta", IsEnabled = running == null };
        scan.Click += delegate { if (running == null) Scan(node.FullPath); };
        var menu = new ContextMenu { PlacementTarget = row };
        menu.Items.Add(open);
        menu.Items.Add(scan);
        if (e.CursorLeft < 0) // aberto pelo teclado
        {
            menu.Placement = PlacementMode.Relative;
            menu.HorizontalOffset = 46;
            menu.VerticalOffset = 34;
        }
        menu.IsOpen = true;
    }

    void OpenFolder(string folder)
    {
        try
        {
            // A barra no fim garante que o Windows abra a pasta, e nunca um programa com o mesmo nome.
            Process.Start(folder.TrimEnd('\\') + "\\");
        }
        catch (Win32Exception error)
        {
            MessageBox.Show(window, "Não foi possível abrir a pasta:\n" + folder + "\n\n" + error.Message, window.Title,
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (FileNotFoundException)
        {
            MessageBox.Show(window, "Esta pasta não existe mais:\n" + folder, window.Title,
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    static string Count(long n, string one, string many)
    {
        return n.ToString("N0", Node.Culture) + " " + (n == 1 ? one : many);
    }

    void OpenInMap(Node folder)
    {
        mapFolder = folder;
        upButton.IsEnabled = folder.Parent != null;
        mapPathText.Text = folder.FullPath + "  (" + folder.SizeText + ")";
        mapPathText.ToolTip = folder.FullPath;
        DrawMap();
    }

    void DrawMap()
    {
        map.Children.Clear();
        if (mapFolder == null || map.ActualWidth == 0 || map.ActualHeight == 0) return;

        int color = 0;
        foreach (var block in Treemap.Folders(mapFolder, new Rect(0, 0, map.ActualWidth, map.ActualHeight)))
        {
            Brush[] colors = Palette[color++ % Palette.Length];
            Rect frame = Rect.Inflate(block.Value, -2, -2);
            if (!AddBlock(block.Key, frame, colors[0], colors[2], true)) continue;
            if (frame.Width < 50 || frame.Height < 60) continue;
            var inside = new Rect(frame.X + 4, frame.Y + 28, frame.Width - 8, frame.Height - 32);
            foreach (var sub in Treemap.Folders(block.Key, inside))
                AddBlock(sub.Key, Rect.Inflate(sub.Value, -1, -1), colors[1], colors[2], false);
        }
        mapMessage.Visibility = color == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    bool AddBlock(Node node, Rect rect, Brush background, Brush foreground, bool oneLine)
    {
        // Blocos minúsculos seriam só ruído e deixariam o mapa lento.
        if (rect.Width < 6 || rect.Height < 6) return false;

        var button = new Button
        {
            Width = rect.Width,
            Height = rect.Height,
            Background = background,
            Foreground = foreground,
            ToolTip = node.Label + "\n" + node.SizeText + " (" + node.PercentText + " da pasta acima)",
            Style = (Style)window.FindResource("MapBlock")
        };
        AutomationProperties.SetName(button, node.ToString());
        if (rect.Width >= 50 && rect.Height >= (oneLine ? 24 : 42))
            button.Content = new TextBlock
            {
                Text = node.Label + (oneLine ? "  " : "\n") + node.SizeText,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
        button.Click += delegate
        {
            // Pasta sem subpastas não tem mapa próprio: abre a que a contém.
            Node target = node.Children.Exists(c => c.IsFolder && c.Size > 0) ? node : node.Parent;
            if (target != mapFolder) OpenInMap(target);
        };
        Canvas.SetLeft(button, rect.X);
        Canvas.SetTop(button, rect.Y);
        map.Children.Add(button);
        return true;
    }

    static Brush[] Colors(params string[] hex)
    {
        return Array.ConvertAll(hex, h => (Brush)new BrushConverter().ConvertFromInvariantString(h));
    }
}
