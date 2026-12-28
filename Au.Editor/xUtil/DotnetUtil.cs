using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;

namespace LA;

/// <summary>
/// .NET SDK etc.
/// </summary>
static class DotnetUtil {
	static DotnetUtil() {
		Environment.SetEnvironmentVariable("DOTNET_CLI_TELEMETRY_OPTOUT", "1");
	}
	
	/// <summary>
	/// Call this when showing a window that uses .NET SDK.
	/// If SDK missing (full or minimal, depending on <see cref="AppSettings.minimalSDK"/>), disables specified UI elements and adds an install link at the top.
	/// </summary>
	/// <param name="installedNow">Called later when SDK is installed if was missing. Called only if then <c>w.IsLoaded</c>.</param>
	/// <returns>true if missing.</returns>
	public static bool MissingSdkUI(Window w, FrameworkElement[] disable, Action installedNow = null) {
		if (InitSdk()) return false;
		
		var content = w.Content as UIElement;
		w.Content = null;
		if (w.Width < 400) w.Width = 400;
		_DisableEnableAll(enable: false);
		var panel = new DockPanel();
		
		TextBlock t = new() { Height = 18, Margin = new(5) };
		if (App.Settings.minimalSDK == false) wpfBuilder.formatTextOf(t, $"Missing .NET SDK. See <b>Options > Other > Use minimal .NET SDK</b>.");
		else wpfBuilder.formatTextOf(t, $"<b><a {_InstallMinimalSdk}>Download required components</a></b> to use this feature (~30 MB)");
		
		UIElement[] a = [t, new Separator(), content];
		foreach (var e in a) {
			if (e != content) DockPanel.SetDock(e, Dock.Top);
			panel.Children.Add(e);
		}
		w.Content = panel;
		
		return true;
		
		async void _InstallMinimalSdk() {
			if (!await EnsureSdkAsync(t)) return;
			_DisableEnableAll(enable: true);
			panel.Children.Remove(content);
			w.Content = content;
			if (installedNow is { } k && w.IsLoaded) k();
		}
		void _DisableEnableAll(bool enable) { foreach (var v in disable) v.IsEnabled = enable; }
	}
	
	/// <summary>
	/// Ensures that the full or minimal .NET SDK is installed, depending on <see cref="AppSettings.minimalSDK"/>.
	/// If not installed, downloads/installs the minimal SDK (without confirmation, just displays progress).
	/// In any case sets <see cref="DotnetExe"/> and <see cref="SdkDir"/>.
	/// Not thread-safe. Call in main thread.
	/// </summary>
	/// <param name="progress">This func will set text like <c>"Downloading minimal SDK, 20%"</c>. Also uses it to cancel when the window closed.</param>
	/// <returns>false if failed to install or canceled.</returns>
	public static async Task<bool> EnsureSdkAsync(TextBlock progress) {
		if (_InitSdk(out bool installMiniSdk)) return true;
		if (!installMiniSdk) return false;
		if (!await _InstallMinimalSDK(progress)) return false;
		return _InitSdk(out _, true);
		
		static async Task<bool> _InstallMinimalSDK(TextBlock progress) {
			var window = Window.GetWindow(progress);
			
			string filename = $"sdk-{Environment.Version.ToString(2)}-{(osVersion.isArm64OS ? "arm64" : "x64")}.7z";
			string url = LA.Shared.LaCloudStorage.GetDownloadUrl("lib", filename); //TODO3: create GitHub release, if will use GitHub
			string dotnetDir = folders.ThisAppBS + "SDK";
			using var dl = new Downloader();
			if (!dl.PrepareDirectory(dotnetDir, failedWarningPrefix: c_errorInstallMinimalSDK)) return false;
			
			CancellationTokenSource cts = new();
			progress.Unloaded += (_, _) => { cts?.Cancel(); };
			bool? ok = await dl.DownloadAndExtract(url, progress, cts.Token, progressText: "Downloading required components", failedWarningPrefix: c_errorInstallMinimalSDK.Replace("to install", "to download"));
			cts = null;
			return ok == true;
		}
		
		//note: the minimal SDK the first time installs 3 extra NuGet packages (16 MB download). The normal SDK doesn't.
		//	It's OK. It's because the minimal SDK doesn't have the `packs` folder. Auto-downloads what's missing.
		//	Also creates empty dir `metadata` in the minimal SDK dir.
	}
	
