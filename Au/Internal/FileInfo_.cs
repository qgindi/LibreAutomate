using System.Buffers;

namespace Au.More;

/// <summary>
/// Gets file info.
/// </summary>
/// <remarks>
/// All functions minimally normalize path before passing to Windows API: expand env var etc, add missing separator to drive, add long path prefix if need.
/// If the method has checkFullPath parameter, throws <c>ArgumentException</c> if not full path; else path can be full or relative.
/// All functions return <c>false</c> if failed, eg if the file does not exist. Use <see cref="lastError"/>.
/// </remarks>
internal unsafe static class FileInfo_ {
	//tested, rejected: GetFileInformationByName.
	//	For files on the primary drive it is 4 times faster than the classic API. But:
	//	- Does not work with FAT/exFAT, network.
	//	- On other drives slower than the classic API. The classic API is fastest on ReFS, then nonprimary NTFS, and slowest on exFAT.
	//	- The speed improvement isn't noticeable if the file info is still not in the filesystem cache.
	//	- Normally nobody queries file infos at a high rate, so that the speed would be important.
	//	- Anyway cannot use it when reading files etc.
	//	- .NET currently does not use it.
	//	- If used blindly with any path, the method is 2-3 times slower than with just the classic API when the "fast" API fails.
	//	- Even if a path starts with the primary drive's letter, via links the file may be elsewhere. Can't detect it in a fast way.
	
	/// <summary>
	/// Gets times, size, attributes and reparse tag.
	/// </summary>
	/// <returns><c>false</c> if failed, eg file does not exist. If exists but access denied, setts attributes = -1.</returns>
	public static bool GetProps(string path, out FileProp_ r, bool checkFullPath = false) {
		path = _Norm(path, checkFullPath);
		
		if (Api.GetFileAttributesEx(path, 0, out var t)) {
			r.timeCreated = t.ftCreationTime;
			r.timeWritten = t.ftLastWriteTime;
			r.timeAccessed = t.ftLastAccessTime;
			r.size = t.Size;
			r.attributes = t.dwFileAttributes;
			r.reparseTag = 0;
			if (r.attributes.Has(FileAttributes.ReparsePoint)) IsLink(path, out r.reparseTag);
			return true;
		}
		
		return _AltGetProps(path, out r);
	}
	
	/// <summary>
	/// Gets props with <c>FindFirstFile</c>. It succeeds with files like C:\swapfile.sys.
	/// Slower than <c>GetFileAttributesEx</c>.
	/// </summary>
	static bool _AltGetProps(string path, out FileProp_ r) {
		int ec = lastError.code;
		if (ec is Api.ERROR_SHARING_VIOLATION or Api.ERROR_ACCESS_DENIED) {
			var d = new Api.WIN32_FIND_DATA();
			var hfind = Api.FindFirstFile(path.TrimEnd(@"\/"), out d);
			if (hfind != -1) {
				Api.FindClose(hfind);
				r.timeCreated = d.ftCreationTime;
				r.timeWritten = d.ftLastWriteTime;
				r.timeAccessed = d.ftLastAccessTime;
				r.size = d.Size;
				r.attributes = d.dwFileAttributes;
				r.reparseTag = r.attributes.Has(FileAttributes.ReparsePoint) ? d.dwReserved0 : 0; //never mind RDP 0
				return true;
			}
			lastError.code = ec;
			r = new() { attributes = (FileAttributes)(-1) };
		} else {
			r = default;
		}
		return false;
	}
	
	/// <summary>
	/// If exists, returns attributes etc. Else returns <c>default</c>.
	/// </summary>
	/// <param name="path">Full path.</param>
	/// <remarks>
	/// If not full path, prints warning and calls the API anyway.
	/// </remarks>
	public static FAttr Exists(string path) {
		if (path.NE()) return default; //like File.Exists.
		path = _Norm(path);
		if (!Path2.IsFullPath(path)) print.warning($"Not full path: {path}");
		
		if (Api.GetFileAttributes(path, out var attr))
			return new(attr, true, attr.Has(FileAttributes.ReparsePoint) && IsLink(path, out _));
		if (_AltGetProps(path, out var p))
			return new(p.attributes, true, p.IsLink);
		return new(0, p.AccessDenied ? null : false, false);
	}
	
