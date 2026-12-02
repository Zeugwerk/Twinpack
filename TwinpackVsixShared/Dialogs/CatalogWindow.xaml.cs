using Microsoft.VisualStudio.PlatformUI;
using Microsoft.VisualStudio.Threading;
using NLog;
using NuGet.Protocol.Plugins;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Twinpack.Configuration;
using Twinpack.Core;
using Twinpack.Models;
using Twinpack.Protocol;
using Twinpack.Protocol.Api;

namespace Twinpack.Dialogs
{
    public partial class CatalogWindow : UserControl, INotifyPropertyChanged
    {
        private static readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private CancelableTask _cancelableTask = new CancelableTask(_logger);

        public event PropertyChangedEventHandler PropertyChanged;
        SelectionChangedEventHandler _packageServerSelectionChanged;

        private PackageContext _context;
        private bool _userPickedTarget;

        private string _configFilePath;
        private ConfigPlcProject _plcConfig;

        private List<PlcVersion> _packageVersions = new List<PlcVersion>();
        private List<string> _targets = new List<string>();
        private List<string> _configurations = new List<string>();
        private PackageItem _selectedItem = new PackageItem();

        private int _currentPackageVersionsPage = 1;
        private const int _itemsPerPage = 10;

        private bool _isUpdateAvailable = false;
        private bool _isPackageVersionsAvailable = false;

        private string _searchTerm = "";
        public TwinpackService _twinpack;

        private bool _isBrowsingAvailablePackages;
        private bool _isBrowsingInstalledPackages;
        private bool _isBrowsingUpdatablePackages;

        private bool _isDialogLoaded;
        private bool _isCatalogLoading;
        private bool _isPackageLoading;
        private bool _isPackageVersionLoading;
        private bool _isNewReference;
        private bool _isConfigured;
        private bool _isCreateConfigVisible;
        private bool _isMigrateConfigVisible;
        private bool _isUpdateAllVisible;
        private bool _isRestoreAllVisible;
        private bool _isInitializing;
        private bool _isCatalogEnabled;
        private bool _isRestoreAllEnabled;
        private bool _isPackageVersionPanelEnabled;
        private string _installedPackageVersion;

        private bool _forcePackageVersionDownload;
        private bool _forceShowLicense;
        private bool _uninstallDeletes;

        private ImageSource _brandLogo;
        private readonly ThemeChangedEventHandler _themeChangedHandler;

        public string Version
        {
            get
            {
                return _context?.Version;
            }
        }

