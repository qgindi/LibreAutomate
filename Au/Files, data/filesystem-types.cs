
namespace Au.Types;

/// <summary>
/// Contains file or directory attributes. Tells whether it exists, is directory, readonly, hidden, system, link.
/// See <see cref="filesystem.exists"/>.
/// </summary>
public struct FAttr {
	readonly FileAttributes _a;
	readonly bool _exists, _unknown, _link;
	
	/// <param name="attributes">Attributes, or 0 if does not exist or can't get attributes.</param>
	/// <param name="exists">True if exists and can get attributes. False if does not exist. <c>null</c> if exists but can't get attributes.</param>
	/// <param name="link">Is a link, such as symbolic link or mount point.</param>
	internal FAttr(FileAttributes attributes, bool? exists, bool link) {
		_a = attributes;
		_exists = exists == true;
		_unknown = exists == null;
		_link = link;
	}
	
	/// <summary>
	/// Returns file or directory attributes. Returns 0 if <see cref="Exists"/> <c>false</c>.
	/// </summary>
	public FileAttributes Attributes => _a;
	
	/// <summary>
	/// Returns <see cref="Exists"/>.
	/// </summary>
	public static implicit operator bool(FAttr fa) => fa.Exists;
	
	/// <summary>
	/// Returns 0 if !<see cref="Exists"/>, 1 if <see cref="File"/>, 2 if <see cref="Directory"/>. Can be used with switch.
	/// </summary>
	public static implicit operator int(FAttr fa) => !fa.Exists ? 0 : (fa.Directory ? 2 : 1);
	
	/// <summary>
	/// Exists and is accessible (<see cref="Unknown"/> <c>false</c>).
	/// See also <see cref="File"/>, <see cref="Directory"/>.
	/// </summary>
	public bool Exists => _exists;
	
	/// <summary>
	/// Exists but this process cannot access it and get attributes (error "access denied"). Then other <c>bool</c> properties return <c>false</c>.
	/// </summary>
	public bool Unknown => _unknown;
	
	/// <summary>
	/// Is file (not directory), or link to a file (if <see cref="IsLink"/> <c>true</c>).
	/// </summary>
	public bool File => 0 == (_a & FileAttributes.Directory) && _exists;
	
	/// <summary>
	/// Is directory, or link to a directory (if <see cref="IsLink"/> <c>true</c>).
	/// </summary>
	public bool Directory => 0 != (_a & FileAttributes.Directory);
	
	/// <summary>
	/// It is a link, such as symbolic link, junction or mount point. Don't confuse with shell links (shortcuts).
	/// If <see cref="File"/> <c>true</c>, the target is a file. If <see cref="Directory"/> <c>true</c>, the target is a directory.
	/// </summary>
	public bool IsLink => _link;
	
	/// <summary>
	/// Same as <see cref="IsLink"/>.
	/// </summary>
	[ObsoleteInDebug, EditorBrowsable(EditorBrowsableState.Never)] //bad name. ReFS also supports links.
	public bool IsNtfsLink => _link;
	
	/// <summary>
	/// Has <see cref="FileAttributes.ReadOnly"/>.
	/// </summary>
	public bool IsReadonly => 0 != (_a & FileAttributes.ReadOnly);
	
	/// <summary>
	/// Has <see cref="FileAttributes.Hidden"/>.
	/// </summary>
	public bool IsHidden => 0 != (_a & FileAttributes.Hidden);
	
	/// <summary>
	/// Has <see cref="FileAttributes.System"/>.
	/// </summary>
	public bool IsSystem => 0 != (_a & FileAttributes.System);
	
	///
	public override string ToString() {
		return Unknown ? "unknown" : (Exists ? $"{{ Directory={Directory}, IsLink={IsLink}, Attributes={Attributes} }}" : "doesn't exist");
	}
}

/// <summary>
/// Flags for <see cref="filesystem.getAttributes"/> and some other functions.
/// </summary>
[ObsoleteInDebug, EditorBrowsable(EditorBrowsableState.Never)]
[Flags]
public enum FAFlags {
	///<summary>Allow relative path. Without this flag the function throws exception if not full path.</summary>
	UseRawPath = 1,
	
