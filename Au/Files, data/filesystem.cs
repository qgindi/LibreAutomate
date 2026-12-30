using Microsoft.Win32;

namespace Au;

/// <summary>
/// File and directory functions. Copy, move, delete, find, get properties, enumerate, create directory, load/save, etc.
/// </summary>
/// <remarks>
/// Also you can use .NET file system classes, such as <see cref="File"/> and <see cref="Directory"/>. This class has something they don't, for example environment variables in path, safer load/save, get multiple properties in single call, copy directories.
/// 
/// Most functions support only full path, because using the current directory is unsafe. They throw <see cref="ArgumentException"/> if passed a filename or relative path.
/// Most functions support extended-length paths (longer than 259), even without prefix <c>@"\\?\"</c> etc. They call <see cref="Path2.PrefixLongPath"/> if need.
/// 
/// Disk drives like <c>@"C:\"</c> or <c>"C:"</c> are directories too.
/// </remarks>
public static partial class filesystem {
	#region exists, attributes, properties
	
	/// <summary>
	/// Gets file or directory attributes as <see cref="FAttr"/> that tells whether it exists, is directory, is link.
	/// </summary>
	/// <param name="path">Full path. Supports <c>@"\.."</c> etc. Supports environment variables (see <see cref="Path2.Expand"/>).</param>
	/// <remarks>
	/// Supports <see cref="lastError"/>.
	/// For file system links gets attributes of the link, not of the target; does not care whether its target exists.
	/// Always returns <c>false</c> if <c>path</c> is relative; use <see cref="Path.GetFullPath"/>.
	/// </remarks>
	/// <example>
	/// <code><![CDATA[
	/// var path = @"C:\Test\test.txt";
	/// if (filesystem.exists(path)) print.it("exists");
	/// if (filesystem.exists(path).File) print.it("exists as file");
	/// if (filesystem.exists(path).Directory) print.it("exists as directory");
	/// if (filesystem.exists(path) is FAttr { File: true, IsReadonly: false }) print.it("exists as file and isn't readonly");
	/// switch (filesystem.exists(path)) {
	/// case 0: print.it("doesn't exist"); break;
	/// case 1: print.it("file"); break;
	/// case 2: print.it("directory"); break;
	/// }
	/// ]]></code>
	/// </example>
	public static FAttr exists(string path)
		=> FileInfo_.Exists(path);
	
	///
	[ObsoleteInDebug, EditorBrowsable(EditorBrowsableState.Never)] //now useRawPath is a bad name, because normalizes path in any case, just does not check full path
	public static FAttr exists(string path, bool useRawPath)
		=> FileInfo_.Exists(path);
	
	/// <summary>
	/// Gets file or directory attributes, size and times.
	/// </summary>
	/// <returns><c>false</c> if the file/directory does not exist or if failed (rare). Can fail if access denied.</returns>
	/// <param name="path">Full path. Supports <c>@"\.."</c> etc. Supports environment variables (see <see cref="Path2.Expand"/>).</param>
	/// <param name="properties">Result.</param>
	/// <exception cref="ArgumentException">Not full path.</exception>
	/// <remarks>
	/// Calls API <ms>GetFileAttributesEx</ms>. Supports <see cref="lastError"/>.
	/// For filesystem links, gets properties of the link, not of its target.
	/// You can also get these properties with <see cref="list"/>.
	/// </remarks>
	public static bool getProperties(string path, out FileProperties properties) {
		bool ok = FileInfo_.GetProps(path, out var t, true);
		properties = t.ToFileProperties(ok);
		return ok;
	}
	
	///
	[ObsoleteInDebug, EditorBrowsable(EditorBrowsableState.Never)]
	public static bool getProperties(string path, out FileProperties properties, FAFlags flags) {
		bool ok = FileInfo_.GetProps(path, out var t, !flags.Has(FAFlags.UseRawPath));
		properties = t.ToFileProperties(ok);
		if (ok || flags.Has(FAFlags.DontThrow) || lastError.IsFileNotFoundOrNotReady_(lastError.code)) return ok;
		throw new AuException(0, $"*get file properties: '{path}'.");
	}
	
	/// <summary>
	/// Gets file or directory attributes.
	/// </summary>
	/// <returns><c>false</c> if the file/directory does not exist or if failed (rare). Can fail if access denied.</returns>
	/// <param name="path">Full path. Supports <c>@"\.."</c> etc. Supports environment variables (see <see cref="Path2.Expand"/>).</param>
	/// <param name="attributes">Result. If failed: -1 if access denied, else 0.</param>
	/// <exception cref="ArgumentException">Not full path.</exception>
	/// <remarks>
	/// Calls API <ms>GetFileAttributes</ms>. Supports <see cref="lastError"/>.
	/// For filesystem links, gets attributes of the link, not of its target.
	/// </remarks>
	public static bool getAttributes(string path, out FileAttributes attributes)
		=> FileInfo_.GetAttributes(path, out attributes, true);
	
	///
	[ObsoleteInDebug, EditorBrowsable(EditorBrowsableState.Never)]
	public static bool getAttributes(string path, out FileAttributes attributes, FAFlags flags) {
		if (FileInfo_.GetAttributes(path, out attributes, checkFullPath: !flags.Has(FAFlags.UseRawPath))) return true;
		if (flags.Has(FAFlags.DontThrow) || lastError.IsFileNotFoundOrNotReady_(lastError.code)) return false;
		throw new AuException(0, $"*get file attributes: '{path}'.");
	}
	