        public ImageSource BrandLogo
        {
            get { return _brandLogo; }
            private set
            {
                if (_brandLogo != value)
                {
                    _brandLogo = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BrandLogo)));
                }
            }
        }

        private IEnumerable<PackageItem> _catalog = new List<PackageItem>();
        public IEnumerable<PackageItem> Catalog
        {
            get { return _catalog; }
            set
            {
                _catalog = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(InstalledPackagesCount)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UpdateablePackagesCount)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Catalog)));
            }
        }

        public bool IsUpdateAvailable
        {
            get { return _isUpdateAvailable; }
            set
            {
                _isUpdateAvailable = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsUpdateAvailable)));
            }
        }

        public bool IsPackageVersionsAvailable
        {
            get { return _isPackageVersionsAvailable; }
            set
            {
                _isPackageVersionsAvailable = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsPackageVersionsAvailable)));
            }
        }

        bool _hasMoreAvailablePackages;
        public bool HasMoreAvailablePackages
        {
            get { return _hasMoreAvailablePackages; }
            set
            {
                _hasMoreAvailablePackages = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasMoreAvailablePackages)));
            }
        }

        public int InstalledPackagesCount { get => _twinpack?.UsedPackages.Count() ?? 0; }

        public int UpdateablePackagesCount { get => _twinpack?.UsedPackages.Count(x => x.IsUpdateable) ?? 0; }

        public PackageGetResponse Package { get =>  _selectedItem.Package; }

        public PackageVersionGetResponse PackageVersion { get => _selectedItem.PackageVersion; }
        public IEnumerable<PackageItem> Dependencies { get => _selectedItem.Dependencies; }
        public bool HasDependencies { get => _selectedItem.Dependencies?.Any() == true; }

        public bool IsBusy { get => _cancelableTask.Busy; }

        public string SearchHint
        {
            get
            {
                return IsBrowsingAvailablePackages
                    ? "Search package feeds"
                    : "Filter libraries in this project";
            }
        }

        string _statusMessage;
        public string StatusMessage
        {
            get { return _statusMessage; }
            set
            {
                _statusMessage = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusMessage)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasStatusMessage)));
            }
        }

        public bool HasStatusMessage { get { return !string.IsNullOrEmpty(_statusMessage); } }

        AddPlcLibraryOptions _options;
        public AddPlcLibraryOptions Options
        {
            get { return _options; }
            set
            {
                _options = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Options)));
            }
        }

        Dictionary<string, string> _parameters;
        public Dictionary<string, string> Parameters
        {
            get { return _parameters; }
            set
            {
                _parameters = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Parameters)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasParameters)));
            }
        }

        public bool HasParameters => _parameters?.Any() == true;

        string _namespace;
        public string Namespace
        {
            get { return _namespace; }
            set
            {
                _namespace = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Namespace)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasNamespace)));
            }
        }

        public bool HasNamespace => !string.IsNullOrEmpty(_namespace);

        public List<PlcVersion> Versions
        {
            get { return _packageVersions; }
            set
            {
                _packageVersions = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Versions)));
            }
        }

        /// <summary>Targets published on the selected branch.</summary>
        public List<string> Targets
        {
            get { return _targets; }
            set
            {
                _targets = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Targets)));
            }
        }

        /// <summary>Configurations published on the selected branch.</summary>
        public List<string> Configurations
        {
            get { return _configurations; }
            set
            {
                _configurations = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Configurations)));
            }
        }

        public bool ForcePackageVersionDownload
        {
            get { return _forcePackageVersionDownload; }
            set
            {
                _forcePackageVersionDownload = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ForcePackageVersionDownload)));
            }
        }

        public bool ForceShowLicense
        {
            get { return _forceShowLicense; }
            set
            {
                _forceShowLicense = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ForceShowLicense)));
            }
        }

        public bool UninstallDeletes
        {
            get { return _uninstallDeletes; }
            set
            {
                _uninstallDeletes = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UninstallDeletes)));
            }
        }

        public bool IsCatalogLoading
        {
            get { return _isCatalogLoading; }
            set
            {
                _isCatalogLoading = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCatalogLoading)));
            }
        }

        public bool IsPackageLoading
        {
            get { return _isPackageLoading; }
            set
            {
                _isPackageLoading = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsPackageLoading)));
            }
        }
        public bool IsPackageVersionLoading
        {
            get { return _isPackageVersionLoading; }
            set
            {
                _isPackageVersionLoading = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsPackageVersionLoading)));
            }
        }

        public bool IsUpdateAllVisible
        {
            get { return _isUpdateAllVisible; }
            set
            {
                _isUpdateAllVisible = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsUpdateAllVisible)));
            }
        }

        public bool IsRestoreAllVisible
        {
            get { return _isRestoreAllVisible; }
            set
            {
                _isRestoreAllVisible = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsRestoreAllVisible)));
            }
        }

        public bool IsRestoreAllEnabled
        {
            get { return _isRestoreAllEnabled; }
        }

        public bool IsInitializing
        {
            get { return _isInitializing; }
            set
            {
                _isInitializing = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsInitializing)));
            }
        }

        public bool IsCatalogEnabled
        {
            get { return _isCatalogEnabled; }
            set
            {
                _isCatalogEnabled = value;
                _isRestoreAllEnabled = !_twinpack?.HasUnknownPackages == true;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCatalogEnabled)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsRestoreAllEnabled)));
            }
        }

        public bool IsCreateConfigVisible
        {
            get { return _isCreateConfigVisible; }
            set
            {
                _isCreateConfigVisible = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCreateConfigVisible)));
            }
        }

        public bool IsMigrateConfigVisible
        {
            get { return _isMigrateConfigVisible; }
            set
            {
                _isMigrateConfigVisible = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsMigrateConfigVisible)));
            }
        }

        public bool IsConfigured
        {
            get { return _isConfigured; }
            set
            {
                _isConfigured = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsConfigured)));
            }
        }

        public bool IsNewReference
        {
            get { return _isNewReference; }
            set
            {
                _isNewReference = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsNewReference)));
            }
        }

        public bool IsPackageVersionPanelEnabled
        {
            get { return _isPackageVersionPanelEnabled; }
            set
            {
                _isPackageVersionPanelEnabled = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsPackageVersionPanelEnabled)));
            }
        }

        public string InstalledPackageVersion
        {
            get { return _installedPackageVersion; }
            set
            {
                _installedPackageVersion = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(InstalledPackageVersion)));
            }
        }

        public bool IsBrowsingInstalledPackages
        {
            get { return _isBrowsingInstalledPackages; }
            set
            {
                _isBrowsingInstalledPackages = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBrowsingInstalledPackages)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SearchHint)));
            }
        }

        public bool IsBrowsingAvailablePackages
        {
            get { return _isBrowsingAvailablePackages; }
            set
            {
                _isBrowsingAvailablePackages = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBrowsingAvailablePackages)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SearchHint)));
            }
        }

        public bool IsBrowsingUpdatablePackages
        {
            get { return _isBrowsingUpdatablePackages; }
            set
            {
                _isBrowsingUpdatablePackages = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBrowsingUpdatablePackages)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SearchHint)));
            }
        }

        public CatalogWindow(PackageContext context)
        {
            _context = context;
            _themeChangedHandler = OnVsThemeChanged;

            _packageServerSelectionChanged = new SelectionChangedEventHandler(PackageServers_SelectionChanged);

            IsCatalogEnabled = true;
            ForcePackageVersionDownload = true;

            Catalog = new List<PackageItem>();
            DataContext = this;

            InitializeComponent();
            UpdateBrandLogo();

            _selectedItem.PropertyChanged += CatalogItemPackage_Changed;
            _cancelableTask.PropertyChanged += CancelableTask_Changed;

            CatalogView.SelectionChanged += Catalog_SelectionChanged;
            BranchesView.SelectionChanged += PackageFilter_SelectionChanged;
            ConfigurationsView.SelectionChanged += PackageFilter_SelectionChanged;
            TargetsView.SelectionChanged += PackageFilter_SelectionChanged;
            VersionsView.SelectionChanged += PackageVersions_SelectionChanged;
            PackageServersComboBox.SelectionChanged += _packageServerSelectionChanged;

            Loaded += Dialog_Loaded;
            Unloaded += Dialog_Unloaded;
        }

#pragma warning disable VSTHRD100 // "async void"-Methoden vermeiden
        private async void Dialog_Loaded(object sender, RoutedEventArgs e)