	///<summary>
	///If failed, return <c>false</c> and don't throw exception.
	///Then, if you need error info, you can use <see cref="lastError"/>. If the file/directory does not exist, it will return <ms>ERROR_FILE_NOT_FOUND</ms> or <c>ERROR_PATH_NOT_FOUND</c> or <c>ERROR_BAD_NET_NAME</c> or <c>ERROR_BAD_NETPATH</c> or <c>ERROR_NOT_READY</c>.
	///If failed and the error code is <c>ERROR_ACCESS_DENIED</c> or <c>ERROR_SHARING_VIOLATION</c>, the returned attributes will be <c>(FileAttributes)(-1)</c>. The file probably exists but is protected so that this process cannot access and use it. Else attributes will be 0.
	///</summary>
	DontThrow = 2,
}

/// <summary>
/// File or directory properties. Used with <see cref="filesystem.getProperties"/>.
/// </summary>
/// <param name="Size">File size. For directories 0.</param>
/// <param name="LastWriteTimeUtc"></param>
/// <param name="CreationTimeUtc"></param>
/// <param name="LastAccessTimeUtc">Note: this is unreliable. The operating system may not record this time automatically.</param>
/// <param name="Attributes"></param>
/// <param name="IsLink">It is a link, such as symbolic link, junction or mount point. Don't confuse with shell links (shortcuts).</param>
[StructLayout(LayoutKind.Auto)]
public record struct FileProperties(FileAttributes Attributes, bool IsLink, long Size, DateTime LastWriteTimeUtc, DateTime CreationTimeUtc, DateTime LastAccessTimeUtc) {
	/// <summary>
	/// Failed because access denied (but the file exists).
	/// </summary>
	public bool AccessDenied { get; set; }
	
	/// <summary>
	/// Same as <see cref="IsLink"/>.
	/// </summary>
	[ObsoleteInDebug, EditorBrowsable(EditorBrowsableState.Never)] //bad name. ReFS also supports links.
	public bool IsNtfsLink => IsLink;
	
	///
	public override string ToString() {
		if (LastWriteTimeUtc == default && CreationTimeUtc == default && Size == 0 && Attributes == 0 && !IsLink) return $"FileProperties {{ AccessDenied = {AccessDenied} }}";
		return $"FileProperties {{ Attributes = {Attributes}, IsLink = {IsLink}, Size = {Size}, LastWriteTimeUtc = {LastWriteTimeUtc:yyyy-MM-dd HH:mm:ss}, CreationTimeUtc = {CreationTimeUtc:yyyy-MM-dd HH:mm:ss}, LastAccessTimeUtc = {LastAccessTimeUtc:yyyy-MM-dd HH:mm:ss} }}";
	}
}

/// <summary>
/// Flags for <see cref="filesystem.copy"/>.
/// All flags except <c>LinkTarget</c> are used only when copying a directory.
/// </summary>
[Flags]
public enum FCFlags {
	/// <summary>
	/// If the source is a link (symbolic link, junction etc), copy it's target. Without this flag copies the link only.
	/// </summary>
	LinkTarget = 1,
	
	/// <inheritdoc cref="FLFlags.SkipHiddenSystem"/>
	SkipHiddenSystem = 8,
	
	/// <summary>
	/// If fails to get the contents of the directory or a subdirectory because of its security settings, don't throw exception but assume that the [sub]directory is empty.
	/// </summary>
	IgnoreInaccessible = 0x10,
	
	/// <summary>
	/// Don't create subdirectories that after applying all filters would be empty.
	/// </summary>
	NoEmptyDirectories = 0x10000,
}

/// <summary>
/// flags for <see cref="filesystem.delete"/>.
/// </summary>
[Flags]
public enum FDFlags {
	/// <summary>
	/// Send to the Recycle Bin. If not possible, delete anyway.
	/// Why could be not possible: 1. The file is in a removable drive (most removables don't have a recycle bin). 2. The file is too large. 3. The path is too long. 4. The Recycle Bin is not used on that drive (it can be set in the Recycle Bin Properties dialog). 5. This process is non-UI-interactive, eg a service. 6. Unknown reasons.
	/// Note: it is much slower. To delete multiple, use <see cref="filesystem.delete(IEnumerable{string}, FDFlags)"/>.
	/// </summary>
	RecycleBin = 1,
	