	/// <summary>
	/// Gets attributes.
	/// </summary>
	/// <returns><c>false</c> if failed, eg file does not exist. If exists but access denied, setts attributes = -1.</returns>
	public static bool GetAttributes(string path, out FileAttributes r, bool checkFullPath = false) {
		path = _Norm(path, checkFullPath);
		if (Api.GetFileAttributes(path, out r)) return true;
		bool ok = _AltGetProps(path, out var t);
		r = t.attributes;
		return ok;
	}
	
	/// <summary>
	/// Gets the last write time.
	/// </summary>
	/// <returns><c>false</c> if failed, eg file does not exist.</returns>
	public static bool GetWriteTime(string path, out long time, bool checkFullPath = false) {
		bool ok = GetProps(path, out var p, checkFullPath);
		time = p.timeWritten;
		return ok;
	}
	
	/// <summary>
	/// Returns <c>true</c> if <i>path</i> is a link, such as symbolic link or mount point.
	/// </summary>
	/// <param name="path"></param>
	/// <param name="reparseTag">Receives the reparse tag if has the reparse-point attribute (even if returns <c>false</c> because it's not a link).</param>
	public static bool IsLink(string path, out uint reparseTag, bool checkFullPath = false) {
		reparseTag = 0;
		using Handle_ hf = Open(path, false, checkFullPath);
		if (hf.Is0) return false;
		return _IsLink(hf, out reparseTag);
		
		//speed: faster than FindFirstFile.
	}
	
	static bool _IsLink(nint hfile, out uint reparseTag) {
		reparseTag = 0;
		if (!GetFileInformationByHandleEx(hfile, Api.FileAttributeTagInfo, out Api.FILE_ATTRIBUTE_TAG_INFO x)) return false;
		if (!x.FileAttributes.Has(FileAttributes.ReparsePoint)) return false;
		if (x.ReparseTag == 0) x.ReparseTag = _AltGetReparseTag(hfile);
		reparseTag = x.ReparseTag;
		return 0 != (x.ReparseTag & 0x20000000);
	}
	
	/// <summary>
	/// Gets reparse tag with <c>DeviceIoControl</c>.
	/// Other API return reparse tag 0 in RDP network.
	/// Call if the file has the reparse-point attribute but the reparse tag is 0 or unknown.
	/// </summary>
	/// <returns>0 if failed. Use <see cref="lastError"/>.</returns>
	static uint _AltGetReparseTag(nint hfile) {
		byte[] buffer = System.Buffers.ArrayPool<byte>.Shared.Rent(Api.MAXIMUM_REPARSE_DATA_BUFFER_SIZE);
		try {
			fixed (byte* p = buffer) {
				if (Api.DeviceIoControl(hfile, Api.FSCTL_GET_REPARSE_POINT, null, 0, p, buffer.Length, out _)) {
					return *(uint*)p;
				}
			}
		}
		finally { System.Buffers.ArrayPool<byte>.Shared.Return(buffer); }
		return 0;
	}
	
	/// <summary>
	/// Returns <c>true</c> if two paths are of the same existing file, regardless of path format etc.
	/// </summary>
	/// <param name="path1">Full or relative path.</param>
	/// <param name="path2">Full or relative path.</param>
	/// <param name="linkTarget">If a path is of a link, use its target. For example, returns <c>false</c> if the target doesn't exist.</param>
	public static bool IsSameFile(string path1, string path2, bool linkTarget) {
		using var h1 = Open(path1, linkTarget); if (h1.Is0) return false;
		using var h2 = Open(path2, linkTarget); if (h2.Is0) return false;
		return _IsSameFile(h1, h2);
	}
	
	static bool _IsSameFile(nint h1, nint h2) {
		Api.FILE_ID_INFO x1, x2;
		if (osVersion.minWin8 && GetFileInformationByHandleEx(h1, Api.FileIdInfo, out x1) && GetFileInformationByHandleEx(h2, Api.FileIdInfo, out x2)) {
			if (x1.IsValid && x2.IsValid) return x2 == x1;
		} //tested: FAT/exFAT fails. Network OK.
		Debug_.Print("GetFileInformationByHandleEx(FileIdInfo) failed. Trying GetFileInformationByHandle.");
		if (Api.GetFileInformationByHandle(h1, out var k1) && Api.GetFileInformationByHandle(h2, out var k2)) {
			bool? eq = k1.IsSameId(k2);
			if (eq != null) return eq.Value;
			if (GetFinalPathNameByHandle(h1, out var fin1) && GetFinalPathNameByHandle(h2, out var fin2) && fin2 == fin1) return true;
		}
		return false;
		//see Raymond Chen article "How can I recognize whether two handles refer to the same underlying file?"
	}
	