#pragma warning restore VSTHRD100 // "async void"-Methoden vermeiden
        {
            VSColorTheme.ThemeChanged -= _themeChangedHandler;
            VSColorTheme.ThemeChanged += _themeChangedHandler;
            UpdateBrandLogo();

            await _cancelableTask.RunAsync(async token =>
            {
                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
                ResetServerSelection();

                await EnsureInitializedAsync(cancellationToken: token);
            });
        }

        private void Dialog_Unloaded(object sender, RoutedEventArgs e)
        {
            VSColorTheme.ThemeChanged -= _themeChangedHandler;
        }

        private void OnVsThemeChanged(ThemeChangedEventArgs e)
        {
            UpdateBrandLogo();
        }

        private void UpdateBrandLogo()
        {
            var resourceName = IsDarkTheme()
                ? "Resources/zeugwerk-logo-white.png"
                : "Resources/zeugwerk-logo.png";
            BrandLogo = LoadBrandLogo(resourceName);
        }

        private static bool IsDarkTheme()
        {
            try
            {
                var color = VSColorTheme.GetThemedColor(EnvironmentColors.ToolWindowBackgroundColorKey);
                var luminance = (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255.0;
                return luminance < 0.5;
            }
            catch
            {
                return false;
            }
        }

        private static ImageSource LoadBrandLogo(string resourcePath)
        {
            try
            {
                var assemblyName = Assembly.GetExecutingAssembly().GetName().Name;
                var uri = new Uri($"pack://application:,,,/{assemblyName};component/{resourcePath}", UriKind.Absolute);
                var image = new BitmapImage();
                image.BeginInit();
                image.UriSource = uri;
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, $"Failed to load brand logo '{resourcePath}'");
                return null;
            }
        }

        public void Reset()
        {
            _isDialogLoaded = false;
            _plcConfig = null;
        }

        private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
        {
            // Ensure that we are initialized
            if (!_isDialogLoaded)
            {
                await InitializeInternalAsync(resetCache: false, cancellationToken: cancellationToken);
                _isDialogLoaded = true;
            }
        }

        public async Task InitializeAsync()
        {
            if (!_isDialogLoaded)
                return;

            await _cancelableTask.RunAsync(async token =>
            {
                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
                ResetServerSelection();
                await InitializeInternalAsync(resetCache: false, cancellationToken: token);
            });
        }

        protected async Task InitializeInternalAsync(bool resetCache, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

            try
            {
                IsInitializing = true;
                var servers = PackageServersComboBox.SelectedIndex > 0 && PackagingServerRegistry.Servers.Any()
                    ? new PackageServerCollection { PackagingServerRegistry.Servers.Where(x => x.Connected).ToList()[PackageServersComboBox.SelectedIndex - 1] }
                    : PackagingServerRegistry.Servers;
                var activePlc = _context.VisualStudio.ActivePlc();

                CatalogView.SelectionChanged -= Catalog_SelectionChanged;
                Catalog = new List<PackageItem>();

                _selectedItem.Invalidate();

                if (resetCache)
                    servers.InvalidateCache();

                var config = await LoadConfigAsync(activePlc?.Name, servers, cancellationToken);
                _twinpack = new TwinpackService(servers, _context.VisualStudio.AutomationInterface, config, plcName: activePlc?.Name);

                if (IsBrowsingAvailablePackages == false && IsBrowsingInstalledPackages == false && _isBrowsingUpdatablePackages == false)
                {
                    if (!IsConfigured)
                    {
                        IsBrowsingInstalledPackages = false;
                        IsBrowsingAvailablePackages = true;
                    }
                    else
                    {
                        IsBrowsingInstalledPackages = _plcConfig?.Packages?.Any() == true;
                        IsBrowsingAvailablePackages = !IsBrowsingInstalledPackages;
                    }
                }

                CatalogView.SelectionChanged += Catalog_SelectionChanged;
                await UpdateCatalogAsync(_searchTerm, maxNewPackages: 10, cancellationToken: cancellationToken);
            }
            catch (Exception ex) when (!CancelableTask.IsCancellation(ex))
            {
                IsBrowsingAvailablePackages = true;
                throw;
            }
            finally
            {
                IsInitializing = false;
                IsCatalogEnabled = true;
                IsPackageVersionPanelEnabled = _plcConfig != null;
                IsUpdateAvailable = _twinpack?.IsClientUpdateAvailable == true;
            }
        }

        public async Task<Config> LoadConfigAsync(string plcName, List<IPackageServer> packageServers, CancellationToken cancellationToken)
        {
            // make sure that the sln is up-to-date
            _context.Dte.ExecuteCommand("File.SaveAll");

            if (plcName == null)
            {
                IsCreateConfigVisible = false;
                IsMigrateConfigVisible = false;
                IsConfigured = false;
                return null;
            }

            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

                var config = ConfigFactory.Load(Path.GetDirectoryName(_context.Solution.FullName));
                if(config == null)
                {
                    config = await ConfigFactory.CreateFromSolutionFileAsync(Path.GetDirectoryName(_context.Solution.FullName), continueWithoutSolution: false, packageServers: packageServers.Where(x => x.Connected), cancellationToken: cancellationToken);
                    if (config == null)
                    {
                        _logger.Warn("[config] no PLC project found in the solution");
                        IsCreateConfigVisible = true;
                        IsMigrateConfigVisible = false;
                        IsConfigured = false;
                        _plcConfig = null;
                        return null;
                    }
                    _configFilePath = config.FilePath;
                    config.FilePath = null; // we don't want to save to a file
                }
                _plcConfig = ConfigPlcProjectFactory.MapPlcConfigToPlcProj(config, plcName);

                IsCreateConfigVisible = config.FilePath == null;
                // The legacy Frameworks.Zeugwerk config node has been removed, so there is no longer an
                // old frameworks-based config to migrate to packages/references.
                IsMigrateConfigVisible = false;
                IsConfigured = _plcConfig != null;

                cancellationToken.ThrowIfCancellationRequested();
                return config;
            }
            catch (Exception ex)
            {
                IsCreateConfigVisible = true;
                IsMigrateConfigVisible = false;
                IsConfigured = false;
                _plcConfig = null;
                if (CancelableTask.IsCancellation(ex))
                    throw;

                _logger.Trace(ex);
                _logger.Error(ex.Message);
            }
            finally
            {
            }

            return null;
        }

        public async void EditServersButton_Click(object sender, RoutedEventArgs e)
        {
            await _cancelableTask.RunAsync(async token =>
            {
                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
                await EnsureInitializedAsync(cancellationToken: token);

                var dialog = new PackagingServerDialog();
                dialog.Owner = Application.Current.MainWindow;
                dialog.ShowDialog();

                if (dialog.DialogResult == true)
                {
                    ResetServerSelection();
                    await InitializeInternalAsync(resetCache: true, cancellationToken: token);
                }
            });
        }

        public async void PackageServers_SelectionChanged(object sender, RoutedEventArgs e)
        {
            await _cancelableTask.RunAsync(async token =>
            {
                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);

                await EnsureInitializedAsync(cancellationToken: token);
                await InitializeInternalAsync(resetCache: true, cancellationToken: token);
            });
        }

#pragma warning disable VSTHRD100 // "async void"-Methoden vermeiden
        public async void UninstallPackageButton_Click(object sender, RoutedEventArgs e)
#pragma warning restore VSTHRD100 // "async void"-Methoden vermeiden
        {
            await _cancelableTask.RunAsync(async token =>
            {
                _selectedItem.PropertyChanged -= CatalogItemPackage_Changed;

                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);

                IsCatalogEnabled = false;
                IsPackageVersionPanelEnabled = false;
                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
                await _context?.Logger?.ActivateAsync(clear: true, cancellationToken: token);
                _logger.Info("Uninstalling package");

                _context.Dte.ExecuteCommand("File.SaveAll");

                await _twinpack.RemovePackagesAsync(new List<PackageItem> { _selectedItem }, uninstall: UninstallDeletes, cancellationToken: token);

                IsNewReference = true;
                InstalledPackageVersion = null;

                // update config
                _context.Dte.ExecuteCommand("File.SaveAll");
                _logger.Info($"Successfully removed {_selectedItem.PackageVersion?.Name}");
                _logger.Info("Finished\n");

                await UpdateCatalogAsync(cancellationToken: token);
            },
            () =>
            {
                _selectedItem.PropertyChanged += CatalogItemPackage_Changed;

                IsCatalogEnabled = true;
                IsPackageVersionPanelEnabled = true;
                return Task.CompletedTask;
            });
        }