	/// <summary>
	/// If fails to delete, don't wait/retry and don't throw exception.
	/// </summary>
	CanFail = 2,
	
	//rejected. Rarely useful. Maybe in the future.
	///// <summary>
	///// Fail if has read-only attribute.
	///// </summary>
	//ReadonlyFail = 4,
}

/// <summary>
/// What to do if the destination directory contains a file or directory with the same name as the source file or directory when copying, moving or renaming.
/// </summary>
/// <remarks>
/// Used with <see cref="filesystem.copy"/>, <see cref="filesystem.move"/> and similar functions.
/// When renaming or moving, if the destination is the same as the source, these options are ignored and the destination is simply renamed. For example when renaming <c>"file.txt"</c> to <c>"FILE.TXT"</c>.
/// </remarks>
public enum FIfExists {
	/// <summary>Throw exception. Default.</summary>
	Fail,
	
	/// <summary>Delete destination. However fails if one is directory and other is file.</summary>
	Delete,
	
	/// <summary>Rename (backup) the existing destination file or directory. It adds a suffix like <c>" 2"</c> to the filename. However fails if one is directory and other is file.</summary>
	RenameExisting,
	
	/// <summary>
	/// If destination directory exists, merge the source directory into it, replacing existing files.
	/// Fails if source or destination is a file.
	/// </summary>
	MergeDirectory,
	
	/// <summary>Change the name of the new destination file or directory. It adds a suffix like <c>" 2"</c> to the filename.</summary>
	RenameNew,
}

/// <summary>
/// Used with <see cref="filesystem.more.getFinalPath"/>
/// </summary>
public enum FPFormat {
	/// <summary>
	/// With long-path prefix (<c>"\\?\"</c> or <c>"\\?\UNC\"</c>) if path length > <see cref="Path2.MaxSafeDirectoryPathLength"/>. This is default.
	/// </summary>
	PrefixIfLong,
	
	/// <summary>
	/// Always with long-path prefix (<c>"\\?\"</c> or <c>"\\?\UNC\"</c>).
	/// </summary>
	PrefixAlways,
	
	/// <summary>
	/// Without long-path prefix, even if the path is very long.
	/// </summary>
	PrefixNever,
	
	/// <summary>
	/// With volume GUID (API <ms>GetFinalPathNameByHandle</ms> flag <c>VOLUME_NAME_GUID</c>).
	/// If it fails (eg network path), gets path with prefix, like <c>PrefixAlways</c>.
	/// </summary>
	VolumeGuid
}

/// <summary>
/// See <see cref="filesystem.more.comparePaths"/>.
/// </summary>
public enum CPResult {
	/// <summary>
	/// The paths are unrelated.
	/// Example: <c>pathA: @"C:\Dir1\File1.txt"</c>, <c>pathB: @"C:\Dir2\File1.txt"</c>.
	/// </summary>
	None,
	
	/// <summary>
	/// Both paths are of the same file or directory.
	/// Example: <c>pathA: @"C:\Dir1\File1.txt"</c>, <c>pathB: @"C:\Dir2\..\Dir1\File1.txt"</c>.
	/// </summary>
	Same,
	
	/// <summary>
	/// <i>pathA</i> is of a directory that contains file or directory specified by <i>pathB</i>.
	/// Example: <c>pathA: @"C:\Dir1"</c>, <c>pathB: @"C:\Dir1\Dir2\File1.txt"</c>.
	/// </summary>
	AContainsB,
	
	/// <summary>
	/// <i>pathB</i> is of a directory that contains file or directory specified by <i>pathA</i>.
	/// Example: <c>pathA: @"C:\Dir1\Dir2\File1.txt"</c>, <c>pathB: @"C:\Dir1"</c>.
	/// </summary>
	BContainsA,
	
	/// <summary>
	/// Failed. Probably one (or both) of specified files does not exist.
	/// The function supports <see cref="lastError"/>.
	/// </summary>
	Failed,
}