	/// <summary>
	/// Sets file or directory attributes.
	/// </summary>
	/// <returns><c>false</c> if the file/directory does not exist or if failed to set attributes.</returns>
	/// <param name="path">Full path. Supports <c>@"\.."</c> etc. Supports environment variables (see <see cref="Path2.Expand"/>).</param>
	/// <param name="attributes">Attributes to set, add or remove.</param>
	/// <param name="add"><c>null</c> (default) - set; <c>true</c> - add; <c>false</c> - remove.</param>
	/// <exception cref="ArgumentException">Not full path.</exception>
	/// <remarks>
	/// Calls API <ms>SetFileAttributes</ms>. Supports <see cref="lastError"/>.
	/// For filesystem links, sets attributes of the link, not of its target.
	/// </remarks>
	public static bool setAttributes(string path, FileAttributes attributes, bool? add = null) {
		path = Path2.NormalizeMinimally_(path);
		var a = attributes;
		if (add != null) {
			if (!Api.GetFileAttributes(path, out var v)) return false;
			if (add.Value) a = v | attributes; else a = v & ~attributes;
			if (a == attributes) return true;
		}
		return Api.SetFileAttributes(path, a);
	}
	
	///
	[ObsoleteInDebug, EditorBrowsable(EditorBrowsableState.Never)]
	[OverloadResolutionPriority(-1)]
	public static bool setAttributes(string path, FileAttributes attributes, bool? add = null, FAFlags flags = 0)
		=> setAttributes(path, attributes, add);
	//note: applying flags makes no sense, because most callers didn't use flags, therefore now is called the new overload directly.
	//	The breaking changes are not important:
	//	- Without flag DontThrow would throw if failed. This func is rarely used, and rarely fails.
	//	- Flag UseRawPath would allow relative path. But it's just an undocumented side effect, not the purpose of the flag. With this library nobody should use relative paths.
	
	#endregion
	
	#region list, search
	
	/// <summary>
	/// Use this method to enumerate files and/or directories and get their paths and other properties.
	/// <para/>
	/// Use like <c>foreach (var f in filesystem.list(@"C:\path").Files) { print.it(f, f.Size); }</c>.
	/// </summary>
	/// <param name="directory">Directory path. Must be full path.</param>
	/// <param name="filter">
	/// Can be used to specify what to include or/and exclude. Glob patterns must be relative to <i>directory</i>.
	/// <br/>• Example: <c>new(["*.txt", "**/*.cs"], ["notThisDir/", "**/*.tmp"])</c>.
	/// <br/>• Example: <c>new("*.txt|**/*.cs", "notThisDir/|**/*.tmp")</c>.
	/// <br/>• Example: <c>"*.txt|**/*.cs||notThisDir/|**/*.tmp"</c>.
	/// <br/>• Example: <c>new() { DirectoryFilter = e => e.Name.Like("abc*") }</c>.
	/// </param>
	/// <param name="flags">Specifies whether to enumerate subdirectories too, enumerate link targets, ignore inaccessible directories (avoid exceptions), skip hidden files.</param>
	/// <returns>An object that performs the enumeration when a method or property is called.</returns>
	/// <exception cref="ArgumentException">Not full path.</exception>
	public static FLQuery list(string directory, PathFilter filter = null, FLFlags flags = 0) => new(directory, filter, flags);
	