#pragma warning disable VSTHRD100 // "async void"-Methoden vermeiden
        public async void AddPackageButton_Click(object sender, RoutedEventArgs e)
#pragma warning restore VSTHRD100 // "async void"-Methoden vermeiden
        {
            await _cancelableTask.RunAsync(async token =>
            {
                _selectedItem.PropertyChanged -= CatalogItemPackage_Changed;

                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);

                IsEnabled = false;
                await _context?.Logger?.ActivateAsync(clear: true, cancellationToken: token);
                _logger.Info("Adding package");

                _context.Dte.ExecuteCommand("File.SaveAll");

                _selectedItem.Config.Options = Options;

                var roots = new List<PackageItem> { _selectedItem };
                var affectedPackages = await _twinpack.AffectedPackagesAsync(roots, includeDependencies: true, cancellationToken: token);
                if (ConfirmLicensesIfNeeded(affectedPackages, true))
                {
                    try
                    {
                        await _twinpack.AddPackagesAsync(roots, new TwinpackService.AddPackageOptions { ForceDownload = ForcePackageVersionDownload, ReapplyReferences = false }, token);
                        StatusMessage = null;
                    }
                    catch (Exception ex)
                    {
                        _logger.Trace(ex);
                        _logger.Error(ex.Message);
                        StatusMessage = ex.Message;
                        return;
                    }
                }

                IsNewReference = false;

                _context.Dte.ExecuteCommand("File.SaveAll");
                _logger.Info($"Successfully added {_selectedItem.PackageVersion?.Name}");
                _logger.Info("Finished\n");

                await UpdateCatalogAsync(cancellationToken: token);
            },
            () =>
            {
                _selectedItem.PropertyChanged += CatalogItemPackage_Changed;
                _selectedItem.Package = _selectedItem.Package;
                _selectedItem.PackageVersion = _selectedItem.PackageVersion;
                IsEnabled = true;


                return Task.CompletedTask;
            }

            );
        }

        public void UpdatePackageButton_Click(object sender, RoutedEventArgs e)
        {
            AddPackageButton_Click(sender, e);
        }

#pragma warning disable VSTHRD100 // "async void"-Methoden vermeiden
        public async void RestoreAllPackageButton_Click(object sender, RoutedEventArgs e)
#pragma warning restore VSTHRD100 // "async void"-Methoden vermeiden
        {
            await _cancelableTask.RunAsync(async token =>
            {
                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);

                IsEnabled = false;

                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
                await _context?.Logger?.ActivateAsync(clear: true, cancellationToken: token);
                _logger.Info("Restoring all packages");

                _context.Dte.ExecuteCommand("File.SaveAll");

                try
                {
                    await _twinpack.RestorePackagesAsync(new TwinpackService.RestorePackageOptions { ForceDownload = ForcePackageVersionDownload, IncludeProvidedPackages = true }, cancellationToken: token);
                    StatusMessage = null;
                }
                catch (Exception ex)
                {
                    _logger.Trace(ex);
                    _logger.Error(ex.Message);
                    StatusMessage = ex.Message;
                    return;
                }
                _context.Dte.ExecuteCommand("File.SaveAll");
                _logger.Info($"Successfully restored all references");
                _logger.Info("Finished\n");

                await UpdateCatalogAsync(cancellationToken: token);
            }, 
            () => 
            {
                IsEnabled = true;

                return Task.CompletedTask;

            });
        }

#pragma warning disable VSTHRD100 // "async void"-Methoden vermeiden
        public async void UpdateAllPackageButton_Click(object sender, RoutedEventArgs e)
#pragma warning restore VSTHRD100 // "async void"-Methoden vermeiden
        {
            await _cancelableTask.RunAsync(async token =>
            {
                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);

                IsEnabled = false;

                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
                await _context?.Logger?.ActivateAsync(clear: true, cancellationToken: token);
                _logger.Info("Updating all packages");

                _context.Dte.ExecuteCommand("File.SaveAll");

                try
                {
                    await _twinpack.UpdatePackagesAsync(
                        new TwinpackService.UpdatePackageFilters { },
                        new TwinpackService.UpdatePackageOptions
                        {
                            ForceDownload = ForcePackageVersionDownload,
                            IncludeProvidedPackages = true
                        },
                        token);
                    StatusMessage = null;
                }
                catch (Exception ex)
                {
                    _logger.Trace(ex);
                    _logger.Error(ex.Message);
                    StatusMessage = ex.Message;
                    return;
                }

                _context.Dte.ExecuteCommand("File.SaveAll");
                _logger.Info($"Successfully updated references to their latest version");

                await UpdateCatalogAsync(cancellationToken: token);
            },
            () =>
            {
                IsEnabled = true;

                return Task.CompletedTask;

            });
        }

        public async void ShowUpdateablePackages_Click(object sender, RoutedEventArgs e)
        {
            await _cancelableTask.RunAsync(async token =>
            {
                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
                await EnsureInitializedAsync(cancellationToken: token);

                IsBrowsingAvailablePackages = false;
                IsBrowsingUpdatablePackages = true;
                IsBrowsingInstalledPackages = false;
                await UpdateCatalogAsync(cancellationToken: token);
            });
        }

        public async void ShowInstalledPackages_Click(object sender, RoutedEventArgs e)
        {
            await _cancelableTask.RunAsync(async token =>
            {
                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
                await EnsureInitializedAsync(cancellationToken: token);

                IsBrowsingAvailablePackages = false;
                IsBrowsingUpdatablePackages = false;
                IsBrowsingInstalledPackages = true;
                await UpdateCatalogAsync(cancellationToken: token);
            });
        }

#pragma warning disable VSTHRD100 // "async void"-Methoden vermeiden
        public async void ShowCatalog_Click(object sender, RoutedEventArgs e)