/// <summary>
/// See <see cref="filesystem.more.getFileId"/>.
/// </summary>
public record struct FileId(int VolumeSerialNumber, long FileIndex);

/// <summary>
/// See <see cref="filesystem.more.createSymbolicLink"/>
/// </summary>
public enum CSLink {
	/// <summary>Symbolic link to file.</summary>
	File,
	
	/// <summary>Symbolic link to directory.</summary>
	Directory,
	
	/// <summary>
	/// Junction to directory.
	/// 
	/// Usually junctions work like symbolic links, but there are differences when creating them:
	/// <br/>• Don't need admin privileges to create.
	/// <br/>• Target must be full path. Fails if relative path.
	/// <br/>• Target must be on this computer. Fails if on a network computer.
	/// <br/>• Target must be directory. Fails if file.
	///
	/// Some programs interpret junctions differently. For example git adds the target directory.
	/// </summary>
	Junction,
	
	/// <summary>
	/// Junction to local directory or symbolic link to network directory.
	/// </summary>
	JunctionOrSymlink,
}

#pragma warning disable CS1591 //Missing XML comment for publicly visible type or member
/// <summary>
/// Event id constants for <see cref="filesystem.more.notifyShell"/>.
/// </summary>
/// <remarks>
/// The names are as in API <ms>SHChangeNotify</ms> documentation but without prefix <c>SHCNE_</c>.
/// </remarks>
[Flags]
public enum SCNEvent {
	RENAMEITEM = 0x1,
	CREATE = 0x2,
	DELETE = 0x4,
	MKDIR = 0x8,
	RMDIR = 0x10,
	MEDIAINSERTED = 0x20,
	MEDIAREMOVED = 0x40,
	DRIVEREMOVED = 0x80,
	DRIVEADD = 0x100,
	NETSHARE = 0x200,
	NETUNSHARE = 0x400,
	ATTRIBUTES = 0x800,
	UPDATEDIR = 0x1000,
	UPDATEITEM = 0x2000,
	SERVERDISCONNECT = 0x4000,
	UPDATEIMAGE = 0x8000,
	DRIVEADDGUI = 0x10000,
	RENAMEFOLDER = 0x20000,
	FREESPACE = 0x40000,
	ASSOCCHANGED = 0x8000000,
}

/// <summary>
/// Flags for <see cref="filesystem.more.notifyShell"/>.
/// </summary>
/// <remarks>
/// The names are as in API <ms>SHChangeNotify</ms> documentation but without prefix <c>SHCNF_</c>.
/// </remarks>
[Flags]
public enum SCNFlags {
	//SHCNF_IDLIST = 0x0,
	//SHCNF_DWORD = 0x3,
	//SHCNF_PATH = 0x5,
	//SHCNF_PRINTER = 0x6,
	
	/// <summary>Let Explorer process the notification without a delay. Wait until finished.</summary>
	SHCNF_FLUSH = 0x1000,
	
	/// <summary>Let Explorer process the notification without a delay. Don't wait until finished.</summary>
	SHCNF_FLUSHNOWAIT = 0x3000,
	
	SHCNF_NOTIFYRECURSIVE = 0x10000,
}
#pragma warning restore CS1591 //Missing XML comment for publicly visible type or member

#region Path2

/// <summary>
/// Flags for <see cref="Path2.Normalize"/>.
/// </summary>
[Flags]
public enum PNFlags {
	/// <summary>Don't call API <ms>GetLongPathName</ms>.</summary>
	DontExpandDosPath = 1,
	
	/// <summary>Don't call <see cref="Path2.PrefixLongPathIfNeed"/>.</summary>
	DontPrefixLongPath = 2,
	
	/// <summary>Don't remove <c>\</c> character at the end.</summary>
	[ObsoleteInDebug, EditorBrowsable(EditorBrowsableState.Never)] //now never removes. Like Path.GetFullPath.
	DontRemoveEndSeparator = 4,
	
	/// <summary>If path is not a file-system path but looks like URI (eg <c>"http:..."</c> or <c>"file:..."</c> or <c>"shell:..."</c>) or starts with <c>"::"</c>, don't throw exception and don't process more (only expand environment variables).</summary>
	CanBeUrlOrShell = 8,
}

#endregion
