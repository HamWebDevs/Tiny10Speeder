using Microsoft.Win32;
using System.Text.Json;

namespace Tiny10Speeder;

internal sealed class StartupManagerForm : Form
{
    private readonly DataGridView activeGrid = new();
    private readonly DataGridView disabledGrid = new();
    private readonly string backupPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Tiny10Speeder", "startup-backup.json");
    private readonly string startupFolder = Environment.GetFolderPath(
        Environment.SpecialFolder.Startup);
    private List<StartupBackup> backups = new();

    public StartupManagerForm()
    {
        Text = "Tiny10Speeder | Startup manager";
        Width = 1050;
        Height = 650;
        MinimumSize = new Size(800, 500);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(23, 26, 32);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);
        LoadBackups();

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        Controls.Add(root);

        var heading = new Label
        {
            Text = "USER STARTUP ITEMS  |  changes are reversible",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(95, 225, 155),
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };
        root.Controls.Add(heading, 0, 0);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var activeTab = new TabPage("Enabled items") { BackColor = Color.FromArgb(29, 33, 40), ForeColor = Color.White };
        var disabledTab = new TabPage("Disabled by Tiny10Speeder") { BackColor = Color.FromArgb(29, 33, 40), ForeColor = Color.White };
        ConfigureGrid(activeGrid);
        ConfigureGrid(disabledGrid);
        activeTab.Controls.Add(activeGrid);
        disabledTab.Controls.Add(disabledGrid);
        tabs.TabPages.Add(activeTab);
        tabs.TabPages.Add(disabledTab);
        root.Controls.Add(tabs, 0, 1);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        var disable = MakeButton("Disable selected item", Color.FromArgb(125, 85, 45), DisableSelected);
        var restore = MakeButton("Restore selected item", Color.FromArgb(30, 115, 75), RestoreSelected);
        var refresh = MakeButton("Refresh list", Color.FromArgb(55, 85, 115), RefreshLists);
        buttons.Controls.Add(disable);
        buttons.Controls.Add(restore);
        buttons.Controls.Add(refresh);
        root.Controls.Add(buttons, 0, 2);