	/// <summary>
	/// Gets full normalized path of an existing file or directory or symbolic link target.
	/// </summary>
	/// <returns><c>false</c> if failed. For example, the file/directory does not exist, or link target does not exist (then succeeds only with <c>linkTarget: false</c>). Supports <see cref="lastError"/>.</returns>
	/// <param name="path">Full or relative path.</param>
	/// <param name="result">Receives full path, or <c>null</c> if failed.</param>
	/// <param name="linkTarget">If <i>path</i> is of a link, get final path of its target.</param>
	/// <param name="volumeGuid">The result path should start with volume GUID if possible.</param>
	/// <remarks>
	/// Calls API <ms>GetFinalPathNameByHandle</ms>.
	/// </remarks>
	/// <seealso cref="shortcutFile.getTarget(string)"/>
	public static bool GetFinalPath(string path, out string result, bool linkTarget, bool volumeGuid = false) {
		using var h = Open(path, linkTarget);
		if (h.Is0) { result = null; return false; }
		return GetFinalPathNameByHandle(h, out result, volumeGuid ? 1u : 0u);
		
		//never mind: does not change the root if it is like @"\\ThisComputer\share" or @"\\ThisComputer\C$" or @"\\127.0.0.1\c$" or @"\\LOCALHOST\c$" and it is the same as "C:\". Even if volumeGuid.
		//	Tested: the file id is the same for all these.
	}
	
	/// <summary>
	/// Compares final paths of two existing files or directories to determine equality or relationship.
	/// </summary>
	/// <param name="pathA">Full or relative path.</param>
	/// <param name="pathB">Full or relative path.</param>
	/// <param name="linkTargetA">If <i>pathA</i> is of a symbolic link, get final path of its target.</param>
	/// <param name="linkTargetB">If <i>pathB</i> is of a symbolic link, get final path of its target.</param>
	/// <remarks>
	/// Before comparing, gets final path (like <see cref="GetFinalPath"/>), therefore paths can have any format.
	/// </remarks>
	public static CPResult ComparePaths(string pathA, string pathB, bool linkTargetA, bool linkTargetB)
		=> ComparePaths(ref pathA, ref pathB, linkTargetA, linkTargetB);
	
	/// <summary>
	/// Compares final paths of two existing files or directories to determine equality or relationship.
	/// Also gets final paths (see <see cref="GetFinalPath"/>).
	/// </summary>
	/// <inheritdoc cref="ComparePaths(string, string, bool, bool)"/>
	public static CPResult ComparePaths(ref string pathA, ref string pathB, bool linkTargetA, bool linkTargetB) {
		using var hA = Open(pathA, linkTargetA); if (hA.Is0) return CPResult.Failed;
		using var hB = Open(pathB, linkTargetB); if (hB.Is0) return CPResult.Failed;
		if (!GetFinalPathNameByHandle(hA, out pathA, 0) || !GetFinalPathNameByHandle(hB, out pathB, 0)) return CPResult.Failed;
		//print.it(pathA, pathB);
		if (pathA.Eqi(pathB)) return CPResult.Same;
		if (pathB.PathStarts_(pathA)) return CPResult.AContainsB;
		if (pathA.PathStarts_(pathB)) return CPResult.BContainsA;
		return CPResult.None;
		
		//rejected: handle hard links and other cases when GetFinalPathNameByHandle returns different string for the same file.
		//	It's unclear whether/when it is useful and when not. With hard links probably not useful and should not do it.
		//	Also difficult to handle AContainsB and BContainsA cases.
		//return _IsSameFile(hA, hB) ? CPResult.Same : CPResult.None;
	}
	
	/// <summary>
	/// Gets the name of the file system where the given file or directory is.
	/// </summary>
	/// <param name="path">Full path.</param>
	/// <param name="result">Receives file system name, eg "NTFS".</param>
	/// <param name="linkTarget">If <i>path</i> is of a link, use its target.</param>
	/// <remarks>
	/// Unlike <c>DriveInfo</c>, gets the true filesystem of the file, not the filesystem of the root of the path. It can be different if a link to another drive is in the path.
	/// </remarks>
	public static bool GetFilesystemName(string path, out string result, bool linkTarget) {
		result = null;
		using var h = Open(path, linkTarget);
		if (h.Is0) return false;
		var b = stackalloc char[261];
		if (!Api.GetVolumeInformationByHandleW(h, null, 0, null, null, null, b, 261)) return false;
		result = new(b);
		return true;
	}
	