	/// <summary>
	/// Returns <c>true</c> if the full or minimal .NET SDK is installed (depending on <see cref="AppSettings.minimalSDK"/>).
	/// Sets <see cref="DotnetExe"/> and <see cref="SdkDir"/> (null if returns <c>false</c>).
	/// Not thread-safe. Call in main thread.
	/// </summary>
	public static bool InitSdk() => _InitSdk(out _);
	
	static bool _InitSdk(out bool installMiniSdk, bool afterInstall = false) {
		installMiniSdk = false;
		
		if (!afterInstall) {
			Debug_.PrintIf(!App.IsMainThread);
			if (App.IsPortable) {
				if (_IsFullSdkInstalled()) return true;
				print.warning("This feature in portable mode requires the .NET SDK.", 1);
				return false;
			}
			if (App.Settings.minimalSDK != true) {
				if (_IsFullSdkInstalled()) return true;
				if (App.Settings.minimalSDK == false) {
					(DotnetExe, SdkDir) = (null, null);
					print.warning("This feature requires the .NET SDK. Install it or don't uncheck Options > Other > Use minimal SDK.", 1);
					Debug_.Print(new StackTrace(true));
					return false;
				}
			}
		}
		
		if (s_minimalSdkDir is null) {
			string dotnetDir = folders.ThisAppBS + @"SDK", sdkDir = dotnetDir + @"\sdk", sdkVerDir = null;
			if (filesystem.exists(sdkDir).Directory && !Downloader.IsDirectoryInvalid(dotnetDir)) {
				sdkVerDir = Directory.EnumerateDirectories(sdkDir, Environment.Version.ToString(2) + ".*").FirstOrDefault();
			}
			if (sdkVerDir is null) {
				installMiniSdk = true;
			} else {
				if (sdkVerDir != null && !(_EnsureLink("host") && _EnsureLink("shared"))) sdkVerDir = null; //not just when installing, because the folder may be copied and the links lost
				
				if (sdkVerDir != null) (s_minimalDotnetExe, s_minimalSdkDir) = (dotnetDir + @"\dotnet.exe", sdkVerDir);
			}
		}
		
		DotnetExe = s_minimalDotnetExe;
		SdkDir = s_minimalSdkDir;
		return s_minimalSdkDir != null;
		
		static bool _IsFullSdkInstalled() {
			if (!s_fullSdkDirOnce) {
				if (filesystem.searchPath("dotnet.exe") is string dotnetExe) {
					try {
						if (0 == run.console(out string v, dotnetExe, "--version", curDir: folders.ThisApp)) { //fast. Use `curDir: folders.ThisApp` because it searches for global.json (and SDK version in it) in this and ancestor dirs.
							var dir = Path2.GetDirectory(dotnetExe) + @"\sdk\" + v.Trim();
							if (filesystem.exists(dir).Directory) (s_fullDotnetExe, s_fullSdkDir) = (dotnetExe, dir);
							Debug_.PrintIf(s_fullSdkDir is null, dir);
						}
					}
					catch { }
				}
				s_fullSdkDirOnce = true;
			}
			DotnetExe = s_fullDotnetExe;
			SdkDir = s_fullSdkDir;
			return s_fullSdkDir != null;
		}
		
		static bool _EnsureLink(string name) {
			var link = folders.ThisAppBS + @"SDK\" + name;
			var target = folders.NetRuntime.Path.RxReplace(@"(\\[^\\]+){3}$", "", 1) / name;
			bool linkExists = filesystem.exists(link).IsLink && filesystem.more.isSameFile(target, link);
			if (!linkExists) {
				try { filesystem.more.createSymbolicLink(link, target, CSLink.Junction, deleteOld: true); }
				catch (Exception ex) { print.warning(ex, c_errorInstallMinimalSDK); return false; }
			}
			return true;
		}
		
		//note: the minimal SDK the first time installs 3 extra packages (16 MB download). The normal SDK doesn't.
		//	It's OK. It's because the minimal SDK doesn't have the `packs` folder. Auto-downloads what's missing.
		//	Also creates empty dir `metadata` in the minimal SDK dir.
	}
	static string s_minimalDotnetExe, s_fullDotnetExe, s_minimalSdkDir, s_fullSdkDir;
	static bool s_fullSdkDirOnce;
	const string c_errorInstallMinimalSDK = "<>Failed to install required component (minimal .NET SDK). You can retry, or manually install the full .NET 10 SDK (~300 MB download). See also Options > Other > Use minimal SDK. Issues: https://github.com/qgindi/LibreAutomate/issues.";
	