	/// <summary>
	/// Finds file or directory and returns full path.
	/// </summary>
	/// <returns><c>null</c> if not found.</returns>
	/// <remarks>
	/// If the <i>path</i> argument is full path, calls <see cref="exists"/> and returns normalized path if exists, <c>null</c> if not.
	/// Else searches in these places:
	/// 1. <i>dirs</i>, if used.
	/// 2. <see cref="folders.ThisApp"/>.
	/// 3. Calls API <ms>SearchPath</ms>, which searches in the process directory, Windows system directories, current directory, <c>PATH</c> environment variable. The search order depends on API <ms>SetSearchPathMode</ms> or registry settings.
	/// 4. If <i>path</i> ends with <c>".exe"</c>, tries to get path from registry "App Paths" keys.
	/// </remarks>
	/// <param name="path">Full or relative path or just filename with extension. Supports network paths too.</param>
	/// <param name="dirs">0 or more directories where to search.</param>
	public static string searchPath(string path, params string[] dirs) {
		if (path.NE()) return null;
		
		if (Path2.IsFullPathExpand(path, out string s, strict: false)) {
			if (exists(s)) return Path2.NormalizeFullPath_(s, noExpandEV: true);
			return null;
		}
		
		if (dirs != null) {
			foreach (var d in dirs) {
				if (!Path2.IsFullPathExpand(d, out s)) continue;
				s /= path;
				if (exists(s)) return Path2.NormalizeFullPath_(s, noExpandEV: true);
			}
		}
		
		s = folders.ThisApp + path;
		if (exists(s)) return Path2.NormalizeFullPath_(s, noExpandEV: true);
		
		if ((s = Api.SearchPath(null, path)) != null) return s;
		
		if (path.Ends(".exe", true) && path.FindAny(@"\/") < 0) {
			try {
				s = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\App Paths\" + path, "", null) as string
					?? Registry.GetValue(@"HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\App Paths\" + path, "", null) as string;
				if (s != null) {
					s = _PreparePath(s.Trim('"'));
					if (exists(s)) return s;
				}
			}
			catch (Exception ex) { Debug_.Print(ex); }
		}
		
		//maybe PATH env var changed since this or parent process started
		//rejected. LA updates at startup an on WM_SETTINGCHANGE, and that's enough.
		//if (more.UpdatePathEnvVar_())
		//	if ((s = Api.SearchPath(null, path)) != null) return s;
		
		return null;
	}
	//TODO2: add overload with flags to ignore current directory etc.
	
	#endregion
	
	#region delete
	
	/// <summary>
	/// Deletes file or directory if exists.
	/// </summary>
	/// <returns><c>true</c> if deleted, <c>false</c> if failed (with flag <c>CanFail</c>), <c>null</c> if did not exist.</returns>
	/// <param name="path">Full path.</param>
	/// <param name="flags"></param>
	/// <exception cref="ArgumentException"><i>path</i> is not full path (see <see cref="Path2.IsFullPath"/>).</exception>
	/// <exception cref="AuException">Failed.</exception>
	/// <remarks>
	/// Does nothing if it does not exist (no exception).
	/// If link (symbolic link, junction etc), deletes the link, not the target. //TODO: test shell
	/// If directory, also deletes all its files and subdirectories. If fails to delete some, tries to delete as many as possible.
	/// Deletes read-only files too.
	/// Does not show any message boxes etc (confirmation, error, UAC consent, progress).
	/// 
	/// Some reasons why this function can fail:
	/// 1. The file is open (in any process). Or a file in the directory is open.
	/// 2. This process does not have security permissions to access or delete the file or directory or some of its descendants.
	/// 3. The directory is (or contains) the "current directory" (in any process).
	/// </remarks>
	public static bool? delete(string path, FDFlags flags = 0)
		=> _Delete(_PreparePath(path), flags);
	
	/// <summary>
	/// Deletes multiple files or/and directories.
	/// </summary>
	/// <returns><c>true</c> if deleted all, <c>false</c> if failed to delete all or some (with flag <c>CanFail</c>), <c>null</c> if none existed.</returns>
	/// <param name="paths">string array, <c>List</c> or other collection. Full paths.</param>
	/// <param name="flags"></param>
	/// <exception cref="ArgumentException"><i>path</i> is not full path (see <see cref="Path2.IsFullPath"/>).</exception>
	/// <exception cref="AggregateException">Failed to delete all or some items. The exception object contains one <see cref="AuException"/> for each failed-to-delete item.</exception>
	/// <remarks>
	/// If fails to delete some items specified in the list, deletes as many as possible.
	/// </remarks>
	public static bool? delete(IEnumerable<string> paths, FDFlags flags = 0) {
		if (flags.Has(FDFlags.RecycleBin)) {
			var a = new List<string>();
			foreach (var v in paths) {
				var s = _PreparePath(v);
				if (exists(s)) a.Add(s);
			}
			if (a.Count == 0) return null;
			if (_DeleteShell(null, true, a)) return true;
			Debug_.Print("_DeleteShell failed");
			//if (flags.Has(FDFlags.CanFail)) return false; //no, the shell API does not try to delete other items if fails to delete some
			//flags &= ~FDFlags.RecycleBin; //no
		}
		
		bool? R = null;
		if (flags.Has(FDFlags.CanFail)) {
			foreach (var v in paths) {
				switch (delete(v, flags)) {
				case true: R ??= true; break;
				case false: R = false; break;
				}
			}
			return R;
		} else {
			List<Exception> ae = null;
			foreach (var v in paths) {
				try { if (delete(v, flags) == true) R = true; }
				catch (AuException e1) { (ae ??= new()).Add(e1); }
			}
			return ae == null ? R : throw new AggregateException("Failed to delete.", ae);
		}
	}
	
	/// <summary>
	/// note: path must be normalized.
	/// </summary>
	static bool? _Delete(string path, FDFlags flags = 0) {
		Debug.Assert(!Path2.NeedLongPathPrefix_(path));
		
		bool canFail = flags.Has(FDFlags.CanFail);
		
		FAttr attr = exists(path);
		if (!attr.Exists) return null;
		if (attr.Unknown) return canFail ? false : throw new AuException(0, $"*delete: '{path}'.");
		
		if (flags.Has(FDFlags.RecycleBin)) {
			if (_DeleteShell(path, true)) return true;
			if (canFail) return false;
			Debug_.Print("_DeleteShell failed: " + path);
		}
		
		int ec = 0;
		if (attr.Directory && !attr.IsLink) {
			var a = list(path, null, FLFlags.Recurse | FLFlags.IgnoreInaccessible).All;
			//print.it(a);
			for (int i = a.Length; --i >= 0;) { //directories always are before their files, and will be empty when deleting in reverse
				var f = a[i];
				var path2 = f.LongPath_;
				if (f.Attributes.Has(FileAttributes.ReadOnly)) Api.SetFileAttributes(path2, f.Attributes & ~FileAttributes.ReadOnly);
				_DeleteL(path2, f.IsDirectory, canFail); //delete as many as possible
			}
			ec = _DeleteL(path, true, canFail);
			if (ec == 0) {
				//notify shell. Else, if it was open in Explorer, it shows an error message box.
				//Info: .NET does not notify; SHFileOperation does.
				more.notifyShell(SCNEvent.RMDIR, path);
				return true;
			}
			if (!canFail) {
				Debug_.Print("Using _DeleteShell: " + path);
				if (_DeleteShell(path, false)) return true;
			}
		} else {
			ec = _DeleteL(path, attr.Directory, canFail);
			if (ec == 0) return true;
		}
		
		if (exists(path)) return canFail ? false : throw new AuException(ec, $"*delete: '{path}'.");
		return true;
		
		//info:
		//RemoveDirectory fails if not empty.
		//Directory.Delete fails if a descendant is read-only, etc.
		//Also both fail if a [now deleted] subfolder containing files was open in Explorer. Workaround: sleep/retry.
		//_DeleteShell usually does not have these problems. But it is very slow.
		//But all fail if it is current directory in any process. If in current process, _DeleteShell succeeds; it makes current directory = its parent.
	}
	
	static int _DeleteL(string path, bool dir, bool canFail = false) {
		Debug.Assert(!Path2.NeedLongPathPrefix_(path));
		
		//print.it(dir, path);
		if (dir ? Api.RemoveDirectory(path) : Api.DeleteFile(path)) return 0;
		var ec = lastError.code;
		if (ec == Api.ERROR_ACCESS_DENIED) {
			if (Api.GetFileAttributes(path, out var a) && a.Has(FileAttributes.ReadOnly)) {
				Api.SetFileAttributes(path, a & ~FileAttributes.ReadOnly);
				if (dir ? Api.RemoveDirectory(path) : Api.DeleteFile(path)) return 0;
				ec = lastError.code;
			}
		}
		if (!canFail) {
			for (int i = 1; (ec is Api.ERROR_SHARING_VIOLATION or Api.ERROR_LOCK_VIOLATION or Api.ERROR_DIR_NOT_EMPTY) && i <= 12; i++) {
				//ERROR_DIR_NOT_EMPTY: see comments above about Explorer. Also fails in other cases, eg when a file was opened in a web browser.
				Debug_.PrintIf(i > 1, (ec == Api.ERROR_DIR_NOT_EMPTY ? "ERROR_DIR_NOT_EMPTY when empty. Retry " : "ERROR_SHARING_VIOLATION. Retry ") + i.ToString());
				Thread.Sleep(i * 10);
				if (dir ? Api.RemoveDirectory(path) : Api.DeleteFile(path)) return 0;
				ec = lastError.code;
			}
		}
		if (ec is Api.ERROR_FILE_NOT_FOUND or Api.ERROR_PATH_NOT_FOUND) return 0;
		Debug_.Print("_DeleteL failed. " + lastError.messageFor(ec) + "  " + path
			+ (dir ? ("   Children: " + string.Join(" | ", list(path).AllNames)) : null));
		return ec;
		
		//never mind: .NET also calls DeleteVolumeMountPoint if it is a mount point. Somehow only for recursed dirs.
		//	But I did not find in MSDN doc that need to do it before calling removedirectory. I think OS should unmount automatically.
		//	Tested on Win10, works without unmounting explicitly. Even Explorer updates its current folder without notification.
	}
	
	static bool _DeleteShell(string path, bool recycle, List<string> a = null) {
		if (a != null) path = string.Join("\0", a.Select(o => _PrepareShortPath(o)));
		else path = _PrepareShortPath(path);
		
		var x = new Api.SHFILEOPSTRUCT() { wFunc = Api.FO_DELETE };
		uint f = Api.FOF_NO_UI | Api.FOF_NORECURSION; //info: FOF_NO_UI includes 4 flags - noerrorui, silent, noconfirm, noconfirmmkdir
		if (recycle) f |= Api.FOF_ALLOWUNDO; else f |= Api.FOF_NO_CONNECTED_ELEMENTS;
		x.fFlags = (ushort)f;
		x.pFrom = path + "\0";
		x.hwnd = wnd.getwnd.root;
		
		//Call SHFileOperation in another thread. Because it pumps messages, including WM_PAINT and WM_TIMER, which causes random bugs. Also it's better to always call it in a STA thread.
		//	However .NET wait methods pump messages too, although less. To reproduce, try to delete eg 10 files.
		//int r = Api.SHFileOperation(x);
		//int r = Task.Run(() => Api.SHFileOperation(x)).Result_(); //slower
		run.thread(() => { Api.SHFileOperation(x); }).Join();
		
		//note: don't use a blocking wait (eg wait.forHandle). Sometimes hangs. Probably SHFileOperation sends messages to this thread. To repro, lock a file in the directory being deleted.
		//using var wh = run.thread(out _, out _, () => { Api.SHFileOperation(x); });
		//wait.forHandle(0, 0, wh.DangerousGetHandle());
		
		//if(r != 0 || x.fAnyOperationsAborted) return false; //do not use fAnyOperationsAborted, it can be true even if finished to delete. Also, I guess it cannot be aborted because there is no UI, because we use FOF_SILENT to avoid deactivating the active window even when the UI is not displayed.
		//if(r != 0) return false; //after all, I don't trust this too
		//in some cases API returns 0 but does not delete. For example when path too long.
		if (a == null) {
			if (exists(path)) return false;
		} else {
			foreach (var v in a) if (exists(v)) return false;
		}
		return true;
		
		//Also tested IFileOperation, but it is even slower.
		
		//Unsuccessfully tried to add flag 'if cannot use Recycle Bin, show a Yes|No message box and delete or fail'.
		//	FOF_WANTNUKEWARNING does not work as it should, eg is ignored when the file is in a flash drive.
		//	It works only without FOF_NOCONFIRMATION, but then always shows confirmation if not disabled in RB Properties.
		
		static string _PrepareShortPath(string s) {
			s = Path2.RemoveLongPathPrefix(s);
			//if (s.Length > Path2.MaxSafeFilePathLength) {
			//	//tested GetShortPathName. Deleting works (tested only on Win11), but moving fails anyway. Also short filenames unavailable on ReFS etc.
			//	//	Another workaround - create a junction. Not tested.
			//}
			if (wildex.hasWildcardChars(s)) throw new ArgumentException("*? not supported.");
			return s;
		}
	}
	
	/// <summary>
	/// Creates new directory if does not exists.
	/// If need, creates missing parent/ancestor directories.
	/// </summary>
	/// <returns><c>true</c> if created new directory, <c>false</c> if the directory already exists. Throws exception if failed.</returns>
	/// <param name="path">Path of new directory.</param>
	/// <param name="templateDirectory">Optional path of a template directory from which to copy some properties. See API <ms>CreateDirectoryEx</ms>. Ignored if it's a reparse point.</param>
	/// <exception cref="ArgumentException">Not full path.</exception>
	/// <exception cref="AuException">Failed.</exception>
	/// <remarks>
	/// If the directory already exists, this function does nothing, and returns <c>false</c>.
	/// Else it creates missing parent/ancestor directories and the specified directory.
	/// To create the specified directory, calls API <ms>CreateDirectory</ms> or <ms>CreateDirectoryEx</ms> (if <i>templateDirectory</i> is not <c>null</c> and it's not a reparse point).
	/// </remarks>
	public static bool createDirectory(string path, string templateDirectory = null) {
		return _CreateDirectory(path, templateDirectory: templateDirectory);
	}
	
	/// <summary>
	/// Creates parent directory for a new file, if does not exist.
	/// The same as <see cref="createDirectory"/>, just removes filename from <i>filePath</i>.
	/// </summary>
	/// <returns><c>true</c> if created new directory, <c>false</c> if the directory already exists. Throws exception if failed.</returns>
	/// <param name="filePath">Path of new file.</param>
	/// <exception cref="ArgumentException">Not full path. No filename.</exception>
	/// <exception cref="AuException">Failed.</exception>
	/// <example>
	/// <code><![CDATA[
	/// string path = @"D:\Test\new\test.txt";
	/// filesystem.createDirectoryFor(path);
	/// File.WriteAllText(path, "text"); //would fail if directory @"D:\Test\new" does not exist
	/// ]]></code>
	/// </example>
	public static bool createDirectoryFor(string filePath)
		=> _CreateDirectoryFor(_PreparePath(filePath));
	
	/// <summary>
	/// Same as <see cref="createDirectoryFor"/>, but <i>filePath</i> must be prepared (<c>_PreparePath</c> or normalize).
	/// </summary>
	/// <exception cref="AuException"></exception>
	static bool _CreateDirectoryFor(string filePath) {
		var path = _RemoveFilename(filePath);
		return _CreateDirectory(path, pathIsPrepared: true);
	}
	
	/// <summary>
	/// If directory does not exist, creates it and its missing ancestors.
	/// </summary>
	/// <param name="path"></param>
	/// <param name="pathIsPrepared">Don't call <c>_PreparePath(path)</c>.</param>
	/// <param name="templateDirectory">If used, calls <c>CreateDirectoryEx</c>. If not null or fails, calls <c>CreateDirectory</c>.</param>
	/// <param name="templatePathIsPrepared">Don't call <c>_PreparePath(templateDirectory)</c>.</param>
	/// <returns>true if created, false if exists.</returns>
	/// <exception cref="AuException"></exception>
	static bool _CreateDirectory(string path, bool pathIsPrepared = false, string templateDirectory = null, bool templatePathIsPrepared = false) {
		if (exists(path).Directory) return false;
		if (!pathIsPrepared) path = _PreparePath(path);
		if (templateDirectory != null && !templatePathIsPrepared) templateDirectory = _PreparePath(templateDirectory);
		
		var stack = new Stack<string>();
		var s = path;
		do {
			stack.Push(s);
			s = _RemoveFilename(s, true);
			if (s == null) throw new AuException($@"*create directory '{path}'. Drive not found.");
		} while (!exists(s).Directory);
		
		while (stack.Count > 0) {
			_CreateDirectoryLL(stack.Pop(), stack.Count == 0 ? templateDirectory : null);
		}
		return true;
	}
	
	/// <summary>
	/// Used by <c>_CopyDirectory</c>.
	/// Creates missing ancestor directories of <i>path2</i>.
	/// Uses <c>CreateDirectoryEx</c> with templates from corresponding ancestors of <i>path1</i>.
	/// </summary>
	/// <param name="path1">Source.</param>
	/// <param name="path2">Destination.</param>
	/// <param name="maxLevels">Number of directory separators in relative path.</param>
	/// <exception cref="AuException"></exception>
	static void _CreateDirectoryForCopy(string path1, string path2, int maxLevels) {
		Stack<(string, string)> stack = null;
		while (maxLevels-- > 0) {
			path2 = _RemoveFilename(path2, true);
			if (exists(path2).Directory) break;
			path1 = _RemoveFilename(path1, true);
			(stack ??= []).Push((path2, path1));
		}
		
		while (stack?.Count > 0) {
			var (p1, p2) = stack.Pop();
			_CreateDirectoryLL(p1, p2);
		}
	}
	
	/// <summary>
	/// Calls <c>CreateDirectoryEx</c> if <i>templateDirectory</i> not null and exists not as reparse point.
	/// Calls <c>CreateDirectory</c> if <c>CreateDirectoryEx</c> failed or not called.
	/// Does not do anything else (prepare paths, create missing ancestors, check whether already exists).
	/// </summary>
	/// <exception cref="AuException">Failed.</exception>
	static bool _CreateDirectoryLL(string path, string templateDirectory = null, bool noException = false) {
		//if (exists(path, true).Directory) return true; //no, callers call this func only if does not exist, or the code below checks it
		
		for (int i = 0; i < 5; i++) {
			if (i > 0) Thread.Sleep(i * 10);
			
			if (templateDirectory != null && Api.GetFileAttributes(templateDirectory, out var attr) && !attr.Has(FileAttributes.ReparsePoint)) {
				if (Api.CreateDirectoryEx(templateDirectory, path)) return true;
			}
			if (Api.CreateDirectory(path)) return true;
			
			int ec = lastError.code;
			if (ec == Api.ERROR_ALREADY_EXISTS) {
				if (exists(path).Directory) return true;
				lastError.code = ec;
			}
			
			if (ec != Api.ERROR_ACCESS_DENIED) break;
		}
		
		if (noException) return false;
		throw new AuException(0, $@"*create directory '{path}'");
	}
	
	#endregion
	
	#region load, save, wait locked
	
	/// <summary>
	/// This function can be used to safely open a file that may be temporarily locked (used by another process or thread). Waits while the file is locked.
	/// </summary>
	/// <returns>The return value of the lambda <i>f</i>.</returns>
	/// <param name="f">Lambda that calls a function that creates, opens or opens/reads/closes a file.</param>
	/// <param name="millisecondsTimeout">Wait max this number of milliseconds. Can be <see cref="Timeout.Infinite"/> (-1).</param>
	/// <exception cref="ArgumentOutOfRangeException"><i>millisecondsTimeout</i> less than -1.</exception>
	/// <exception cref="Exception">Exceptions thrown by the called function.</exception>
	/// <remarks>
	/// Calls the lambda and handles <see cref="IOException"/>. If the exception indicates that the file is locked, waits and retries in loop.
	/// </remarks>
	/// <example>
	/// <code><![CDATA[
	/// var s1 = File.ReadAllText(file); //unsafe. Exception if the file is locked.
	/// 
	/// var s2 = filesystem.waitIfLocked(() => File.ReadAllText(file)); //safe. Waits while the file is locked.
	/// 
	/// using(var f = filesystem.waitIfLocked(() => File.OpenText(file))) { //safe. Waits while the file is locked.
	/// 	var s3 = f.ReadToEnd();
	/// }
	/// 
	/// using(var f = filesystem.waitIfLocked(() => File.Create(file))) { //safe. Waits while the file is locked.
	/// 	f.WriteByte(1);
	/// }
	/// ]]></code>
	/// </example>
	public static T waitIfLocked<T>(Func<T> f, int millisecondsTimeout = 2000) {
		var w = new _LockedWaiter(millisecondsTimeout);
		g1:
		try { return f(); }
		catch (IOException e) when (w.ExceptionFilter(e)) { w.Sleep(); goto g1; }
	}
	
	/// <returns></returns>
	/// <example>
	/// <code><![CDATA[
	/// File.WriteAllText(file, "TEXT"); //unsafe. Exception if the file is locked.
	/// 
	/// filesystem.waitIfLocked(() => File.WriteAllText(file, "TEXT")); //safe. Waits while the file is locked.
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="waitIfLocked{T}(Func{T}, int)"/>
	public static void waitIfLocked(Action f, int millisecondsTimeout = 2000) {
		var w = new _LockedWaiter(millisecondsTimeout);
		g1:
		try { f(); }
		catch (IOException e) when (w.ExceptionFilter(e)) { w.Sleep(); goto g1; }
	}
	
	struct _LockedWaiter {
		int _timeout;
		long _t0;
		
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public _LockedWaiter(int millisecondsTimeout) {
			if (millisecondsTimeout < -1) throw new ArgumentOutOfRangeException();
			_timeout = millisecondsTimeout;
			_t0 = perf.ms;
		}
		
		public bool ExceptionFilter(IOException e) => ExceptionFilter(e.HResult & 0xffff);
		
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public bool ExceptionFilter(int ec) {
			//print.it((uint)ec);
			switch (ec) {
			case Api.ERROR_SHARING_VIOLATION:
			case Api.ERROR_LOCK_VIOLATION:
			case Api.ERROR_USER_MAPPED_FILE:
			case Api.ERROR_UNABLE_TO_REMOVE_REPLACED: //ReplaceFile or File.Replace
				return _timeout < 0 || perf.ms - _t0 < _timeout;
			default: return false;
			}
		}
		
		public void Sleep() => Thread.Sleep(15);
	}
	
	/// <summary>
	/// Loads text file in a safer way.
	/// Uses <see cref="File.ReadAllText"/> and <see cref="waitIfLocked{T}(Func{T}, int)"/>.
	/// </summary>
	/// <param name="file">File. Must be full path. Can contain environment variables etc, see <see cref="Path2.Expand"/>.</param>
	/// <param name="encoding">Text encoding in file (if there is no BOM). Default UTF-8.</param>
	/// <param name="lockedWaitMS">If cannot open the file because it is opened by another process etc, wait max this number of milliseconds. Can be <see cref="Timeout.Infinite"/> (-1).</param>
	/// <param name="missingWaitMS">If the file initially does not exist, wait max this number of milliseconds until exists. Can be <see cref="Timeout.Infinite"/> (-1).</param>
	/// <exception cref="ArgumentException">Not full path.</exception>
	/// <exception cref="ArgumentOutOfRangeException">A timeout is less than -1.</exception>
	/// <exception cref="TimeoutException"><i>missingWaitMS</i> is > 0 and the file still does not exist after waiting.</exception>
	/// <exception cref="Exception">Exceptions of <see cref="File.ReadAllText"/>.</exception>
	public static string loadText(string file, Encoding encoding = null, int lockedWaitMS = 2000, int missingWaitMS = 0) {
		file = _LoadIntro(file, missingWaitMS);
		return waitIfLocked(() => encoding == null ? File.ReadAllText(file) : File.ReadAllText(file, encoding), lockedWaitMS);
	}
	
	static string _LoadIntro(string file, int ms) {
		file = Path2.NormalizeMinimally_(file);
		if (ms != 0) {
			double t = ms > 0 ? ms / 1000d : ms == -1 ? 0d : throw new ArgumentOutOfRangeException();
			wait.until(t, () => exists(file));
		}
		return file;
	}
	
	/// <summary>
	/// Loads file in a safer way.
	/// Uses <see cref="File.ReadAllBytes(string)"/> and <see cref="waitIfLocked{T}(Func{T}, int)"/>.
	/// </summary>
	/// <param name="file">File. Must be full path. Can contain environment variables etc, see <see cref="Path2.Expand"/>.</param>
	/// <param name="lockedWaitMS">If cannot open the file because it is opened by another process etc, wait max this number of milliseconds. Can be <see cref="Timeout.Infinite"/> (-1).</param>
	/// <param name="missingWaitMS">If the file initially does not exist, wait max this number of milliseconds until exists. Can be <see cref="Timeout.Infinite"/> (-1).</param>
	/// <exception cref="ArgumentException">Not full path.</exception>
	/// <exception cref="ArgumentOutOfRangeException">A timeout is less than -1.</exception>
	/// <exception cref="TimeoutException"><i>missingWaitMS</i> is > 0 and the file still does not exist after waiting.</exception>
	/// <exception cref="Exception">Exceptions of <see cref="File.ReadAllBytes(string)"/>.</exception>
	public static byte[] loadBytes(string file, int lockedWaitMS = 2000, int missingWaitMS = 0) {
		file = _LoadIntro(file, missingWaitMS);
		return waitIfLocked(() => File.ReadAllBytes(file), lockedWaitMS);
	}
	
	/// <summary>
	/// Loads file in a safer way.
	/// Uses <see cref="File.OpenRead(string)"/> and <see cref="waitIfLocked{T}(Func{T}, int)"/>.
	/// </summary>
	/// <param name="file">File. Must be full path. Can contain environment variables etc, see <see cref="Path2.Expand"/>.</param>
	/// <param name="lockedWaitMS">If cannot open the file because it is opened by another process etc, wait max this number of milliseconds. Can be <see cref="Timeout.Infinite"/> (-1).</param>
	/// <param name="missingWaitMS">If the file initially does not exist, wait max this number of milliseconds until exists. Can be <see cref="Timeout.Infinite"/> (-1).</param>
	/// <exception cref="ArgumentException">Not full path.</exception>
	/// <exception cref="ArgumentOutOfRangeException">A timeout is less than -1.</exception>
	/// <exception cref="TimeoutException"><i>missingWaitMS</i> is > 0 and the file still does not exist after waiting.</exception>
	/// <exception cref="Exception">Exceptions of <see cref="File.OpenRead(string)"/>.</exception>
	public static FileStream loadStream(string file, int lockedWaitMS = 2000, int missingWaitMS = 0) {
		file = _LoadIntro(file, missingWaitMS);
		return waitIfLocked(() => File.OpenRead(file), lockedWaitMS);
	}
	
	/// <summary>
	/// Writes any data to a file in a safe way, using a callback function.
	/// </summary>
	/// <param name="file">
	/// File. Must be full path. Can contain environment variables etc, see <see cref="Path2.Expand"/>.
	/// If the file exists, this function overwrites it. If the directory does not exist, this function creates it.
	/// </param>
	/// <param name="writer">
	/// Callback function (lambda etc) that creates/writes/closes a temporary file. Its parameter is the full path of the temporary file, which normally does not exist.
	/// May be called multiple times, because this function retries if the file is locked or if the directory does not exist (if <i>writer</i> throws <see cref="DirectoryNotFoundException"/> exception).
	/// </param>
	/// <param name="backup">Create backup file named <i>file</i> + <c>"~backup"</c>.</param>
	/// <param name="tempDirectory">
	/// Directory for backup file and temporary file. If <c>null</c> or <c>""</c> - <i>file</i>'s directory. Can contain environment variables etc.
	/// Must be in the same drive as <i>file</i>. If the directory does not exist, this function creates it.</param>
	/// <param name="lockedWaitMS">If cannot open the file because it is opened by another process etc, wait max this number of milliseconds. Can be <see cref="Timeout.Infinite"/> (-1).</param>
	/// <exception cref="ArgumentException">Invalid <i>file</i> (eg not full path) or <i>lockedWaitMS</i> (less than -1).</exception>
	/// <exception cref="IOException">Failed to replace file.</exception>
	/// <exception cref="Exception">Exceptions of the function that actually writes data.</exception>
	/// <remarks>
	/// The file-write functions provided by .NET and Windows API are less reliable, because:
	/// 1. Fails if the file is temporarily open by another process or thread without sharing.
	/// 2. Can corrupt file data. If this thread, process, PC or disk dies while writing, may write only part of data or just make empty file. Usually it happens when PC is turned off incorrectly.
	/// 
	/// To protect from 1, this functions waits/retries if the file is temporarily open/locked, like <see cref="waitIfLocked"/>.
	/// To protect from 2, this function writes to a temporary file and renames/replaces the specified file using API <ms>ReplaceFile</ms>. Although not completely atomic, it ensures that file data is not corrupt; if cannot write all data, does not change existing file data.
	/// Also this function auto-creates directory if does not exist.
	/// 
	/// This function is slower. Speed can be important when saving many files.
	/// </remarks>
	public static void save(string file, Action<string> writer, bool backup = false, string tempDirectory = null, int lockedWaitMS = 2000) {
		Not_.Null(writer);
		_Save(file, writer, backup, tempDirectory, lockedWaitMS);
	}
	
	/// <summary>
	/// Writes text to a file in a safe way (like <see cref="save"/>), using <see cref="File.WriteAllText"/>.
	/// </summary>
	/// <param name="text">Text to write.</param>
	/// <param name="encoding">Text encoding in file. Default is UTF-8 without BOM.</param>
	/// <inheritdoc cref="save"/>
	public static void saveText(string file, string text, bool backup = false, string tempDirectory = null, int lockedWaitMS = 2000, Encoding encoding = null) {
		_Save(file, text ?? "", backup, tempDirectory, lockedWaitMS, encoding);
	}
	
	/// <summary>
	/// Writes data to a file in a safe way (like <see cref="save"/>), using <see cref="File.WriteAllBytes"/>.
	/// </summary>
	/// <param name="bytes">Data to write.</param>
	/// <inheritdoc cref="save"/>
	public static void saveBytes(string file, byte[] bytes, bool backup = false, string tempDirectory = null, int lockedWaitMS = 2000) {
		Not_.Null(bytes);
		_Save(file, null, backup, tempDirectory, lockedWaitMS, span: bytes);
	}
	
	/// <summary>
	/// Writes data to a file in a safe way (like <see cref="save"/>), using <see cref="File.WriteAllBytes"/>.
	/// </summary>
	/// <param name="bytes">Data to write.</param>
	/// <inheritdoc cref="save"/>
	public static void saveBytes(string file, RByte bytes, bool backup = false, string tempDirectory = null, int lockedWaitMS = 2000) {
		_Save(file, null, backup, tempDirectory, lockedWaitMS, span: bytes);
	}
	
	static void _Save(string file, object data, bool backup, string tempDirectory, int lockedWaitMS, Encoding encoding = null, RByte span = default) {
		file = _PreparePath(file);
		
		string s1 = file;
		if (!tempDirectory.NE()) {
			s1 = _PreparePath(tempDirectory);
			_CreateDirectory(s1, pathIsPrepared: true);
			s1 = s1 / Path2.GetName(file);
		}
		
		_CreateDirectoryFor(file);
		
		string temp = s1 + "~temp~";
		string back = s1 + "~backup~"; //always use the backup parameter, then ERROR_UNABLE_TO_REMOVE_REPLACED is far not so frequent, etc
		
		var w = new _LockedWaiter(lockedWaitMS);
		g1:
		try {
			switch (data) {
			case string text:
				//File.WriteAllText(temp, text, encoding ?? Encoding.UTF8); //no, it saves with BOM. Even with Encoding.Default it's not exactly the same.
				if (encoding != null) File.WriteAllText(temp, text, encoding);
				else File.WriteAllText(temp, text);
				break;
			case Action<string> func:
				func(temp);
				break;
			default:
				File.WriteAllBytes(temp, span);
				break;
			}
		}
		catch (IOException e) when (w.ExceptionFilter(e)) { w.Sleep(); goto g1; }
		
		w = new _LockedWaiter(lockedWaitMS);
		g2:
		string es = null;
		if (exists(file).File) {
			if (!Api.ReplaceFile(file, temp, back, 6)) es = "save"; //random ERROR_UNABLE_TO_REMOVE_REPLACED; _LockedWaiter knows it
			else if (backup) more.notifyShell(SCNEvent.RENAMEITEM, temp, file); //without it Explorer shows 2 files with filename of temp
			else if (!Api.DeleteFile(back)) Debug_.PrintNativeError(); //maybe should wait/retry if failed, but never noticed
		} else {
			if (!Api.MoveFileEx(temp, file, Api.MOVEFILE_REPLACE_EXISTING)) es = "create";
		}
		if (es != null) {
			int ec = lastError.code;
			if (w.ExceptionFilter(ec)) { w.Sleep(); goto g2; }
			throw new IOException($"Failed to {es} file '{file}'. {lastError.messageFor(ec)}", ec);
		}
	}
	
	#endregion
	
	#region util
	
	/// <summary>
	/// The same as <c>Path2.Normalize(path)</c>.
	/// Expands environment variables, throws <c>ArgumentException</c> if not full path, normalizes, etc.
	/// </summary>
	/// <exception cref="ArgumentException">Not full path.</exception>
	static string _PreparePath(string path) {
		if (!Path2.IsFullPathExpand(ref path)) throw new ArgumentException($"Not full path: '{path}'.");
		return Path2.NormalizeFullPath_(path, noExpandEV: true);
		//TODO: maybe don't expand DOS path. It's expensive and can make long path that is not supported by shell API.
		//	Also then review all usages of _PreparePath, Path2.Normalize, Path2.NormalizeFullPath_.
	}
	
	/// <summary>
	/// Finds filename, eg <c>@"b.txt"</c> in <c>@"c:\a\b.txt"</c>.
	/// </summary>
	/// <exception cref="ArgumentException"><c>'\\'</c> not found or is at the end. If <i>noException</i>, instead returns -1.</exception>
	static int _FindFilename(string path, bool noException = false) {
		int R = path.FindLastAny(@"\/");
		if (R < 0 || R == path.Length - 1) {
			if (noException) return -1;
			throw new ArgumentException($"No filename in path: '{path}'.");
		}
		return R + 1;
	}
	
	/// <summary>
	/// Removes filename, eg <c>@"c:\a\b.txt"</c> -> <c>@"c:\a"</c>.
	/// </summary>
	/// <exception cref="ArgumentException"><c>'\\'</c> not found or is at the end. If <i>noException</i>, instead returns <c>null</c>.</exception>
	static string _RemoveFilename(string path, bool noException = false) {
		int i = _FindFilename(path, noException); if (i < 0) return null;
		return path[..--i];
	}
	
	/// <summary>
	/// Gets filename, eg <c>@"c:\a\b.txt"</c> -> <c>@"b.txt"</c>.
	/// </summary>
	/// <exception cref="ArgumentException"><c>'\\'</c> not found or is at the end. If <i>noException</i>, instead returns <c>null</c>.</exception>
	static string _GetFilename(string path, bool noException = false) {
		int i = _FindFilename(path, noException); if (i < 0) return null;
		return path[i..];
	}
	
	#endregion
}
