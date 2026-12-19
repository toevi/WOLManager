using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows.Forms;
using System.Text.Json;
using System.IO;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading;

namespace WOLManager
{
    public partial class Form1 : Form
    {
        private List<Computer> computers = new();
        private BindingSource bindingSource = new();
        // Config stored in user profile (%APPDATA%), not in the working directory or Program Files
        private static readonly string CONFIG_FILE = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WOLManager", "computers.json");
        // Legacy path in %APPDATA% (before rename WOLMenager->WOLManager) — migrated once on first run
        private static readonly string LEGACY_APPDATA_CONFIG = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WOLMenager", "computers.json");
        // Oldest legacy path (working directory) — also migrated once
        private const string LEGACY_CONFIG_FILE = "computers.json";
        private System.Windows.Forms.Timer statusTimer;

        public Form1()
        {
            InitializeComponent();
            LoadComputers();
            InitializeComputersList();
            dgvComputers.DataSource = bindingSource;
            dgvComputers.AutoGenerateColumns = true;
            ConfigureDataGridView();

            // Power
            btnWake.Click     += BtnWake_Click;
            btnRestart.Click  += BtnRestart_Click;
            btnShutdown.Click += BtnShutdown_Click;
            // Remote Access
            btnRDP.Click           += BtnRDP_Click;
            btnSSH.Click           += BtnSSH_Click;
            btnNetworkShare.Click  += BtnNetworkShare_Click;
            btnInfo.Click          += BtnInfo_Click;
            // Computers
            btnAdd.Click     += BtnAdd_Click;
            btnAddAuto.Click += BtnAddAuto_Click;
            btnEdit.Click    += BtnEdit_Click;
            btnRemove.Click  += BtnRemove_Click;
            // Misc
            btnHelp.Click    += BtnHelp_Click;
            btnAbout.Click   += (s, e) => { using var about = new AboutForm(Icon); about.ShowDialog(this); };
            btnSetName.Click += StatusTimer_Tick;

            dgvComputers.CellDoubleClick += DgvComputers_CellDoubleClick;

            // System tray
            notifyIcon1.Icon = this.Icon;
            menuItemOpen.Font = new System.Drawing.Font(menuItemOpen.Font, System.Drawing.FontStyle.Bold);
            menuItemOpen.Click += (s, e) => RestoreFromTray();
            menuItemExit.Click += (s, e) => { notifyIcon1.Visible = false; Application.Exit(); };
            notifyIcon1.DoubleClick += (s, e) => RestoreFromTray();
            this.Resize += Form1_Resize;

            // Timer auto-refresh
            statusTimer = new System.Windows.Forms.Timer();
            statusTimer.Interval = 10000;
            statusTimer.Tick += StatusTimer_Tick;
            statusTimer.Start();

            FormClosed += (s, e) =>
            {
                statusTimer.Stop();
                statusTimer.Dispose();
                notifyIcon1.Visible = false;
            };

            Task.Run(async () => await CheckAllComputersStatus());
            UpdateStatusBar("Ready - Double-click on computer to wake up, or use buttons on the right");
        }

        private bool _trayHintShown;

        private void Form1_Resize(object? sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized)
            {
                Hide();
                notifyIcon1.Visible = true;
                // Explain the tray once per session, not on every minimize
                if (!_trayHintShown)
                {
                    _trayHintShown = true;
                    notifyIcon1.ShowBalloonTip(2000, "WOL Manager", "Minimized to tray — double-click to restore", ToolTipIcon.Info);
                }
            }
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            notifyIcon1.Visible = false;
        }

        // 0 = idle, 1 = running. Prevents concurrent status-check runs
        // (timer + startup + Refresh button) that caused status flickering in the grid.
        private int _statusChecking;

        private async Task CheckAllComputersStatus()
        {
            // Skip if a previous check is still in progress
            if (Interlocked.CompareExchange(ref _statusChecking, 1, 0) != 0)
                return;

            try
            {
                if (!AnyWakeWatch())
                    UpdateStatusBar("Checking computers status...");

                // Snapshot the list — it may change while the check is running
                var snapshot = computers.ToList();

                var tasks = snapshot.Select(async computer =>
                {
                    bool online = await IsComputerOnline(computer);
                    // A wake watch owns this computer's status: an older offline result from this
                    // check must not overwrite the "online" the watch may have set meanwhile
                    if (!IsWakeWatched(computer))
                        computer.IsOnline = online;
                    return computer;
                });

                await Task.WhenAll(tasks);

                // Refresh the grid on the UI thread
                if (InvokeRequired)
                {
                    Invoke(new Action(() => bindingSource.ResetBindings(false)));
                }
                else
                {
                    bindingSource.ResetBindings(false);
                }

                // Status summary
                var onlineCount = snapshot.Count(c => c.IsOnline);
                var totalCount = snapshot.Count;
                // Do not overwrite the "waiting for ... to come online" progress of a wake
                if (!AnyWakeWatch())
                    UpdateStatusBar($"Status updated: {onlineCount}/{totalCount} computers online");
            }
            finally
            {
                Interlocked.Exchange(ref _statusChecking, 0);
            }
        }