#pragma warning restore VSTHRD100 // "async void"-Methoden vermeiden
        {
            IsBrowsingAvailablePackages = true;
            IsBrowsingUpdatablePackages = false;
            IsBrowsingInstalledPackages = false;

            await _cancelableTask.RunAsync(async token =>
            {
                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
                await EnsureInitializedAsync(cancellationToken: token);

                var maxNewPackages = _twinpack.AvailablePackages.Any() ? 0 : 10;
                if (_searchTerm != SearchTextBox.Text)
                {
                    _searchTerm = SearchTextBox.Text;
                    await UpdateCatalogAsync(SearchTextBox.Text, maxNewPackages: maxNewPackages, cancellationToken: token);
                }
                else
                {
                    await UpdateCatalogAsync(maxNewPackages: maxNewPackages, cancellationToken: token);
                }
            });
        }

        // Regex.Match throws ArgumentNullException when the text is null.
        static bool MatchesCatalogSearch(Regex rx, PackageItem package)
        {
            if (rx == null)
                return true;

            return MatchesCatalogField(rx, package?.Catalog?.Name)
                || MatchesCatalogField(rx, package?.Catalog?.DisplayName)
                || MatchesCatalogField(rx, package?.Catalog?.DistributorName);
        }

        static bool MatchesCatalogField(Regex rx, string value)
        {
            return value != null && rx.IsMatch(value);
        }

        public async Task UpdateCatalogAsync(string searchTerm=null, int maxNewPackages = 0, CancellationToken cancellationToken = default)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                IsCatalogLoading = true;

                if (searchTerm == null)
                    searchTerm = _searchTerm;

                var installedPackages = await _twinpack.RetrieveUsedPackagesAsync(searchTerm, token: cancellationToken);
                // Filtering the referenced list must not start a feed search. That search is what
                // freezes the window: each keystroke cancels the previous Beckhoff query.
                var availablePackages = IsBrowsingAvailablePackages
                    ? await _twinpack.RetrieveAvailablePackagesAsync(searchTerm, maxNewPackages, 5, cancellationToken)
                    : _twinpack.AvailablePackages;

                // synchronize the list of installed packages with the list of available packages
                var zipped =
                availablePackages.GroupJoin(installedPackages,
                    item1 => item1.Catalog?.Name,
                    item2 => item2.Catalog?.Name, (item1, matchingItems) => new { Available = item1, Installed = matchingItems.FirstOrDefault() }).
                Union(
                installedPackages.GroupJoin(availablePackages,
                    item2 => item2.Catalog?.Name,
                    item1 => item1.Catalog?.Name, (item2, matchingItems) => new { Available = matchingItems.FirstOrDefault(), Installed = item2 })
                );

                foreach (var package in zipped)
                {
                    if (package.Installed != null && package.Available != null)
                    {
                        package.Available.Used = package.Installed.Used;
                        package.Available.Update = package.Installed.Update;
                        package.Available.Config = package.Installed.Config;
                    }
                }

                Regex rx = searchTerm != null ? new Regex(".*?" + searchTerm.Replace(" ", ".") + ".*?", RegexOptions.Compiled | RegexOptions.IgnoreCase) : null;
                if (IsBrowsingAvailablePackages)
                {
                    Catalog = availablePackages.Where(x => MatchesCatalogSearch(rx, x)).ToList();
                }
                else if (IsBrowsingInstalledPackages)
                {
                    Catalog = installedPackages.Where(x => MatchesCatalogSearch(rx, x))
                        .Where(x => PackageServersComboBox.SelectedIndex <= 0 || x.PackageServer != null) // if there is no explicit filter how all packages even if the can not be resolved
                        .ToList();
                }
                else if (IsBrowsingUpdatablePackages)
                {
                    Catalog = installedPackages
                        .Where(x => x.IsUpdateable)
                        .Where(x => MatchesCatalogSearch(rx, x))
                        .Where(x => PackageServersComboBox.SelectedIndex <= 0 || x.PackageServer != null) // if there is no explicit filter how all packages even if the can not be resolved
                        .ToList();
                }

                IsUpdateAllVisible = IsBrowsingUpdatablePackages && Catalog.Any();
                IsRestoreAllVisible = IsBrowsingInstalledPackages && Catalog.Any();
                HasMoreAvailablePackages = _twinpack.HasMoreAvailablePackages;

                // remap catalogItem
                if (_selectedItem != null)
                {
                    _selectedItem.Catalog = Catalog.FirstOrDefault(x => x.Catalog?.Name == _selectedItem.Catalog?.Name)?.Catalog;
                    if (_selectedItem?.Catalog?.Name == null || (_selectedItem.Catalog?.Name != _selectedItem.Package?.Name || _selectedItem.Catalog?.Name != _selectedItem.PackageVersion?.Name))
                    {
                        InstalledPackageVersion = null;
                        _selectedItem.Invalidate();
                    }
                    else if (_selectedItem != null)
                    {
                        InstalledPackageVersion = _selectedItem.IsPlaceholder ? _selectedItem.InstalledVersion + "*" : _selectedItem.InstalledVersion;
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();
            }
            finally
            {
                IsCatalogLoading = false;
            }
        }

        public bool ConfirmLicensesIfNeeded(IEnumerable<PackageItem> packages, bool showLicenseDialog)
        {
            Microsoft.VisualStudio.Shell.ThreadHelper.ThrowIfNotOnUIThread();
            var shownLicenseIds = ForceShowLicense ? new HashSet<string>() : new HashSet<string>(_twinpack.KnownRuntimeLicenseIds());

            foreach (var package in packages)
            {
                var licenseId = TwinpackService.ParseRuntimeLicenseIdFromTmc(package.PackageVersion?.LicenseTmcText);
                if (!shownLicenseIds.Any(x => x == licenseId) &&
                   (ForceShowLicense || (showLicenseDialog && !_twinpack.IsPackageInstalled(package))) &&
                   (!string.IsNullOrEmpty(package.PackageVersion?.LicenseBinary) || (!string.IsNullOrEmpty(package.PackageVersion?.LicenseTmcBinary) && (ForceShowLicense))))
                {
                    var licenseDialog = new LicenseWindow(package.PackageVersion) { IsInstalling = true };
                    if (licenseDialog.ShowLicense() == false)
                        return false;

                    if (licenseId != null)
                        shownLicenseIds.Add(licenseId);
                }
            }

            return true;
        }

        public void ShowLicenseButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var licenseDialog = new LicenseWindow(_selectedItem.PackageVersion);
                licenseDialog.ShowLicense();
            }
            catch (Exception ex)
            {
                _logger.Trace(ex);
                _logger.Error(ex.Message);
            }
        }

        public void ShowLicenseTmcButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var licenseDialog = new LicenseWindow(_selectedItem.PackageVersion);
                licenseDialog.ShowLicense();
            }
            catch (Exception ex)
            {
                _logger.Trace(ex);
                _logger.Error(ex.Message);
            }
        }

        private async Task LoadFirstPackageVersionsPageAsync(CancellationToken cancellationToken)
        {
            await LoadNextPackageVersionsPageAsync(true, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
        }

        private async Task LoadNextPackageVersionsPageAsync(bool reset = false, CancellationToken cancellationToken = default)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                var branch = BranchesView.SelectedItem as string;
                var configuration = ConfigurationsView.SelectedItem as string;
                var target = TargetsView.SelectedItem as string;

                if (reset)
                    _currentPackageVersionsPage = 1;

                var results = await _selectedItem.PackageServer.GetPackageVersionsAsync(
                    new PlcLibrary {
                        DistributorName = _selectedItem.Package.DistributorName,
                        Name = _selectedItem.Package.Name
                    },
                    branch,
                    configuration,
                    target,
                    _currentPackageVersionsPage,
                    _itemsPerPage,
                    cancellationToken);

                IsPackageVersionsAvailable = results.Item2;

                if (reset)
                {
                    Versions = new List<PlcVersion>()
                    {
                        new PlcVersion
                        {
                            Version = null,
                            IsWildcard = true,
                            VersionDisplayText = "Latest " + ( (branch == "main" || _selectedItem.Package.Branches.Count == 1) && (results?.Item1.Any() == true) ? "(" + results.Item1.First().Version + ")" : "*")
                        }
                    };

                    // add already installed item to the list if the branch, target and configuration of the 
                    // installed package is selected
                    if (_selectedItem?.Used != null && 
                        !results.Item1.Any(x => x.Version == _selectedItem?.Used.Version) &&
                         branch == _selectedItem?.Used.Branch &&
                         configuration == _selectedItem?.Used.Configuration &&
                         target == _selectedItem?.Used.Target)
                    {
                        Versions.Insert(1, new PlcVersion
                        {
                            Version = _selectedItem.Used.Version,
                            VersionDisplayText = _selectedItem.Used.Version
                        });
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();

                Versions = Versions.Concat(results.Item1.Select(x => new PlcVersion { Version = x.Version, VersionDisplayText = x.Version })).ToList();
                _currentPackageVersionsPage++;
            }
            catch (Exception ex) when (CancelableTask.IsCancellation(ex) || cancellationToken.IsCancellationRequested)
            {
                if (ex is OperationCanceledException)
                    throw;

                throw new OperationCanceledException("The operation was canceled.", ex, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Trace(ex);
                _logger.Error(ex.Message);
            }
            finally
            {
            }

            cancellationToken.ThrowIfCancellationRequested();
        }

#pragma warning disable VSTHRD100 // "async void"-Methoden vermeiden
        private async void ShowMoreAvailablePackagesButton_Click(object sender, RoutedEventArgs e)
#pragma warning restore VSTHRD100 // "async void"-Methoden vermeiden
        {
            await _cancelableTask.RunAsync(async token =>
            {
                await EnsureInitializedAsync(cancellationToken: token);
                await UpdateCatalogAsync(maxNewPackages: 10, cancellationToken: token);
            });
        }

#pragma warning disable VSTHRD100 // "async void"-Methoden vermeiden
        private async void ShowMoreAvailableVersionsButton_Click(object sender, RoutedEventArgs e)
#pragma warning restore VSTHRD100 // "async void"-Methoden vermeiden
        {
            if (_selectedItem.PackageVersion?.Name == null)
                return;

            await _cancelableTask.RunAsync(async token =>
            {
                await LoadNextPackageVersionsPageAsync(reset: false, cancellationToken: token);
            });
        }

        private void CatalogItemPackage_Changed(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(_selectedItem.Package))
                PropertyChanged.Invoke(this, new PropertyChangedEventArgs(nameof(Package)));
            else if (e.PropertyName == nameof(_selectedItem.PackageVersion))
                PropertyChanged.Invoke(this, new PropertyChangedEventArgs(nameof(PackageVersion)));
            else if (e.PropertyName == nameof(_selectedItem.Dependencies))
            {
                PropertyChanged.Invoke(this, new PropertyChangedEventArgs(nameof(Dependencies)));
                PropertyChanged.Invoke(this, new PropertyChangedEventArgs(nameof(HasDependencies)));
            }
        }

        private void CancelableTask_Changed(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(_cancelableTask.Busy))
                PropertyChanged.Invoke(this, new PropertyChangedEventArgs(nameof(IsBusy)));
        }

        private bool IsPackageReferenced(PackageItem item)
        {
            var name = item?.Catalog?.Name ?? item?.Config?.Name;
            if (string.IsNullOrEmpty(name))
                return false;

            // FetchPackageAsync also writes Used for a resolved download, so that flag does not
            // mean the library is referenced by the project.
            return _twinpack.UsedPackages.Any(x => x.Catalog?.Name == name || x.Config?.Name == name);
        }