        RefreshLists();
    }

    private static void ConfigureGrid(DataGridView grid)
    {
        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.RowHeadersVisible = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = Color.FromArgb(29, 33, 40);
        grid.BorderStyle = BorderStyle.None;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(48, 55, 65);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.DefaultCellStyle.BackColor = Color.FromArgb(29, 33, 40);
        grid.DefaultCellStyle.ForeColor = Color.White;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(55, 85, 75);
        grid.DefaultCellStyle.SelectionForeColor = Color.White;
        grid.Columns.Add("name", "Name");
        grid.Columns.Add("source", "Location");
        grid.Columns.Add("command", "Command / path");
    }

    private Button MakeButton(string text, Color color, Action action)
    {
        var button = new Button
        {
            Text = text, Width = 210, Height = 38, BackColor = color,
            ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
            Margin = new Padding(3, 5, 8, 5), Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += (_, _) =>
        {
            try { action(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Startup manager", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        };
        return button;
    }

    private void LoadBackups()
    {
        try
        {
            if (File.Exists(backupPath))
                backups = JsonSerializer.Deserialize<List<StartupBackup>>(File.ReadAllText(backupPath)) ?? new();
        }
        catch { backups = new(); }
    }

    private void SaveBackups()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(backupPath)!);
        string temp = backupPath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(backups, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, backupPath, true);
    }

    private void RefreshLists()
    {
        LoadBackups();
        activeGrid.Rows.Clear();
        disabledGrid.Rows.Clear();

        AddRegistryItems(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Run", "HKCU Run");
        AddRegistryItems(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\RunOnce", "HKCU RunOnce");

        if (Directory.Exists(startupFolder))
        {
            foreach (string file in Directory.EnumerateFiles(startupFolder))
            {
                if (Path.GetExtension(file).Equals(".lnk", StringComparison.OrdinalIgnoreCase) ||
                    Path.GetExtension(file).Equals(".url", StringComparison.OrdinalIgnoreCase))
                    activeGrid.Rows.Add(Path.GetFileNameWithoutExtension(file), "User Startup folder", file);
            }
        }

        foreach (StartupBackup item in backups)
            disabledGrid.Rows.Add(item.Name, item.Source, item.Command);
    }

    private void AddRegistryItems(RegistryKey root, string path, string source)
    {
        using RegistryKey? key = root.OpenSubKey(path, false);
        if (key is null) return;
        foreach (string name in key.GetValueNames())
        {
            object? value = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (value is string command)
                activeGrid.Rows.Add(name, source, command);
        }
    }

    private void DisableSelected()
    {
        if (activeGrid.SelectedRows.Count == 0) return;
        DataGridViewRow row = activeGrid.SelectedRows[0];
        string name = Convert.ToString(row.Cells["name"].Value) ?? "";
        string source = Convert.ToString(row.Cells["source"].Value) ?? "";
        string command = Convert.ToString(row.Cells["command"].Value) ?? "";
        if (string.IsNullOrWhiteSpace(name)) return;

        var confirm = MessageBox.Show(
            $"Disable '{name}' from {source}? The original command or shortcut will be backed up and can be restored here.",
            "Confirm startup change", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;

        if (source == "User Startup folder")
        {
            string disabledDir = Path.Combine(Path.GetDirectoryName(backupPath)!, "DisabledStartup");
            Directory.CreateDirectory(disabledDir);
            string backupFile = Path.Combine(disabledDir, Guid.NewGuid().ToString("N") + Path.GetExtension(command));
            var item = new StartupBackup { Name = name, Source = source, Command = command, BackupFile = backupFile };
            backups.Add(item);
            SaveBackups();
            try
            {
                File.Move(command, backupFile);
            }
            catch
            {
                backups.Remove(item);
                SaveBackups();
                throw;
            }
        }
        else
        {
            string registryPath = source == "HKCU RunOnce"
                ? @"Software\Microsoft\Windows\CurrentVersion\RunOnce"
                : @"Software\Microsoft\Windows\CurrentVersion\Run";
            using RegistryKey readKey = Registry.CurrentUser.OpenSubKey(registryPath, false)
                ?? throw new InvalidOperationException("Could not read the current-user startup key.");
            RegistryValueKind originalKind = readKey.GetValueKind(name);
            var item = new StartupBackup
            {
                Name = name, Source = source, Command = command,
                RegistryPath = registryPath, RegistryKind = originalKind.ToString()
            };
            backups.Add(item);
            SaveBackups();
            try
            {
                using RegistryKey key = Registry.CurrentUser.OpenSubKey(registryPath, true)
                    ?? throw new InvalidOperationException("Could not open the current-user startup key for writing.");
                key.DeleteValue(name, false);
            }
            catch
            {
                backups.Remove(item);
                SaveBackups();
                throw;
            }
        }

        RefreshLists();
    }

    private void RestoreSelected()
    {
        if (disabledGrid.SelectedRows.Count == 0) return;
        int index = disabledGrid.SelectedRows[0].Index;
        if (index < 0 || index >= backups.Count) return;
        StartupBackup item = backups[index];

        if (item.BackupFile is not null)
        {
            if (!File.Exists(item.BackupFile))
                throw new FileNotFoundException("The backed-up startup shortcut could not be found.", item.BackupFile);
            Directory.CreateDirectory(startupFolder);
            string destination = Path.Combine(startupFolder, Path.GetFileName(item.Command));
            if (File.Exists(destination))
                throw new IOException("A startup item with that filename already exists. Rename or move it before restoring.");
            File.Move(item.BackupFile, destination);
        }
        else if (item.RegistryPath is not null)
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(item.RegistryPath)
                ?? throw new InvalidOperationException("Could not open the current-user startup key.");
            if (key.GetValue(item.Name) is not null)
                throw new IOException("A startup value with that name already exists. It was not overwritten.");
            RegistryValueKind kind = Enum.TryParse(item.RegistryKind, out RegistryValueKind parsed)
                ? parsed : RegistryValueKind.String;
            key.SetValue(item.Name, item.Command, kind);
        }

        backups.RemoveAt(index);
        SaveBackups();
        RefreshLists();
    }

    private sealed class StartupBackup
    {
        public string Name { get; set; } = "";
        public string Source { get; set; } = "";
        public string Command { get; set; } = "";
        public string? RegistryPath { get; set; }
        public string? RegistryKind { get; set; }
        public string? BackupFile { get; set; }
    }
}