        private void ConfigureDataGridView()
        {
            dgvComputers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvComputers.AllowUserToResizeColumns = true;

            var toolTip = new ToolTip();
            toolTip.SetToolTip(dgvComputers, "Double-click on any computer to wake it up, or use the buttons on the right.");

            if (dgvComputers.Columns.Count > 0)
            {
                foreach (DataGridViewColumn column in dgvComputers.Columns)
                {
                    switch (column.Name)
                    {
                        case "Name":        column.FillWeight = 20; break;
                        case "IP":          column.FillWeight = 16; break;
                        case "MacAddress":  column.FillWeight = 20; column.HeaderText = "MAC"; break;
                        case "Broadcast":   column.FillWeight = 14; break;
                        case "Port":        column.FillWeight = 6;  break;
                        case "PingType":    column.FillWeight = 7;  column.HeaderText = "Ping"; break;
                        case "Notes":       column.FillWeight = 22; break;
                        case "IsOnline":    column.FillWeight = 9;  column.HeaderText = "Status"; break;
                        default:            column.FillWeight = 6;  break;
                    }
                }
            }
        }

        private void InitializeComputersList()
        {
            bindingSource.DataSource = computers;
            // Configure columns after data source is bound
            if (computers.Count > 0)
            {
                ConfigureDataGridView();
            }
        }

        private void LoadComputers()
        {
            var path = CONFIG_FILE;
            // One-time migration: old %APPDATA%\WOLMenager folder first, then the working directory
            if (!File.Exists(path) && File.Exists(LEGACY_APPDATA_CONFIG))
            {
                path = LEGACY_APPDATA_CONFIG;
            }
            else if (!File.Exists(path) && File.Exists(LEGACY_CONFIG_FILE))
            {
                path = LEGACY_CONFIG_FILE;
            }

            if (!File.Exists(path)) return;

            try
            {
                var json = File.ReadAllText(path);
                // A JSON "null" root is as unusable as a broken file - do not let it pass as an empty list
                computers = JsonSerializer.Deserialize<List<Computer>>(json)
                    ?? throw new JsonException("The file holds no computer list (null).");

                // Write the migrated list to the current location right away
                if (path != CONFIG_FILE) SaveComputers();
            }
            catch (Exception ex)
            {
                // An unreadable file used to be replaced silently by an empty list on the next save,
                // losing every computer. Keep a copy aside and tell the user.
                computers = new List<Computer>();
                string backup = path + $".broken-{DateTime.Now:yyyyMMdd-HHmmss}";
                string note;
                try
                {
                    File.Copy(path, backup, overwrite: false);
                    note = $"Copy kept as: {backup}";
                }
                catch (Exception copyEx)
                {
                    // Without a copy, saving would destroy the only version of the list: refuse to save
                    _saveBlocked = true;
                    note = $"A copy could not be made ({copyEx.Message}).\n" +
                           "Changes will NOT be saved until the file is fixed or moved away and WOL Manager is restarted.";
                }
                MessageBox.Show(
                    $"The computer list could not be read and was not loaded:\n{ex.Message}\n\n" +
                    $"File: {path}\n{note}",
                    "WOL Manager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Set when an unreadable list could not be backed up; saving would overwrite it.
        private bool _saveBlocked;

        private void SaveComputers()
        {
            if (_saveBlocked)
            {
                UpdateStatusBar("Not saved: the unreadable computer list could not be backed up (see the message at start)");
                return;
            }
            try
            {
                var dir = Path.GetDirectoryName(CONFIG_FILE);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                var json = JsonSerializer.Serialize(computers, new JsonSerializerOptions { WriteIndented = true });
                // Write to a temp file first so a crash or full disk never leaves a half-written list
                // Unique name, so two instances saving at once never share a temp file
                var tmp = CONFIG_FILE + "." + Path.GetRandomFileName() + ".tmp";
                File.WriteAllText(tmp, json);
                File.Move(tmp, CONFIG_FILE, overwrite: true);
            }
            catch (Exception ex)
            {
                // Do not swallow the error silently — user would lose data without knowing
                MessageBox.Show($"Failed to save configuration:\n{ex.Message}", "Save error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Wake-on-LAN: sends the magic packet through EVERY active IPv4 interface separately,
        // targeting both limited broadcast (255.255.255.255) and the configured directed broadcast.
        // This ensures the packet leaves via the real LAN NIC, not a virtual one (Hyper-V/VPN),
        // and does not rely on the network hardware flooding directed broadcasts.
        // Returns false (after showing the error) when no packet could be sent.
        private bool WakeOnLan(Computer computer)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(computer.MacAddress))
                    throw new ArgumentException("No MAC address set - cannot send the magic packet.");

                var mac = computer.MacAddress.Replace(":", "").Replace("-", "").Replace(" ", "");
                if (mac.Length != 12 || !mac.All(Uri.IsHexDigit))
                    throw new ArgumentException($"Invalid MAC address: {computer.MacAddress}");

                byte[] macBytes = new byte[6];
                for (int i = 0; i < 6; i++)
                {
                    macBytes[i] = Convert.ToByte(mac.Substring(i * 2, 2), 16);
                }

                // Magic packet: 6x 0xFF + 16x MAC address = 102 bytes
                byte[] packet = new byte[102];
                for (int i = 0; i < 6; i++)
                    packet[i] = 0xFF;
                for (int i = 1; i <= 16; i++)
                    Buffer.BlockCopy(macBytes, 0, packet, i * 6, 6);

                int port = computer.Port > 0 ? computer.Port : 9;

                // Targets: always limited broadcast, plus the configured directed broadcast
                var targets = new List<IPEndPoint> { new IPEndPoint(IPAddress.Broadcast, port) };
                if (!string.IsNullOrWhiteSpace(computer.Broadcast)
                    && IPAddress.TryParse(computer.Broadcast, out var dir)
                    && !dir.Equals(IPAddress.Broadcast))
                {
                    targets.Add(new IPEndPoint(dir, port));
                }

                bool sentAny = false;
                foreach (var localIp in GetActiveIPv4Addresses())
                {
                    try
                    {
                        // Bind to a specific NIC so the packet exits through that interface
                        using var client = new UdpClient(new IPEndPoint(localIp, 0)) { EnableBroadcast = true };
                        foreach (var ep in targets)
                        {
                            try
                            {
                                client.Send(packet, packet.Length, ep);
                                sentAny = true;   // one packet out is a success
                            }
                            catch { /* try the next target */ }
                        }
                    }
                    catch { /* try the next adapter */ }
                }

                // Fallback if binding to any specific NIC failed
                if (!sentAny)
                {
                    using var client = new UdpClient { EnableBroadcast = true };
                    Exception? last = null;
                    foreach (var ep in targets)
                    {
                        try { client.Send(packet, packet.Length, ep); sentAny = true; }
                        catch (Exception ex) { last = ex; }
                    }
                    if (!sentAny) throw last ?? new InvalidOperationException("No network adapter could send the packet.");
                }
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Cannot send the Wake-on-LAN packet to {computer.Name}:\n{ex.Message}",
                    "Wake-on-LAN", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Active IPv4 addresses of all adapters (no loopback, no APIPA 169.254.x.x)
        private static IEnumerable<IPAddress> GetActiveIPv4Addresses()
        {
            var list = new List<IPAddress>();
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily == AddressFamily.InterNetwork
                            && !ua.Address.ToString().StartsWith("169.254"))
                        {
                            list.Add(ua.Address);
                        }
                    }
                }
            }
            catch { }
            return list;
        }

        private async Task<bool> IsComputerOnline(Computer computer)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(computer.IP)) return false;