#pragma warning disable VSTHRD100 // "async void"-Methoden vermeiden
        private async void Catalog_SelectionChanged(object sender, SelectionChangedEventArgs e)
#pragma warning restore VSTHRD100 // "async void"-Methoden vermeiden
        {
            var packageItem = (sender as ListView).SelectedItem as PackageItem;

            if (packageItem?.Catalog == null)
                return;

            _userPickedTarget = false;

            _selectedItem.Catalog = packageItem?.Catalog;
            _selectedItem.ProjectName = packageItem?.ProjectName ?? _plcConfig?.ProjectName;
            _selectedItem.PlcName = packageItem?.PlcName ?? _plcConfig?.Name;
            _selectedItem.PackageServer = packageItem?.PackageServer;
            // Keep a referenced row's config intact. A browse row has none, and an empty stand-in
            // has no name, so the detail lookup fails and the pane stays hidden.
            _selectedItem.Config = packageItem?.Config == null ? null : new ConfigPlcPackage(packageItem.Config);
            _selectedItem.Used = packageItem?.Used;
            _selectedItem.Update = packageItem?.Update;
            _selectedItem.Package = packageItem?.Package;
            _selectedItem.PackageVersion = packageItem?.PackageVersion;
            _selectedItem.Dependencies = packageItem?.Dependencies;
            InstalledPackageVersion = _selectedItem.IsPlaceholder ? _selectedItem.InstalledVersion + "*" : _selectedItem.InstalledVersion;
            // Version changes used to be the only place this was set, so the previous
            // library's Add/Remove/Update button stayed until Available was touched.
            IsNewReference = !IsPackageReferenced(_selectedItem);

            await _cancelableTask.RunAsync(async token =>
            {
                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);

                IsPackageLoading = true;
                IsPackageVersionLoading = true;

                await _twinpack.FetchPackageAsync(_selectedItem, token, includeDependencies: false);

                var selectedPackage = _plcConfig?.Packages?.FirstOrDefault(x => x.Name == _selectedItem.Catalog?.Name);
                Options = selectedPackage?.Options ?? new AddPlcLibraryOptions();
                Parameters = selectedPackage?.Parameters ?? new Dictionary<string, string>();
                Namespace = selectedPackage?.Namespace;

                BranchesView.Visibility = _selectedItem.Package?.Branches?.Any() == true ? Visibility.Visible : Visibility.Collapsed;
                TargetsView.Visibility = _selectedItem.Package?.Targets?.Any() == true ? Visibility.Visible : Visibility.Collapsed;
                ConfigurationsView.Visibility = _selectedItem.Package?.Configurations?.Any() == true ? Visibility.Visible : Visibility.Collapsed;

                // These assignments raise SelectionChanged. That handler loads the version list and
                // fetches the package again, so the click waits for the same request twice.
                BranchesView.SelectionChanged -= PackageFilter_SelectionChanged;
                TargetsView.SelectionChanged -= PackageFilter_SelectionChanged;
                ConfigurationsView.SelectionChanged -= PackageFilter_SelectionChanged;
                VersionsView.SelectionChanged -= PackageVersions_SelectionChanged;
                try
                {
                    ConfigurationsView.SelectedIndex = -1;
                    BranchesView.SelectedIndex = string.IsNullOrEmpty(_selectedItem.Used?.Branch) ? 0 : _selectedItem.Package?.Branches?.FindIndex(x => x == _selectedItem.Used?.Branch) ?? -1;
                    await LoadBranchFiltersAsync(token);
                    TargetsView.SelectedIndex = string.IsNullOrEmpty(_selectedItem.Used?.Target) ? 0 : Targets.FindIndex(x => x == _selectedItem.Used?.Target);
                    ConfigurationsView.SelectedIndex = string.IsNullOrEmpty(_selectedItem.Used?.Configuration) ? 0 : Configurations.FindIndex(x => x == _selectedItem.Used?.Configuration);

                    if (_selectedItem.Package?.Name != null &&
                        BranchesView.SelectedIndex >= 0 && TargetsView.SelectedIndex >= 0 && ConfigurationsView.SelectedIndex >= 0)
                    {
                        await LoadFirstPackageVersionsPageAsync(token);
                        var index = -1;
                        if (Versions?.Any(x => x.Version != null) == true)
                        {
                            index = Versions?.FindIndex(x => x.Version == _selectedItem?.Used?.Version) ?? -1;
                            if (_selectedItem?.IsPlaceholder == true)
                                index = 0;
                            else if (index < 0 && _selectedItem?.Used != null)
                                index = Versions.Count > 1 ? 1 : 0;
                            else if (index == 0 && _selectedItem?.Used == null)
                                index = 1;
                        }

                        VersionsView.IsEnabled = index >= 0;
                        VersionsView.SelectedIndex = index;
                    }
                }
                finally
                {
                    BranchesView.SelectionChanged += PackageFilter_SelectionChanged;
                    TargetsView.SelectionChanged += PackageFilter_SelectionChanged;
                    ConfigurationsView.SelectionChanged += PackageFilter_SelectionChanged;
                    VersionsView.SelectionChanged += PackageVersions_SelectionChanged;
                }

                IsPackageLoading = false;
                await _twinpack.LoadDependenciesAsync(_selectedItem, token);

            },
            () =>
            {
                IsPackageLoading = false;
                IsPackageVersionLoading = false;

                return Task.CompletedTask;
            });
        }