	/// <summary>
	/// Opens the file or directory for getting file metadata only. Does not normalize <i>path</i>.
	/// </summary>
	/// <param name="path"></param>
	/// <param name="linkTarget">If <i>path</i> is of a link, open its target.</param>
	static Handle_ _Open(string path, bool linkTarget) {
		if (!linkTarget) return Api.CreateFile(path, 0, Api.CFShare.ALL, Api.CF.OPEN_EXISTING, Api.FILE_FLAG_BACKUP_SEMANTICS | Api.FILE_FLAG_OPEN_REPARSE_POINT);
		
		var h = Api.CreateFile(path, 0, Api.CFShare.ALL, Api.CF.OPEN_EXISTING, Api.FILE_FLAG_BACKUP_SEMANTICS);
		if (h.Is0) {
			var ec = lastError.code;
			if (ec == 1920) { //The file cannot be accessed by the system. This is for non-link reparse points. For broken links it's ERROR_FILE_NOT_FOUND.
				h = _Open(path, false);
				if (!h.Is0) {
					if (!_IsLink(h, out uint reparseTag) && reparseTag != 0) return h;
					h.Dispose(); //and sets = 0
				}
				lastError.code = ec;
			}
		}
		return h;
	}
	
	/// <summary>
	/// Normalizes <i>path</i> and opens the file or directory for getting file metadata only. Like all methods of this class.
	/// </summary>
	/// <param name="path"></param>
	/// <param name="linkTarget">If <i>path</i> is of a link, open its target.</param>
	/// <param name="checkFullPath"></param>
	public static Handle_ Open(string path, bool linkTarget, bool checkFullPath = false) {
		path = _Norm(path, checkFullPath);
		return _Open(path, linkTarget);
	}
	
	/// <summary>
	/// Normalizes <i>path</i> like all methods of this class: expands env var, optionally throws if not full path, converts like "C:" to "C:\", adds long path prefix if need.
	/// </summary>
	/// <param name="path"></param>
	/// <param name="checkFullPath">Throw <c>ArgumentException</c> if not full path.</param>
	static string _Norm(string path, bool checkFullPath = false) => Path2.NormalizeMinimally_(path, checkFullPath);
	
	/// <summary>
	/// Wraps API <c>GetFileInformationByHandleEx</c> in a generic method.
	/// </summary>
	internal static bool GetFileInformationByHandleEx<T>(nint hFile, int what, out T r) where T : unmanaged {
		fixed (T* p = &r) {
			return Api.GetFileInformationByHandleEx(hFile, what, p, sizeof(T));
		}
	}
	
	/// <summary>
	/// Wraps API <c>GetFinalPathNameByHandle</c>.
	/// </summary>
	[SkipLocalsInit]
	internal static bool GetFinalPathNameByHandle(IntPtr h, out string r, uint dwFlags = 0) {
		using FastBuffer<char> b = new();
		for (; ; ) {
			if (!b.GetString(Api.GetFinalPathNameByHandle(h, b.p, b.n, dwFlags), out r, 0)) continue; //retry if buffer too small (allocated more)
			if (r != null) return r.Length > 0;
			if (0u != (dwFlags & 3u)) { dwFlags &= ~3u; continue; } //if VOLUME_NAME_GUID, fails if network path
			return false;
		}
	}
}

/// <summary>
/// Contains file properties retrieved by API <c>GetFileAttributesEx</c>.
/// </summary>
/// <remarks>
/// The equality method and operators compare only <see cref="timeWritten"/>, <see cref="size"/> and attributes <c>Directory</c> and <c>ReparsePoint</c>.
/// </remarks>
internal record struct FileProp_ {
	public FileAttributes attributes;
	public uint reparseTag;
	public long size, timeCreated, timeWritten, timeAccessed;
	
	public bool IsLink => attributes.Has(FileAttributes.ReparsePoint) && 0 != (reparseTag & 0x20000000);
	
	public bool AccessDenied => (int)attributes == -1;
	
	public FileProperties ToFileProperties(bool success) {
		if (!success) return new() { AccessDenied = AccessDenied };
		return new(attributes, IsLink, size, DateTime.FromFileTimeUtc(timeWritten), DateTime.FromFileTimeUtc(timeCreated), DateTime.FromFileTimeUtc(timeAccessed));
	}
	
	public bool Equals(FileProp_ p)
		=> p.timeWritten == timeWritten
		&& p.size == size
		&& (p.attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) == (attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint));
	
	public override int GetHashCode() => timeWritten.GetHashCode();
}