                if (string.Equals(computer.PingType, "ICMP", StringComparison.OrdinalIgnoreCase))
                {
                    // Retry up to 2 times — a single dropped ICMP packet should not
                    // flip the host to "offline" (this was causing status flickering)
                    using Ping ping = new();
                    for (int attempt = 0; attempt < 2; attempt++)
                    {
                        try
                        {
                            var reply = await ping.SendPingAsync(computer.IP, 1500);
                            if (reply.Status == IPStatus.Success) return true;
                        }
                        catch { /* retry */ }
                    }
                    return false;
                }
                else if (string.Equals(computer.PingType, "TCP", StringComparison.OrdinalIgnoreCase))
                {
                    var (host, port) = ParseHostPort(computer.IP, 3389); // default to RDP port
                    return await IsTcpOpen(host, port, 1500);
                }
            }
            catch { }
            
            return false;
        }

        private (string host, int port) ParseHostPort(string hostPort, int defaultPort)
        {
            if (string.IsNullOrWhiteSpace(hostPort)) return ("", defaultPort);

            var lastColon = hostPort.LastIndexOf(':');
            if (lastColon > 0 && lastColon < hostPort.Length - 1)
            {
                var host = hostPort.Substring(0, lastColon);
                var portPart = hostPort.Substring(lastColon + 1);
                if (int.TryParse(portPart, out var port) && port > 0 && port <= 65535)
                {
                    return (host, port);
                }
            }
            return (hostPort, defaultPort);
        }

        private async Task<bool> IsTcpOpen(string host, int port, int timeoutMs)
        {
            try
            {
                using var client = new System.Net.Sockets.TcpClient();
                using var cts = new CancellationTokenSource(timeoutMs);
                await client.ConnectAsync(host, port, cts.Token);
                return client.Connected;
            }
            catch
            {
                return false;
            }
        }

        private async void BtnWake_Click(object sender, EventArgs e)
        {
            if (dgvComputers.CurrentRow?.DataBoundItem is Computer computer)
            {
                await WakeUpComputer(computer);
            }
        }

        // How long to keep watching a woken computer: a cold boot often takes 30-90 s.
        private const int WakeWatchSeconds = 120;
        private const int WakeWatchStepSeconds = 5;
        // Computers currently being watched after a wake, so repeated clicks do not stack watchers.
        // Status checks read it from a worker thread, so every access takes the lock.
        private readonly HashSet<Computer> _wakeWatch = new();

        private bool AnyWakeWatch() { lock (_wakeWatch) return _wakeWatch.Count > 0; }
        private bool IsWakeWatched(Computer c) { lock (_wakeWatch) return _wakeWatch.Contains(c); }

        private async Task WakeUpComputer(Computer computer)
        {
            try
            {
                if (!WakeOnLan(computer))
                {
                    UpdateStatusBar($"Magic packet NOT sent to {computer.Name}");
                    return;
                }

                bool added;
                lock (_wakeWatch) added = _wakeWatch.Add(computer);
                if (!added)
                {
                    UpdateStatusBar($"Magic packet sent again to {computer.Name} - still waiting for it to come online");
                    return;
                }

                try
                {
                    // Used to check once after 3 s, which almost never caught a booting machine.
                    // Watch for up to 2 minutes instead and report as soon as it answers.
                    // Deadline on elapsed time, so slow probes do not stretch the 2 minutes
                    var watch = Stopwatch.StartNew();
                    while (watch.Elapsed.TotalSeconds < WakeWatchSeconds)
                    {
                        UpdateStatusBar($"Magic packet sent to {computer.Name} - waiting for it to come online ({(int)watch.Elapsed.TotalSeconds} s)");
                        await Task.Delay(WakeWatchStepSeconds * 1000);
                        if (IsDisposed || !computers.Contains(computer)) return;

                        if (await IsComputerOnline(computer))
                        {
                            computer.IsOnline = true;
                            bindingSource.ResetBindings(false);
                            UpdateStatusBar($"{computer.Name} is online");
                            // Tray balloon — useful when the app is minimized
                            if (notifyIcon1.Visible)
                            {
                                notifyIcon1.BalloonTipTitle = "WOL Manager";
                                notifyIcon1.BalloonTipText = $"{computer.Name} is now online!";
                                notifyIcon1.BalloonTipIcon = ToolTipIcon.Info;
                                notifyIcon1.ShowBalloonTip(4000);
                            }
                            return;
                        }
                    }
                    UpdateStatusBar($"{computer.Name} did not respond within {WakeWatchSeconds / 60} min - check its WOL settings (Help)");
                }
                finally
                {
                    lock (_wakeWatch) _wakeWatch.Remove(computer);
                }
            }
            catch (Exception ex)
            {
                UpdateStatusBar($"Error waking up {computer.Name}: {ex.Message}");
            }
        }

        private async void DgvComputers_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && dgvComputers.Rows[e.RowIndex].DataBoundItem is Computer computer)
            {
                await WakeUpComputer(computer);
            }
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            using var dialog = new ComputerEditForm();
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                computers.Add(dialog.Computer);
                bindingSource.ResetBindings(false);
                SaveComputers();
                UpdateStatusBar($"Computer added: {dialog.Computer.Name}");
            }
        }

        private async void BtnAddAuto_Click(object sender, EventArgs e)
        {
            try
            {
                UpdateStatusBar("Opening network scanner...");
                
                using var scannerForm = new MultipleComputerSelectForm();
                if (scannerForm.ShowDialog(this) == DialogResult.OK)
                {
                    var selectedComputers = scannerForm.SelectedComputers;
                    
                    if (selectedComputers.Count == 0)
                    {
                        UpdateStatusBar("No computers selected");
                        return;
                    }

                    // Show progress form
                    using var progressForm = new BatchAddProgressForm();
                    progressForm.Show(this);
                    
                    UpdateStatusBar($"Adding {selectedComputers.Count} computers...");
                    
                    int addedCount = 0;
                    var errors = new List<string>();
                    var skippedCount = 0;
                    
                    for (int i = 0; i < selectedComputers.Count; i++)
                    {
                        var networkComputer = selectedComputers[i];
                        
                        try
                        {
                            progressForm.UpdateProgress(i + 1, selectedComputers.Count, networkComputer.Name);

                            // Skip if already in list
                            if (computers.Any(c => c.Name.Equals(networkComputer.Name, StringComparison.OrdinalIgnoreCase) ||
                                                 (!string.IsNullOrEmpty(c.IP) && !string.IsNullOrEmpty(networkComputer.IP) && 
                                                  c.IP.Equals(networkComputer.IP, StringComparison.OrdinalIgnoreCase))))
                            {
                                skippedCount++;
                                UpdateStatusBar($"Skipping {networkComputer.Name} - already exists");
                                continue;
                            }

                            var computer = new Computer
                            {
                                Name = networkComputer.Name,
                                IP = networkComputer.IP,
                                Port = 9, // default WOL port
                                MacAddress = networkComputer.MacAddress ?? "",
                                Broadcast = networkComputer.Broadcast ?? CalculateBroadcast(networkComputer.IP),
                                PingType = "ICMP",
                                IsOnline = false
                            };

                            computers.Add(computer);
                            addedCount++;
                            
                            UpdateStatusBar($"Added {computer.Name} ({addedCount}/{selectedComputers.Count})");
                            
                            // Brief delay so the user can see progress
                            await Task.Delay(200);
                        }
                        catch (Exception ex)
                        {
                            errors.Add($"{networkComputer.Name}: {ex.Message}");
                        }
                    }

                    progressForm.SetCompleted(addedCount, selectedComputers.Count);

                    bindingSource.ResetBindings(false);
                    SaveComputers();

                    // Check status of newly added computers in the background
                    UpdateStatusBar("Checking status of new computers...");
                    _ = Task.Run(async () => await CheckAllComputersStatus());
                    
                    // Summary
                    var summary = $"✅ Successfully added: {addedCount} computers";
                    if (skippedCount > 0)
                    {
                        summary += $"\n⚠️ Skipped (already exist): {skippedCount} computers";
                    }
                    if (errors.Count > 0)
                    {
                        summary += $"\n❌ Errors: {errors.Count} computers";
                        if (errors.Count <= 3) // show only the first few errors
                        {
                            summary += "\nErrors:\n" + string.Join("\n", errors.Take(3));
                            if (errors.Count > 3)
                            {
                                summary += $"\n... and {errors.Count - 3} more errors";
                            }
                        }
                    }
                    
                    summary += $"\n\nTotal processed: {selectedComputers.Count} computers";
                    
                    MessageBox.Show(summary, "Batch Add Complete", MessageBoxButtons.OK, 
                        errors.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                    
                    UpdateStatusBar($"Batch add completed: {addedCount} added, {skippedCount} skipped, {errors.Count} errors");
                }
                else
                {
                    UpdateStatusBar("Network scan cancelled");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during batch add operation:\n{ex.Message}", 
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateStatusBar($"Batch add error: {ex.Message}");
            }
        }

        private void BtnEdit_Click(object sender, EventArgs e)
        {
            if (dgvComputers.CurrentRow?.DataBoundItem is Computer computer)
            {
                using var dialog = new ComputerEditForm(computer);
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    int idx = computers.IndexOf(computer);
                    computers[idx] = dialog.Computer;
                    bindingSource.ResetBindings(false);
                    SaveComputers();
                    UpdateStatusBar($"Computer updated: {dialog.Computer.Name}");
                }
            }
            else
            {
                UpdateStatusBar("Select a computer to edit!");
            }
        }

        private void BtnRemove_Click(object sender, EventArgs e)
        {
            if (dgvComputers.CurrentRow?.DataBoundItem is Computer computer)
            {
                var confirm = MessageBox.Show($"Remove \"{computer.Name}\" from the list?",
                    "Remove computer", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);
                if (confirm != DialogResult.Yes) return;

                computers.Remove(computer);
                bindingSource.ResetBindings(false);
                SaveComputers();
                UpdateStatusBar($"Computer removed: {computer.Name}");
            }
            else
            {
                UpdateStatusBar("Select a computer to remove!");
            }
        }

        private void BtnRDP_Click(object sender, EventArgs e)
        {
            if (dgvComputers.CurrentRow?.DataBoundItem is Computer computer)
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(computer.IP))
                    {
                        UpdateStatusBar("No IP address for this computer!");
                        return;
                    }

                    // Launch Remote Desktop Connection for the IP
                    var processInfo = new ProcessStartInfo
                    {
                        FileName = "mstsc",
                        UseShellExecute = true
                    };
                    processInfo.ArgumentList.Add($"/v:{computer.IP}");

                    using var rdp = Process.Start(processInfo);
                    UpdateStatusBar($"RDP launched for {computer.Name} ({computer.IP})");
                }
                catch (Exception ex)
                {
                    UpdateStatusBar($"Error launching RDP for {computer.Name}: {ex.Message}");
                }
            }
            else
            {
                UpdateStatusBar("Select a computer from the list!");
            }
        }

        // Allows letters, digits and safe SSH target characters (hostname + username).
        // Excludes all shell metacharacters — guards against injection in the cmd.exe fallback
        // (hostname may originate from attacker-controlled DNS).
        private static readonly System.Text.RegularExpressions.Regex _sshTargetRegex =
            new(@"^[a-zA-Z0-9._@%:-]+$", System.Text.RegularExpressions.RegexOptions.Compiled);

        private void BtnSSH_Click(object sender, EventArgs e)
        {
            if (dgvComputers.CurrentRow?.DataBoundItem is not Computer computer)
            {
                UpdateStatusBar("Select a computer from the list!");
                return;
            }

            var host = !string.IsNullOrWhiteSpace(computer.IP) ? computer.IP : computer.Name;
            if (string.IsNullOrWhiteSpace(host))
            {
                UpdateStatusBar("No IP address or hostname for SSH!");
                return;
            }

            var user = computer.SshUser;
            var target = string.IsNullOrWhiteSpace(user) ? host : $"{user}@{host}";

            if (!_sshTargetRegex.IsMatch(target))
            {
                MessageBox.Show(
                    $"Invalid SSH target: \"{target}\"\n\n" +
                    "Host and username may only contain: letters, digits, . - _ @ % :\n" +
                    "(shell metacharacters are blocked for security)",
                    "SSH — Invalid Target", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // Attempt 1: Windows Terminal — `wt -- ssh user@host`
                // `--` signals end of wt arguments and start of the terminal command.
                SshLaunchWT(target);
                UpdateStatusBar($"SSH → {target}");
            }
            catch
            {
                try
                {
                    // Attempt 2: cmd.exe /k ssh — classic console window.
                    // target is validated (no cmd metacharacters), interpolation is safe.
                    SshLaunchCmd(target);
                    UpdateStatusBar($"SSH (cmd) → {target}");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Cannot launch SSH client.\n\n{ex.Message}\n\n" +
                        "Make sure OpenSSH client is installed:\n" +
                        "Settings → Apps → Optional features → OpenSSH Client",
                        "SSH Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private static void SshLaunchWT(string target)
        {
            var psi = new ProcessStartInfo { FileName = "wt.exe", UseShellExecute = true };
            psi.ArgumentList.Add("--");
            psi.ArgumentList.Add("ssh");
            psi.ArgumentList.Add(target);
            var proc = Process.Start(psi);
            if (proc == null) throw new InvalidOperationException("wt.exe did not start");
        }

        private static void SshLaunchCmd(string target)
        {
            var psi = new ProcessStartInfo { FileName = "cmd.exe", UseShellExecute = true };
            psi.ArgumentList.Add("/k");
            psi.ArgumentList.Add($"ssh {target}");
            var proc = Process.Start(psi);
            if (proc == null) throw new InvalidOperationException("cmd.exe did not start");
        }

        private void BtnInfo_Click(object sender, EventArgs e)
        {
            if (dgvComputers.CurrentRow?.DataBoundItem is Computer computer)
            {
                if (string.IsNullOrWhiteSpace(computer.IP) && string.IsNullOrWhiteSpace(computer.Name))
                {
                    UpdateStatusBar("No IP address or hostname for this computer!");
                    return;
                }
                UpdateStatusBar($"Opening Info for {computer.Name}...");
                using var infoForm = new ComputerInfoForm(computer);
                infoForm.Icon = this.Icon;
                infoForm.ShowDialog(this);
            }
            else
            {
                UpdateStatusBar("Select a computer from the list!");
            }
        }

        private async void BtnRestart_Click(object? sender, EventArgs e)
        {
            if (dgvComputers.CurrentRow?.DataBoundItem is Computer computer)
                await SendPowerCommand(computer, "/r", "Restart");
            else
                UpdateStatusBar("Select a computer from the list!");
        }

        private async void BtnShutdown_Click(object? sender, EventArgs e)
        {
            if (dgvComputers.CurrentRow?.DataBoundItem is Computer computer)
                await SendPowerCommand(computer, "/s", "Shutdown");
            else
                UpdateStatusBar("Select a computer from the list!");
        }

        private async Task SendPowerCommand(Computer computer, string flag, string label)
        {
            var confirm = MessageBox.Show(
                $"{label} computer \"{computer.Name}\"?\n\nIP: {computer.IP}",
                $"Confirm {label}",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            try
            {
                // Remote shutdown needs File and Printer Sharing, the admin$ share and admin rights on the target
                var target = !string.IsNullOrWhiteSpace(computer.Name) ? computer.Name : computer.IP;
                if (string.IsNullOrWhiteSpace(target))
                {
                    MessageBox.Show("No computer name or IP to connect to.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                var psi = new ProcessStartInfo
                {
                    FileName = "shutdown.exe",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                psi.ArgumentList.Add(flag);
                psi.ArgumentList.Add("/m");
                psi.ArgumentList.Add($"\\\\{target}");
                psi.ArgumentList.Add("/t");
                psi.ArgumentList.Add("0");
                psi.ArgumentList.Add("/c");
                psi.ArgumentList.Add($"{label} by WOL Manager");

                UpdateStatusBar($"Sending {label} to {target}...");

                // shutdown.exe can take half a minute to give up on an unreachable host;
                // it used to run on the UI thread and freeze the window meanwhile.
                var (exitCode, err) = await Task.Run(() =>
                {
                    using var p = Process.Start(psi) ?? throw new InvalidOperationException("shutdown.exe did not start");
                    var stdoutTask = p.StandardOutput.ReadToEndAsync();
                    var stderr = p.StandardError.ReadToEnd();
                    p.WaitForExit();
                    var stdout = stdoutTask.Result;
                    return (p.ExitCode, string.IsNullOrWhiteSpace(stderr) ? stdout : stderr);
                });

                if (exitCode != 0 || !string.IsNullOrWhiteSpace(err))
                {
                    MessageBox.Show(
                        $"shutdown.exe returned an error (code {exitCode}):\n{err}\n\n" +
                        "Tip: Remote shutdown requires:\n" +
                        "• File and Printer Sharing enabled on target\n" +
                        "• Target firewall rule \"Remote Shutdown\" active\n" +
                        "• Admin rights on the target machine",
                        $"{label} error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    UpdateStatusBar($"{label} command sent to {computer.Name}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error sending {label} command:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool OpenNetworkPath(string path)
        {
            try
            {
                // Method 1: direct ShellExecute on UNC path
                var psi = new ProcessStartInfo
                {
                    FileName = path,
                    UseShellExecute = true,
                    ErrorDialog = false,
                    Verb = "open"
                };
                Process.Start(psi);
                return true;
            }
            catch
            {
                // Method 2: Explorer with the path as an argument (ArgumentList - no injection)
                try
                {
                    var explorerProcess = new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        UseShellExecute = true
                    };
                    explorerProcess.ArgumentList.Add(path);
                    Process.Start(explorerProcess);
                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }

        private async void BtnNetworkShare_Click(object sender, EventArgs e)
        {
            if (dgvComputers.CurrentRow?.DataBoundItem is Computer computer)
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(computer.IP) && string.IsNullOrWhiteSpace(computer.Name))
                    {
                        UpdateStatusBar("No IP address or computer name!");
                        return;
                    }

                    // Resolve the UNC host (strip port) and determine if it is private (LAN) or public (WAN)
                    string hostForUnc = GetUncTargetHost(computer);
                    bool isPrivate = await IsPrivateHostAsync(hostForUnc);

                    // On LAN with no computer name, prompt the user to enter one
                    string overrideName = null;
                    if (isPrivate && string.IsNullOrWhiteSpace(computer.Name))
                    {
                        using var nameDlg = new ComputerNameInputForm();
                        if (nameDlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(nameDlg.ComputerName))
                        {
                            overrideName = nameDlg.ComputerName.Trim();
                            UpdateStatusBar($"Using entered computer name: {overrideName}");
                        }
                    }

                    // On LAN prefer name (easier SMB auth); on WAN prefer IP/host
                    string preferredName = overrideName ?? computer.Name;
                    string targetAddress = isPrivate
                        ? (!string.IsNullOrWhiteSpace(preferredName) ? preferredName : hostForUnc)
                        : hostForUnc;

                    string networkPath = $"\\\\{targetAddress}";

                    UpdateStatusBar($"Opening resource: {networkPath} for {computer.Name} ({(isPrivate ? "LAN" : "WAN")})");

                    // Try direct connection first
                    if (OpenNetworkPath(networkPath))
                    {
                        UpdateStatusBar($"Network resource opened for {computer.Name}");
                        return;
                    }

                    // Prepare alternative path (swap name and IP/host)
                    string alternativePath = null;
                    if (targetAddress == hostForUnc && !string.IsNullOrWhiteSpace(preferredName))
                    {
                        alternativePath = $"\\\\{preferredName}";
                        UpdateStatusBar($"Trying with computer name: {alternativePath}");

                        if (OpenNetworkPath(alternativePath))
                        {
                            UpdateStatusBar($"Network resource opened via name for {computer.Name}");
                            return;
                        }
                    }
                    else if (targetAddress == preferredName && !string.IsNullOrWhiteSpace(hostForUnc))
                    {
                        alternativePath = $"\\\\{hostForUnc}";
                        UpdateStatusBar($"Trying with host/IP: {alternativePath}");

                        if (OpenNetworkPath(alternativePath))
                        {
                            UpdateStatusBar($"Network resource opened via host/IP for {computer.Name}");
                            return;
                        }
                    }

                    // On LAN, if all attempts failed, let the user enter/correct the name and retry
                    if (isPrivate)
                    {
                        using var retryNameDlg = new ComputerNameInputForm();
                        if (retryNameDlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(retryNameDlg.ComputerName))
                        {
                            var manualNamePath = $"\\\\{retryNameDlg.ComputerName.Trim()}";
                            UpdateStatusBar($"Trying with entered name: {manualNamePath}");
                            if (OpenNetworkPath(manualNamePath))
                            {
                                UpdateStatusBar($"Network resource opened with entered name for {computer.Name}");
                                return;
                            }
                        }
                    }

                    // Still failing — show extended options dialog
                    var ask = MessageBox.Show(
                        $"Cannot open resource automatically.\n" +
                        $"Tried: {networkPath}" +
                        (alternativePath != null ? $" and {alternativePath}" : "") + "\n\n" +
                        "Choose option:\n" +
                        "• YES - Sign in with a user name and password\n" +
                        "• NO - Show manual access instructions\n" +
                        "• CANCEL - Open Network Explorer (check availability)",
                        "Network resource access",
                        MessageBoxButtons.YesNoCancel,
                        MessageBoxIcon.Question);

                    if (ask == DialogResult.Cancel)
                    {
                        // Open Explorer at Network section
                        OpenNetworkExplorer();
                        UpdateStatusBar("Network Explorer opened - check available computers");
                        return;
                    }

                    // Build path variants for the manual instructions message
                    var nameOption = !string.IsNullOrWhiteSpace(preferredName) ? $"\\\\{preferredName}" : "no name";
                    var ipOption = $"\\\\{hostForUnc}";

                    if (ask == DialogResult.No)
                    {
                        var instructions = $"MANUAL ACCESS INSTRUCTIONS:\n\n" +
                            $"ADDRESS OPTIONS:\n" +
                            $"• By name (LAN): {nameOption}\n" +
                            $"• By host/IP (WAN): {ipOption}\n\n" +
                            $"1. FASTEST (Win+R):\n" +
                            $"   • Press Win+R\n" +
                            $"   • Type: {(isPrivate ? nameOption : ipOption)}\n" +
                            $"   • Press Enter\n\n" +
                            $"2. VIA EXPLORER:\n" +
                            $"   • Open Explorer (Win+E)\n" +
                            $"   • In address bar type: {(isPrivate ? nameOption : ipOption)}\n" +
                            $"   • Press Enter\n\n" +
                            $"3. VIA NETWORK EXPLORER (LAN):\n" +
                            $"   • Open Explorer → Network (left panel)\n" +
                            $"   • Double-click on the computer name if visible\n\n" +
                            $"4. IF NAME DOESN'T WORK, USE HOST/IP:\n" +
                            $"   • Win+R → {ipOption}\n" +
                            $"   • Provide login credentials when prompted\n\n" +
                            $"5. MAP NETWORK DRIVE:\n" +
                            $"   • Explorer → Right-click on 'This PC'\n" +
                            $"   • 'Map network drive'\n" +
                            $"   • Folder: {(isPrivate ? nameOption : ipOption)}\n" +
                            $"   • Check 'Use different credentials' if needed";

                        MessageBox.Show(instructions, "Manual access instructions", MessageBoxButtons.OK, MessageBoxIcon.Information);

                        // Copy preferred path to clipboard (LAN = name, WAN = IP)
                        var preferredPath = isPrivate && !string.IsNullOrWhiteSpace(preferredName) ? nameOption : ipOption;
                        try
                        {
                            Clipboard.SetText(preferredPath);
                            UpdateStatusBar($"Copied to clipboard: {preferredPath}");
                        }
                        catch
                        {
                            UpdateStatusBar("Failed to copy to clipboard");
                        }
                        return;
                    }

                    if (ask == DialogResult.Yes)
                    {
                        try
                        {
                            using var credDlg = new NetworkCredentialForm(targetAddress);
                            if (credDlg.ShowDialog(this) == DialogResult.OK)
                            {
                                // Choose the sign-in target based on LAN/WAN
                                var connectTarget = isPrivate && !string.IsNullOrWhiteSpace(preferredName) ? nameOption : ipOption;
                                var user = credDlg.Username;
                                var password = credDlg.Password;

                                // Windows networking API instead of `net use <path> <password>`:
                                // the password no longer appears on a process command line.
                                UpdateStatusBar($"Signing in to {connectTarget}...");
                                var error = await Task.Run(() => NetworkConnection.Connect(connectTarget, user, password));
                                var output = error == null ? "Signed in." : "";

                                if (error != null)
                                {
                                    // Explorer would only show its own generic error - report the real one
                                    UpdateStatusBar($"Sign-in to {connectTarget} failed");
                                    MessageBox.Show($"Cannot sign in to {connectTarget} as {user}:\n{error}",
                                        "Sign-in failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                    return;
                                }

                                // Signed in - open the host in Explorer
                                if (OpenNetworkPath(connectTarget))
                                {
                                    UpdateStatusBar($"Connected to {computer.Name}");
                                }
                                else
                                {
                                    UpdateStatusBar("Sign-in attempted - check manually");

                                    var result = $"Sign-in result:\n\n";
                                    result += $"{output}\n";
                                    result += $"\nTry now manually via {(isPrivate ? "name" : "host/IP")}:\nWin+R → {(isPrivate && !string.IsNullOrWhiteSpace(preferredName) ? nameOption : ipOption)}";

                                    MessageBox.Show(result, "Sign-in result", MessageBoxButtons.OK, MessageBoxIcon.Information);

                                    // Copy preferred path to clipboard
                                    var preferredPath = isPrivate && !string.IsNullOrWhiteSpace(preferredName) ? nameOption : ipOption;
                                    try
                                    {
                                        Clipboard.SetText(preferredPath);
                                        UpdateStatusBar($"Copied to clipboard: {preferredPath}");
                                    }
                                    catch { }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
                catch (Exception ex)
                {
                    UpdateStatusBar($"Error: {ex.Message}");
                }
            }
            else
            {
                UpdateStatusBar("Select a computer from the list!");
            }
        }

        // Returns the host (port stripped) suitable for UNC path, from IP or name
        private string GetUncTargetHost(Computer computer)
        {
            if (!string.IsNullOrWhiteSpace(computer.IP))
            {
                var (host, _) = ParseHostPort(computer.IP, 445);
                return host;
            }
            return computer.Name;
        }

        // Returns true if the host is a private (LAN) address. Resolves names via DNS if needed.
        // Async — synchronous DNS can block the UI for several seconds on a slow/unreachable server.
        private async Task<bool> IsPrivateHostAsync(string host)
        {
            if (string.IsNullOrWhiteSpace(host)) return false;

            if (IPAddress.TryParse(host, out var ip))
            {
                return IsPrivateIpAddress(ip);
            }

            try
            {
                var addrs = await Dns.GetHostAddressesAsync(host);
                return addrs.Any(a => a.AddressFamily == AddressFamily.InterNetwork && IsPrivateIpAddress(a));
            }
            catch
            {
                return false;
            }
        }

        private bool IsPrivateIpAddress(IPAddress ip)
        {
            if (ip.AddressFamily != AddressFamily.InterNetwork) return false;
            var b = ip.GetAddressBytes();
            // 10.0.0.0/8
            if (b[0] == 10) return true;
            // 172.16.0.0 – 172.31.255.255
            if (b[0] == 172 && b[1] >= 16 && b[1] <= 31) return true;
            // 192.168.0.0/16
            if (b[0] == 192 && b[1] == 168) return true;
            // Link-local 169.254.0.0/16
            if (b[0] == 169 && b[1] == 254) return true;
            // Shared address space 100.64.0.0/10 (CGNAT, Tailscale and similar overlay VPNs)
            if (b[0] == 100 && b[1] >= 64 && b[1] <= 127) return true;
            return false;
        }

        private void BtnHelp_Click(object sender, EventArgs e)
        {
            using var helpForm = new HelpForm();
            helpForm.ShowDialog(this);
        }

        private void OpenNetworkExplorer()
        {
            try
            {
                var explorerProcess = new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = "shell:NetworkPlacesFolder",
                    UseShellExecute = true
                };
                Process.Start(explorerProcess);

                UpdateStatusBar("Network Explorer opened - check available computers");
            }
            catch (Exception ex)
            {
                try
                {
                    var fallbackProcess = new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = "::{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}",
                        UseShellExecute = true
                    };
                    Process.Start(fallbackProcess);
                    UpdateStatusBar("Explorer opened (fallback) - find Network section");
                }
                catch
                {
                    try
                    {
                        Process.Start("explorer.exe");
                        UpdateStatusBar("Explorer opened - manually navigate to Network section");
                    }
                    catch
                    {
                        UpdateStatusBar($"Cannot open Explorer: {ex.Message}");
                    }
                }
            }
        }

        private void UpdateStatusBar(string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(UpdateStatusBar), message);
            }
            else
            {
                statusLabel.Text = $"{DateTime.Now:HH:mm:ss} - {message}";
            }
        }

        private async void StatusTimer_Tick(object sender, EventArgs e)
        {
            await CheckAllComputersStatus();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Reserved for future initialization
        }

        private string CalculateBroadcast(string ip)
        {
            if (string.IsNullOrWhiteSpace(ip)) return "192.168.1.255";
            try
            {
                var parts = ip.Split('.');
                if (parts.Length == 4)
                {
                    return $"{parts[0]}.{parts[1]}.{parts[2]}.255";
                }
            }
            catch { }
            return "192.168.1.255";
        }
    }

    public class Computer
    {
        public string Name { get; set; } = "";
        public string IP { get; set; } = "";
        public int Port { get; set; } = 9;
        public string MacAddress { get; set; } = "";
        public string Broadcast { get; set; } = "";
        public string PingType { get; set; } = "ICMP";
        public string SshUser { get; set; } = "";
        public string Notes { get; set; } = "";
        // Runtime state only - not worth persisting
        [System.Text.Json.Serialization.JsonIgnore]
        public bool IsOnline { get; set; }
    }
}