#pragma warning disable VSTHRD100 // "async void"-Methoden vermeiden
        private async void PackageFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
#pragma warning restore VSTHRD100 // "async void"-Methoden vermeiden
        {
            if (sender == TargetsView)
                _userPickedTarget = true;

            // A new branch refills the target and configuration lists below, so their old selection does not count yet.
            if (_selectedItem.Package?.Name == null || BranchesView.SelectedIndex < 0 ||
                (sender != BranchesView && (TargetsView.SelectedIndex < 0 || ConfigurationsView.SelectedIndex < 0)))
                return;

            int index = -1;
            await _cancelableTask.RunAsync(async token =>
            {
                VersionsView.SelectionChanged -= PackageVersions_SelectionChanged;

                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
                IsPackageVersionLoading = true;

                if (sender == BranchesView)
                    await SelectBranchFiltersAsync(token);

                await LoadFirstPackageVersionsPageAsync(token);

                if (Versions?.Any(x => x.Version != null) == true)
                {
                    index = Versions?.FindIndex(x => x.Version == _selectedItem?.Used?.Version) ?? -1;
                    if (_selectedItem?.IsPlaceholder == true)
                        index = 0;
                    else if (index < 0 && _selectedItem?.Used != null)
                        index = Versions.Count > 1 ? 1 : 0;
                    else if (index == 0 && _selectedItem?.Used == null)
                        index = 1;
                }
                else
                {
                    index = -1;
                }
            },
            async () =>
            {
                var plcVersion = Versions.Count > index && index >= 0 ? Versions.ElementAt(index) : null;
                await PackageVersionSelectAsync(plcVersion);

                VersionsView.IsEnabled = plcVersion != null && index >= 0;
                VersionsView.SelectedIndex = plcVersion != null ? index : -1;

                VersionsView.SelectionChanged += PackageVersions_SelectionChanged;
                IsPackageVersionLoading = false;
            });
        }

        /// <summary>
        /// Fills <see cref="Targets"/> and <see cref="Configurations"/> with what is published on the selected branch.
        /// Replacing a list clears its selection, so callers detach the SelectionChanged handlers of
        /// <see cref="TargetsView"/> and <see cref="ConfigurationsView"/> first.
        /// </summary>
        private async Task LoadBranchFiltersAsync(CancellationToken cancellationToken)
        {
            var package = _selectedItem.Package;
            var branch = BranchesView.SelectedItem as string;

            PackageGetResponse branchPackage = null;
            if (package?.Name != null && !string.IsNullOrEmpty(branch) && _selectedItem.PackageServer != null)
            {
                try
                {
                    branchPackage = await _selectedItem.PackageServer.GetPackageAsync(package.DistributorName, package.Name, branch, cancellationToken);
                }
                catch (Exception ex) when (!CancelableTask.IsCancellation(ex) && !cancellationToken.IsCancellationRequested)
                {
                    _logger.Trace(ex);
                }
            }

            // A server without the branch filter answers with the lists of the whole package, which is what
            // the catalog showed before. A failed request falls back to those lists as well.
            Targets = branchPackage?.Targets?.Any() == true ? branchPackage.Targets : new List<string>(package?.Targets ?? new List<string>());
            Configurations = branchPackage?.Configurations?.Any() == true ? branchPackage.Configurations : new List<string>(package?.Configurations ?? new List<string>());
        }

        /// <summary>
        /// Refills the target and configuration lists for a new branch. The selected target and configuration
        /// stay if the branch has them, otherwise the first one is selected.
        /// </summary>
        private async Task SelectBranchFiltersAsync(CancellationToken cancellationToken)
        {
            var target = TargetsView.SelectedItem as string;
            var configuration = ConfigurationsView.SelectedItem as string;

            TargetsView.SelectionChanged -= PackageFilter_SelectionChanged;
            ConfigurationsView.SelectionChanged -= PackageFilter_SelectionChanged;
            try
            {
                await LoadBranchFiltersAsync(cancellationToken);
                TargetsView.SelectedIndex = Math.Max(0, Targets.IndexOf(target));
                ConfigurationsView.SelectedIndex = Math.Max(0, Configurations.IndexOf(configuration));
            }
            finally
            {
                TargetsView.SelectionChanged += PackageFilter_SelectionChanged;
                ConfigurationsView.SelectionChanged += PackageFilter_SelectionChanged;
            }

            // The reference is pinned to a target this branch does not have. Store the target that is shown instead.
            if (!TwinCatTargets.IsUnpinned(_selectedItem.Config?.Target) && !Targets.Contains(_selectedItem.Config.Target))
                _userPickedTarget = true;
        }

        private async Task PackageVersionSelectAsync(PlcVersion plcVersion)
        {
            await _cancelableTask.RunAsync(async token =>
            {
                var item = plcVersion;

                IsPackageVersionLoading = true;

                if (item != null)
                {
                    _selectedItem.Config.Version = item?.Version;
                    _selectedItem.Config.Branch = BranchesView.SelectedItem as string;
                    _selectedItem.Config.Configuration = ConfigurationsView.SelectedItem as string;
                    _selectedItem.Config.Target = TwinCatTargets.TargetToStore(
                        _selectedItem.Config.Target,
                        TargetsView.SelectedItem as string,
                        _userPickedTarget);
                    await _twinpack.FetchPackageAsync(_selectedItem, cancellationToken: token);
                }

                // A branch/target/configuration without versions selects nothing.
                if (plcVersion?.IsWildcard == true && _selectedItem.PackageVersion != null)
                    _selectedItem.Config.Version = null;

                IsNewReference = !IsPackageReferenced(_selectedItem);
            },
            () =>
            {
                IsPackageVersionLoading = false;

                return Task.CompletedTask;
            });
        }

        private void PackageVersions_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _ = PackageVersionSelectAsync((sender as ComboBox).SelectedItem as PlcVersion);
        }

        void ResetServerSelection()
        {
            PackageServersComboBox.SelectionChanged -= _packageServerSelectionChanged;

            PackageServersComboBox.Items.Clear();
            PackageServersComboBox.Items.Add("All repositories");

            foreach(var packageServer in PackagingServerRegistry.Servers.Where(x => x.Connected))
                PackageServersComboBox.Items.Add(packageServer.Name);

            PackageServersComboBox.SelectedIndex = 0;
            PackageServersComboBox.SelectionChanged += _packageServerSelectionChanged;
        }

        public void ReloadButton_Click(object sender, RoutedEventArgs e)
        {
            _ = ReloadAsync(sender, e); 
        }

        public async Task ReloadAsync(object sender, RoutedEventArgs e)
        {
            await _cancelableTask.RunAsync(async token =>
            {
                await EnsureInitializedAsync(cancellationToken: token);

                IsInitializing = true;
                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
                await _context?.Logger?.ActivateAsync(clear: true, cancellationToken: token);
                _logger.Info("Reloading catalog");

                IsPackageLoading = false;

                var packageCount = Math.Max(10, _twinpack.AvailablePackages.Count());
                _selectedItem.Invalidate();
                await _twinpack.InvalidateCacheAsync(token);
                await UpdateCatalogAsync(searchTerm: _searchTerm, maxNewPackages: packageCount, cancellationToken: token);
            },
            () =>
            {
                IsPackageVersionPanelEnabled = _plcConfig != null;
                IsCatalogEnabled = true;
                IsInitializing = false;

                return Task.CompletedTask;

            });
        }

        public void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            _cancelableTask.Cancel();
            IsCatalogLoading = false;
            IsInitializing = false;
            IsPackageLoading = false;
            IsPackageVersionLoading = false;
        }