	/// <summary>
	/// Path of "dotnet.exe" set by <see cref="EnsureSdkAsync"/>. Full or minimal SDK.
	/// </summary>
	public static string DotnetExe { get; private set; }
	
	/// <summary>
	/// Path of the SDK directory with dlls, set by <see cref="EnsureSdkAsync"/>. Full or minimal SDK.
	/// </summary>
	public static string SdkDir { get; private set; }
	
	/// <summary>
	/// Downloads and extracts .NET core and desktop runtimes for specified CPU architecture.
	/// </summary>
	/// <param name="arch">"x64" or "arm64".</param>
	/// <param name="dotnetDir">Extract to this directory. At first deletes this directory.
	/// The layout will be the same as of the shared runtime:
	/// - folder `shared` (both runtimes inside);
	/// - folder `host` (hostfxr.dll deep inside);
	/// </param>
	/// <remarks>
	/// Version = `Environment.Version`.
	/// If already downloaded (in temp dir), just extracts. Deletes old downloaded zip files.
	/// Run in a background thread.
	/// </remarks>
	/// <exception cref="OperationCanceledException">User-canceled.</exception>
	/// <exception cref="Exception">Failed.</exception>
	public static void DownloadNetRuntimes(string arch, string dotnetDir, PrintChannel print) {
		filesystem.delete(dotnetDir);
		
		string version = Environment.Version.ToString();
		
		_ClearOld();
		_DownloadAndExtract(false);
		_DownloadAndExtract(true);
		
		void _DownloadAndExtract(bool desktop) {
			//"https://builds.dotnet.microsoft.com/dotnet/Runtime/9.0.6/dotnet-runtime-9.0.6-win-arm64.zip"
			//"https://builds.dotnet.microsoft.com/dotnet/WindowsDesktop/9.0.6/windowsdesktop-runtime-9.0.6-win-arm64.zip"
			var filename = $"{(desktop ? "windowsdesktop" : "dotnet")}-runtime-{version}-win-{arch}.zip";
			var zip = $@"{folders.ThisAppTemp}\download\{filename}";
			if (!filesystem.exists(zip)) {
				print.it("Downloading " + filename);
				var url = $"https://builds.dotnet.microsoft.com/dotnet/{(desktop ? "WindowsDesktop" : "Runtime")}/{version}/{filename}";
				var r = internet.http.Get(url, dontWait: true);
				if (!r.Download(zip + "~")) throw new OperationCanceledException();
				filesystem.rename(zip + "~", filename);
			}
			
			print.it("Extracting " + filename);
			using var z = ZipFile.OpenRead(zip);
			foreach (var e in z.Entries) {
				var relPath = e.FullName;
				if (!relPath.Contains('/')) continue;
				var s = dotnetDir + "\\" + relPath;
				filesystem.createDirectoryFor(s);
				e.ExtractToFile(s, overwrite: true);
			}
		}
		
		void _ClearOld() {
			try {
				var rx = new regexp(@"(?i)^(?:dotnet|windowsdesktop)-runtime-(.+?)-.+\.zip$");
				foreach (var f in filesystem.list(folders.ThisAppTemp + "download").Files) {
					if (!rx.Match(f.Name, out var m)) continue;
					if (m[1].Value.Eqi(version)) continue;
					Api.DeleteFile(f);
				}
			}
			catch { }
		}
	}
}