#pragma warning disable VSTHRD100 // "async void"-Methoden vermeiden
        public async void CreateConfig_Click(object sender, RoutedEventArgs e)
#pragma warning restore VSTHRD100 // "async void"-Methoden vermeiden

        {
            await _cancelableTask.RunAsync(async token =>
            {
                await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);
                await _context?.Logger?.ActivateAsync(clear: true, cancellationToken: token);
                await _twinpack.SaveAsync(_configFilePath);
                IsCreateConfigVisible = false;

                _logger.Info($"Created package configuration in {_configFilePath}");
            });
        }

        public void ShowProjectUrl_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(_selectedItem.PackageVersion?.ProjectUrl);
        }

        public void UpdateAvailableButton_Click(object sender, RoutedEventArgs e)
        {
            Process.Start("https://github.com/Zeugwerk/Twinpack");
        }

        public void BrandButton_Click(object sender, RoutedEventArgs e)
        {
            Process.Start("https://zeugwerk.at/products/twinpack/");
        }

#pragma warning disable VSTHRD100 // "async void"-Methoden vermeiden
        public async void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
#pragma warning restore VSTHRD100 // "async void"-Methoden vermeiden

        {
            var text = ((TextBox)sender).Text;
            _searchTerm = text;
            await Task.Delay(250);

            if (_searchTerm == text)
            {
                await _cancelableTask.RunAsync(async token =>
                {
                    await EnsureInitializedAsync(cancellationToken: token);
                    await UpdateCatalogAsync(searchTerm: _searchTerm, maxNewPackages: 10, cancellationToken: token);
                });
            }
        }
    }
}
