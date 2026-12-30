namespace Au;


public static partial class filesystem {
	/// <summary>
	/// Renames file or directory.
	/// </summary>
	/// <param name="path">Full path.</param>
	/// <param name="newName">New name without path. Example: <c>"name.txt"</c>.</param>
	/// <param name="ifExists"></param>
	/// <returns>The new full path.</returns>
	/// <exception cref="ArgumentException">
	/// - <i>path</i> is not full path.
	/// - <i>newName</i> is invalid filename.
	/// </exception>
	/// <exception cref="FileNotFoundException"><i>path</i> not found.</exception>
	/// <exception cref="AuException">Failed.</exception>
	/// <remarks>
	/// If it's a link, renames the link, not its target.
	/// </remarks>
	public static string rename(string path, string newName, FIfExists ifExists = FIfExists.Fail) {
		return _FileOperation(_FileOp.Rename, false, path, newName, ifExists);
	}
	
	/// <summary>
	/// Moves file or directory.
	/// </summary>
	/// <param name="path">Full path of the source file or directory.</param>
	/// <param name="newPath">
	/// New full path.
	/// <para>NOTE: It is not the parent directory. See <see cref="moveTo"/>.</para>
	/// </param>
	/// <param name="ifExists"></param>
	/// <returns>The new full path.</returns>
	/// <exception cref="ArgumentException">Not full path.</exception>
	/// <exception cref="FileNotFoundException"><i>path</i> not found.</exception>
	/// <exception cref="AuException">Failed.</exception>
	/// <remarks>
	/// In most cases it's fast, because don't need to copy files. Copies if: destination is on another drive; merging directories.
	/// Creates the destination directory if does not exist (see <see cref="createDirectory"/>).
	/// If <c>path</c> is a link, moves the link, not its target.
	/// If <i>path</i> and <i>newPath</i> share the same parent directory, just renames the file.
	/// </remarks>
	public static string move(string path, string newPath, FIfExists ifExists = FIfExists.Fail) {
		return _FileOperation(_FileOp.Move, false, path, newPath, ifExists);
	}
	
	/// <summary>
	/// Moves file or directory into another directory.
	/// </summary>
	/// <param name="path">Full path of the source file or directory.</param>
	/// <param name="newDirectory">Full path of the directory to move the source into.</param>
	/// <param name="ifExists"></param>
	/// <returns>The new full path.</returns>
	/// <exception cref="ArgumentException">Not full path.</exception>
	/// <exception cref="FileNotFoundException"><i>path</i> not found.</exception>
	/// <exception cref="AuException">Failed.</exception>
	/// <remarks>
	/// In most cases it's fast, because don't need to copy files. Copies if: destination is on another drive; merging directories.
	/// Creates the destination directory if does not exist (see <see cref="createDirectory"/>).
	/// If <c>path</c> is a link, moves the link, not its target.
	/// </remarks>
	public static string moveTo(string path, string newDirectory, FIfExists ifExists = FIfExists.Fail) {
		return _FileOperation(_FileOp.Move, true, path, newDirectory, ifExists);
	}
	
	/// <summary>
	/// Copies file or directory.
	/// </summary>
	/// <param name="path">Full path of the source file or directory.</param>
	/// <param name="newPath">
	/// Full path of the destination.
	/// <para>NOTE: It is not the parent directory. See <see cref="copyTo"/>.</para>
	/// </param>
	/// <param name="ifExists"></param>
	/// <param name="copyFlags">Options used when copying a directory.</param>
	/// <param name="filter"><inheritdoc cref="list" path="/param[@name='filter']/node()"/></param>
	/// <returns>The new full path.</returns>
	/// <exception cref="ArgumentException">Not full path.</exception>
	/// <exception cref="FileNotFoundException"><i>path</i> not found.</exception>
	/// <exception cref="UnauthorizedAccessException">Access denied to the source or destination.</exception>
	/// <exception cref="AuException">Failed.</exception>
	/// <remarks>
	/// Creates the destination directory if does not exist (see <see cref="createDirectory"/>).
	/// If <c>path</c> is a link, by default copies the link only; use flag <see cref="FCFlags.LinkTarget"/> to use its target instead.
	/// </remarks>
	public static string copy(string path, string newPath, FIfExists ifExists = FIfExists.Fail, FCFlags copyFlags = 0, PathFilter filter = null) {
		return _FileOperation(_FileOp.Copy, false, path, newPath, ifExists, new(copyFlags, filter));
	}
	
	/// <summary>
	/// Copies file or directory into another directory.
	/// </summary>
	/// <param name="newDirectory">Full path of the directory to copy <c>path</c> into.</param>
	/// <inheritdoc cref="copy"/>
	public static string copyTo(string path, string newDirectory, FIfExists ifExists = FIfExists.Fail, FCFlags copyFlags = 0, PathFilter filter = null) {
		return _FileOperation(_FileOp.Copy, true, path, newDirectory, ifExists, new(copyFlags, filter));
	}
	
	#region deprecated
	/// <inheritdoc cref="copy"/>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[OverloadResolutionPriority(-1)]
	public static string copy(string path, string newPath, FIfExists ifExists = FIfExists.Fail,
		FCFlags copyFlags = 0, Func<FEFile, bool> fileFilter = null, Func<FEFile, int> dirFilter = null
		) {
		return _FileOperation(_FileOp.Copy, false, path, newPath, ifExists, new(copyFlags, null, (fileFilter, dirFilter)));
	}
	
	/// <inheritdoc cref="copyTo"/>
	[EditorBrowsable(EditorBrowsableState.Never)]
	[OverloadResolutionPriority(-1)]
	public static string copyTo(string path, string newDirectory, FIfExists ifExists = FIfExists.Fail,
		FCFlags copyFlags = 0, Func<FEFile, bool> fileFilter = null, Func<FEFile, int> dirFilter = null
		) {
		return _FileOperation(_FileOp.Copy, true, path, newDirectory, ifExists, new(copyFlags, null, (fileFilter, dirFilter)));
	}
	#endregion
	
	enum _FileOp { Rename, Move, Copy, }
	
	record class _CopyParams(FCFlags flags, PathFilter filter, (Func<FEFile, bool> fileFilter, Func<FEFile, int> dirFilter) deprecated = default);
	
	/// <summary>
	/// Copies, moves or renames a file or directory.
	/// </summary>
	/// <param name="op">Specifies whether to copy, move or rename.</param>
	/// <param name="into"><i>path2</i> is the parent directory of the real destination. Not used when renaming.</param>
	/// <param name="path1">Source path.</param>
	/// <param name="path2">Destination path.</param>
	/// <param name="ifExists">What to do if the destination already exists.</param>
	/// <param name="cp">Additional options for copying.</param>
	/// <returns>The final path of the destination.</returns>
	static string _FileOperation(_FileOp op, bool into, string path1, string path2, FIfExists ifExists, _CopyParams cp = null) {
		string opName = (op == _FileOp.Rename) ? "rename" : ((op == _FileOp.Move) ? "move" : "copy");
		path1 = _PreparePath(path1);
		FAttr srcIs = exists(path1);
		if (!srcIs.Exists) throw new FileNotFoundException($"Not found: '{path1}'.");
		if (srcIs.Unknown) throw new UnauthorizedAccessException($"Access denied: '{path1}'.");
		
		string path2Parent = null;
		if (op == _FileOp.Rename) {
			op = _FileOp.Move;
			if (Path2.IsInvalidName(path2)) throw new ArgumentException($"Invalid filename: '{path2}'.");
			path2 = Path2.Join_(_RemoveFilename(path1), path2);
		} else {
			if (into) {
				path2Parent = _PreparePath(path2);
				path2 = Path2.Join_(path2Parent, _GetFilename(path1));
			} else {
				path2 = _PreparePath(path2);
				path2Parent = _RemoveFilename(path2, true);
			}
		}
		
		bool ok = false,
			copy = op == _FileOp.Copy,
			mergeDirectory = false,
			useLink = !(copy && cp.flags.Has(FCFlags.LinkTarget));
		
		_CheckDestination();
		
		void _CheckDestination() {
			FAttr destIs = exists(path2);
			if (ifExists == FIfExists.MergeDirectory) {
				if (!srcIs.Directory) throw new ArgumentException("Flag MergeDirectory: the source must be a directory.");
				if (useLink && srcIs.IsLink) throw new ArgumentException($"Flag MergeDirectory: the source must not be a link{(copy ? ", or use flag LinkTarget" : "")}."); //don't merge from a link target when moving or copying without flag LinkTarget. It would not match the documented behavior (copies or moves the link only).
				_CheckDirDestination(path1, path2, destIs, useLink); //info: exception if destination is file
				if (!destIs.Exists) return;
				mergeDirectory = copy = true;
			} else if (!destIs.Exists) {
				if (srcIs.Directory && !(useLink && srcIs.IsLink))
					_CheckDirDestination(path1, path2, destIs);
			} else {
				if (destIs.Unknown) throw new UnauthorizedAccessException($"Access denied: '{path2}'.");
				if (ifExists != FIfExists.RenameNew && destIs.Directory != srcIs.Directory)
					throw new AuException($"*{opName} to '{path2}'. Already exists (file/directory mismatch).");
				if (ifExists == FIfExists.Fail) {
					if (!copy && more.isSameFile(path1, path2, useSymlink: true)) return; //eg renaming "file.txt" to "FILE.txt"
					throw new AuException($"*{opName} to '{path2}'. Already exists.");
				}
				
				//note: to keep code simple, we check for overlap always. Don't need it when renaming, or if both are files, etc. But it does not harm. Anyway would need to call isSameFile.
				switch (more.comparePaths(path1, path2, useLink, useLink)) {
				case CPResult.Same when !copy: return; //eg renaming "file.txt" to "FILE.txt"
				case CPResult.AContainsB or CPResult.BContainsA or CPResult.Same: throw new ArgumentException("The source and destination paths overlap.");
				case CPResult.Failed: throw new AuException(0); //unlikely
				}
				
				if (ifExists == FIfExists.RenameNew) {
					path2 = Path2.MakeUnique(path2, srcIs.Directory);
				} else if (ifExists == FIfExists.RenameExisting) {
					var path3 = Path2.MakeUnique(path2, destIs.Directory);
					if (!_Move(path2, path3)) throw new AuException(0, $"*{opName} '{path1}' to '{path2}'. The destination exists. Failed to rename.");
				} else { //FIfExists.Delete
					_Delete(path2);
				}
			}
		}
		
		if (path2Parent != null) {
			try { _CreateDirectory(path2Parent, pathIsPrepared: true); }
			catch (Exception ex) { throw new AuException($"*create directory: '{path2Parent}'.", ex); }
		}
		
		if (!copy) {
			if (srcIs.Directory) {
				ok = _Move(path1, path2); //MoveFileEx(path1, path2, 0) and a workaround if it fails. Without MOVEFILE_COPY_ALLOWED, because then moving directory to another drive fails with ERROR_ACCESS_DENIED and we don't know the reason.
				if (!ok && lastError.code == Api.ERROR_NOT_SAME_DEVICE) {//TODO: test
					if (!srcIs.IsLink) copy = true;
					else if (ok = Api.CreateDirectoryEx(path1, path2)) Api.RemoveDirectory(path1); //move the directory link
				}
			} else {
				ok = Api.MoveFileEx(path1, path2, Api.MOVEFILE_COPY_ALLOWED);
			}
		}
		
		if (copy) {
			if (useLink && srcIs.IsLink) {
				if (srcIs.Directory) ok = Api.CreateDirectoryEx(path1, path2); //copy the directory link
				else ok = Api.CopyFileEx(path1, path2, Api.COPY_FILE_COPY_SYMLINK | Api.COPY_FILE_FAIL_IF_EXISTS);
			} else if (!srcIs.Directory) {
				ok = Api.CopyFileEx(path1, path2, Api.COPY_FILE_FAIL_IF_EXISTS);
			} else {
				try {
					_CopyDirectory(path1, path2, mergeDirectory, cp); //copies directory with descendants. If mergeDirectory, replaces files in existing destination directory; else destination does not exist.
					ok = true;
				}
				catch (Exception ex) when (op != _FileOp.Copy) {
					throw new AuException($"*{opName} '{path1}' to '{path2}'", ex);
				}
			}
		}
		
		if (!ok) throw new AuException(0, $"*{opName} '{path1}' to '{path2}'");
		
		if (copy && op != _FileOp.Copy) {
			try {
				_Delete(path1);
				//note: if it's a link, deletes only the link, not the target. Even if copied the target. It's OK.
			}
			catch (Exception ex) {
				print.warning($"Failed to delete '{path1}' after copying it. {ex.Message}");
			}
		}
		
		return path2;
	}
	
	/// <summary>
	/// Calls <c>MoveFileEx</c>. If fails, and it's a directory, tries <c>SHFileOperation</c>.
	/// If fails, in any case <c>lastError.code</c> is the code set by <c>MoveFileEx</c>.
	/// No exceptions.
	/// The destination must not exist; does not use the "replace existing file" flag.
	/// </summary>
	static bool _Move(string path1, string path2) {
		if (Api.MoveFileEx(path1, path2, 0)) return true;
		
		var ec = lastError.code;
		if (ec is Api.ERROR_ACCESS_DENIED /*or Api.ERROR_SHARING_VIOLATION*/ && exists(path1).Directory && !exists(path2)) {
			//The shell API often can move folders locked in explorer process.
			//But fails eg if ERROR_SHARING_VIOLATION (eg after showing Properties for something inside).
			
			Debug_.Print("MoveFileEx failed. Trying _MoveShell.");
			
			if (_MoveShell(path1, path2)) return true;
		}
		lastError.code = ec;
		return false;
	}
	
	static bool _MoveShell(string path1, string path2) {
		var x = new Api.SHFILEOPSTRUCT() { wFunc = Api.FO_MOVE };
		uint f = Api.FOF_NO_UI | Api.FOF_NORECURSION | Api.FOF_NO_CONNECTED_ELEMENTS; //info: FOF_NO_UI includes 4 flags - noerrorui, silent, noconfirm, noconfirmmkdir
		x.fFlags = (ushort)f;
		x.pFrom = path1 + "\0";
		x.pTo = path2 + "\0";
		x.hwnd = wnd.getwnd.root;
		
		bool ok = false;
		run.thread(() => { ok = 0 == Api.SHFileOperation(x); }).Join();
		return ok;
	}
	
	struct _CDItem {
		public string path;
		public int relativeOffset;
		public ushort depth;
		public bool isDirectory, isLink;
		
		public _CDItem(FLEntry e) {
			path = e.Path.ToString();
			relativeOffset = e.Path.Length - e.RelativePath.Length;
			depth = (ushort)e.Depth;
			isDirectory = e.IsDirectory;
			isLink = e.IsLink;
		}
		
		public _CDItem(FEFile e) {
			path = e.FullPath;
			relativeOffset = path.Length - e.Name.Length + 1; //dep.Name is @"\relative\path" (FEFlags.NeedRelativePaths)
			depth = (ushort)e.Level;
			isDirectory = e.IsDirectory;
			isLink = e.IsNtfsLink;
		}
	}
	
	//note: cp is null when moving to another drive (copy + delete)
	//note: if merge, the destination directory must exist
	static void _CopyDirectory(string path1, string path2, bool merge, _CopyParams cp) {
		var flags = cp?.flags ?? 0;
		_CDItem[] a;
		if (cp != null && cp.deprecated != default) { //the user code called the deprecated `copy` overload with some parameters (filter functions) that are used only by the deprecated `enumerate` method
			var eFlags = FEFlags.AllDescendants | FEFlags.NeedRelativePaths | FEFlags.UseRawPath;
			if (flags.Has(FCFlags.IgnoreInaccessible)) eFlags |= FEFlags.IgnoreInaccessible;
			if (flags.Has(FCFlags.SkipHiddenSystem)) eFlags |= FEFlags.SkipHiddenSystem;
#pragma warning disable AU1 //Type or member is obsolete
			var e1 = enumerate(path1, eFlags, cp.deprecated.fileFilter, cp.deprecated.dirFilter);
#pragma warning restore AU1 //Type or member is obsolete
			if (flags.Has(FCFlags.NoEmptyDirectories)) e1 = e1.Where(o => !o.IsDirectory); //FEFlags.OnlyFiles is ignored if using dirFilter
			a = e1.Select(static e => new _CDItem(e)).ToArray();
		} else {
			var lFlags = FLFlags.Recurse;
			if (flags.Has(FCFlags.IgnoreInaccessible)) lFlags |= FLFlags.IgnoreInaccessible;
			if (flags.Has(FCFlags.SkipHiddenSystem)) lFlags |= FLFlags.SkipHiddenSystem;
			bool? filesOnly = flags.Has(FCFlags.NoEmptyDirectories) ? true : null;
			a = list(path1, cp?.filter, lFlags).Enumerate(static e => new _CDItem(e), filesOnly).ToArray();
		}
		
		if (!merge) _CreateDirectoryLL(path2, path1);
		
		if (a.Length == 0) return;
		string s1 = null, s2 = null;
		
		foreach (var f in a) {
			s1 = Path2.PrefixLongPathIfNeed(f.path);
			RStr relPath = f.path.AsSpan(f.relativeOffset);
			s2 = Path2.PrefixLongPathIfNeed(Path.Join(path2, relPath));
			bool ok = false;
			
			_CreateDirectoryForCopy(s1, s2, f.depth);
			
			if (f.isDirectory) {
				if (merge) switch (exists(s2)) {
					case 2: continue;
					case 1: _DeleteL(s2, false); break;
					}
				
				ok = Api.CreateDirectoryEx(s1, s2);
				if (!ok && !f.isLink) ok = Api.CreateDirectory(s2);
			} else {
				uint fl = Api.COPY_FILE_COPY_SYMLINK; if (!merge) fl |= Api.COPY_FILE_FAIL_IF_EXISTS;
				ok = Api.CopyFileEx(s1, s2, fl);
			}
			if (!ok) {
				if (cp == null) goto ge; //moving to another drive (copy + delete). Don't allow to delete files that were not copied.
				if (f.isLink) {
					//To create or copy links, need SeCreateSymbolicLinkPrivilege privilege.
					//Admins have it, else this process cannot get it.
					//Debug_.Print($"failed to copy link '{s1}'. It's OK, skipped it. Error: {lastError.messageFor()}");
					continue;
				}
				if (flags.Has(FCFlags.IgnoreInaccessible)) {
					if (lastError.code == Api.ERROR_ACCESS_DENIED) continue;
				}
				goto ge;
			}
		}
		return;
		ge:
		string se = $"*copy directory '{path1}' to '{path2}'";
		if (s1 != null) se += $" ('{s1}' to '{s2}')";
		throw new AuException(0, se);
	}
	
	/// <summary>
	/// Copies a directory with "mirror" semantics, like <c>robocopy /mir</c>.
	/// If the destination directory exists:
	/// <br/>• Does not copy files with the same size and last-write time.
	/// <br/>• Deletes destination files and directories that don't exist in the source directory or are excluded by the filter.
	/// </summary>
	/// <param name="sourceDir">Path of the source directory.</param>
	/// <param name="destDir">Path of the directory into which to copy <i>sourceDir</i> content. May exist or not.</param>
	/// <param name="filter">Can specify what to include/exclude.</param>
	/// <param name="keep">Can specify glob patterns for relative paths of existing destination files/directories that must not be deleted even if they don't exist in the source directory or are excluded by <i>filter</i>. See <see cref="PathFilter"/>. Use <c>["*"]</c> to keep everything.</param>
	/// <param name="dryRun">Don't make any changes. Instead print what would be copied and what deleted.</param>
	/// <exception cref="ArgumentException">
	/// <br/>• <i>sourceDir</i> or <i>destDir</i> is not full path.
	/// <br/>• <i>sourceDir</i> and <i>destDir</i> paths overlap.
	/// </exception>
	/// <exception cref="UnauthorizedAccessException">Access denied to the source or destination.</exception>
	/// <exception cref="AuException">Failed.</exception>
	/// <inheritdoc cref="FLQuery.All" path="/exception"/>
	/// <remarks>
	/// It works like <c>robocopy sourceDir destDir /mir /sl /sj</c>. Some differences:
	/// - Deletes excluded entries too (<c>/xd</c>, <c>/xf</c>), unless they are also specified in <i>keep</i>.
	/// - Supports glob filtering, callback filtering and <i>keep</i>.
	/// - <c>robocopy</c> has much more options, but sometimes we need better filtering options.
	/// - Does not run <c>robocopy</c>. Uses only Windows API.
	/// 
	/// How it handles file system links (symbolic links, junctions etc):
	/// - Does not copy link targets.
	/// - Copies links if possible. It may fail if this process does not have admin rights or when copying to another drive. If it fails, the link is silently skipped.
	/// - Does not change the link target stored in the link. The final target of the copied link may be incorrect if it's a relative link.
	/// 
	/// Ignores failures when deleting destination files and directories that should be deleted.
	/// </remarks>
	public static void mirrorCopyDirectory(string sourceDir, string destDir, PathFilter filter = null, string[] keep = null, bool dryRun = false) {
		sourceDir = _PreparePath(sourceDir);
		destDir = _PreparePath(destDir);
		
		var a = list(sourceDir, filter, FLFlags.Recurse).All;
		
		FAttr ddAttr = exists(destDir);
		_CheckDirDestination(sourceDir, destDir, ddAttr);
		bool ddExists = ddAttr.Exists;
		if (!ddExists && !dryRun) _CreateDirectory(destDir, true, sourceDir, true); //create destDir and missing ancestors. Use sourceDir as template for destDir if can.
		
		foreach (var f in a) {
			string from = Path2.PrefixLongPathIfNeed(f.Path);
			string to = destDir / f.RelativePath; //joins path. Adds \\?\ etc if long path.
			
			if (ddExists && FileInfo_.GetProps(to, out var toProp)) { //exists
				bool toIsDir = toProp.attributes.Has(FileAttributes.Directory);
				bool delete = false;
				if (f.IsDirectory) {
					if (toIsDir && f.IsLink == toProp.IsLink) {
						if (!f.IsLink || more.isSameFile(from, to)) continue;
					}
					delete = true;
				} else {
					if (toIsDir) {
						delete = true;
					} else if (f.IsLink) {
						if (more.isSameFile(from, to)) continue; //info: uses target if link
						delete = true;
					} else if (toProp.IsLink) {
						delete = true;
					} else {
						if (!_IsModified(f.Path, f.Size, f.LastWriteTimeUtcFT_, to, toProp)) continue;
						
						const FileAttributes c_attr = FileAttributes.ReadOnly | FileAttributes.Hidden;
						if (toProp.attributes.HasAny(c_attr) && !dryRun) Api.SetFileAttributes(to, toProp.attributes & ~c_attr);
					}
					
					//rejected: update attributes when skipping. Robocopy doesn't do it unless /it.
					//rejected: rename if changed filename case. Robocopy doesn't do it.
				}
				
				if (dryRun) {
					print.it($"copy-replace: {f.RelativePath}");
					continue;
				} else if (delete) {
					_Delete(to); //reliably deletes a file or non-empty directory or link. Throws if failed.
				}
			} else if (dryRun) {
				print.it($"copy: {f.RelativePath}");
				continue;
			}
			
			_Copy(f, from, to);
		}
		
		if (ddExists && keep is not ["*"]) {
			HashSet<string> hs = new(StringComparer.OrdinalIgnoreCase);
			foreach (var f in a) hs.Add(f.RelativePath);
			
			PathFilter filter2 = keep == null ? null : new(exclude: keep);
			var a2 = list(destDir, filter2, flags: FLFlags.Recurse | FLFlags.IgnoreInaccessible).All;
			for (int i = a2.Length; --i >= 0;) {
				var f = a2[i];
				if (hs.Contains(f.RelativePath)) continue;
				
				if (dryRun) {
					print.it($"delete: {f.RelativePath}");
					continue;
				}
				
				//print.it("delete", f.RelativePath); //temp-debug
				
				var path = Path2.PrefixLongPathIfNeed(f.Path);
				_DeleteL(path, f.IsDirectory, canFail: true); //reliably deletes a file or empty directory or link. No exceptions.
			}
		}
		
		static void _Copy(FLFile f, string from, string to) {
			//print.it("copy", f.RelativePath); //temp-debug
			
			const int c_retries = 9;
			for (int i = 0; i <= c_retries; i++) {
				if (i > 0) Thread.Sleep(i * 10);
				
				try { _CreateDirectoryForCopy(from, to, f.Depth); } //creates missing ancestor directories
				catch (Exception e1) when (i < c_retries) { Debug_.Print(e1.ToStringWithoutStack()); continue; }
				
				bool ok;
				if (f.IsDirectory) {
					ok = Api.CreateDirectoryEx(from, to);
					if (!ok && !f.IsLink) ok = Api.CreateDirectory(to);
				} else {
					ok = Api.CopyFileEx(from, to, Api.COPY_FILE_COPY_SYMLINK);
					//never mind: if relative link, the new final target may be incorrect. We don't know.
					
					//if (!ok && i == 4 && exists(to).File) {
					//	_DeleteL(to, false, canFail: true);
					//}
				}
				
				if (ok) return;
				if (f.IsLink && i > 0) return; //only admin process can copy symbolic links. Also can fail if not the same drive etc. Ignore.
			}
			
			throw new AuException(0, $"Failed to copy: '{from}'.");
		}
	}
	
	//TODO: use this instead of robocopy
	//TODO: cookbook
	
	/// <summary>
	/// Copies a file if the destination does not exist or has a different size or last write time.
	/// </summary>
	/// <param name="sourceFile">Source file path.</param>
	/// <param name="destFile">Destination file path.</param>
	/// <returns><c>true</c> if copied.</returns>
	/// <exception cref="ArgumentException">Not full path. Or not a file.</exception>
	/// <exception cref="FileNotFoundException">The source file does not exist.</exception>
	/// <exception cref="UnauthorizedAccessException">Access denied to the source or destination.</exception>
	/// <exception cref="AuException">Failed.</exception>
	public static bool mirrorCopyFile(string sourceFile, string destFile) {
		sourceFile = _PreparePath(sourceFile);
		destFile = _PreparePath(destFile);
		
		if (!_GetProp(ref sourceFile, out var p1, false)) throw new FileNotFoundException($"File not found: '{sourceFile}'.");
		
		bool destExists = _GetProp(ref destFile, out var p2, true);
		if (destExists) {
			if (!_IsModified(sourceFile, p1.size, p1.timeWritten, destFile, p2)) return false;
		}
		
		const int c_retries = 9;
		for (int i = 0; i <= c_retries; i++) {
			if (i > 0) Thread.Sleep(i * 10);
			
			if (!destExists) {
				try { _CreateDirectoryFor(destFile); }
				catch (Exception e1) when (i < c_retries) { Debug_.Print(e1.ToStringWithoutStack()); continue; }
			}
			
			if (Api.CopyFileEx(sourceFile, destFile, Api.COPY_FILE_COPY_SYMLINK)) return true;
		}
		
		throw new AuException(0, $"*copy file: '{sourceFile}' to '{destFile}'.");
		
		static bool _GetProp(ref string file, out FileProp_ p, bool isDest) {
			bool retry = false;
			g1:
			if (!FileInfo_.GetProps(file, out p)) {
				if (p.AccessDenied) throw new UnauthorizedAccessException($"Access denied: '{file}'.");
				p = default;
				return false;
			}
			
			if (p.IsLink && !retry && !isDest) {
				if (!more.getFinalPath(file, out var s1)) return false;
				file = s1;
				retry = true;
				goto g1;
			}
			
			if (p.attributes.Has(FileAttributes.Directory)) throw new ArgumentException($"Must be a file, not directory: '{file}'.");
			
			return true;
		}
	}
	
	static bool _IsModified(string srcPath, long srcSize, long srcTime, string dstPath, FileProp_ dstProp) {
		if (srcSize != dstProp.size) return true;
		long k = dstProp.timeWritten - srcTime;
		if (k == 0) return false;
		
		//On Windows, FAT/exFAT times are rounded-up to the 2 s resolution.
		//But maybe somewhere/somewhen exFAT resolution can be 10 ms, as documented for exFAT.
		
		if (k is < 0 or >= 2_000_000_0) return true; 
		if (dstProp.timeWritten % 10_000_0 != 0) return true; //probably not FAT/exFAT. If it is, copying does not harm, just makes slower.
		
		//is the destination FAT/exFAT, and the source filesystem not?
		if (_IsFAT(dstPath) && !_IsFAT(srcPath)) return false;
		
		return true;
		
		static bool _IsFAT(string path) {
			//if (ticks % 2_000_000_0 != 0) return false; //not the FAT/exFAT 2 s time resolution. Unreliable, eg somewhere/somewhen/somehow exFAT may have a better resolution, but not the same as NTFS.
			if (!FileInfo_.GetFilesystemName(path, out var fs, false)) {
				Debug_.Print(lastError.message);
				return false;
			}
			return fs.Eqi("exFAT") || fs.Starts("FAT", true);
		}
	}
	
	/// <summary>
	/// Called before copying a directory.
	/// Checks whether destination is valid (isn't a file, paths don't overlap, etc).
	/// </summary>
	/// <param name="sourceDir">Must exist as directory (can be link).</param>
	/// <param name="destDir">Can exist or not.</param>
	/// <param name="ddAttr">The destination attributes retrieved by <c>exists</c>. Exception if it's a file or unknown (access denied).</param>
	/// <param name="useLink">If source or destination is a link, use its path, not it's target path.</param>
	static void _CheckDirDestination(string sourceDir, string destDir, FAttr ddAttr, bool useLink = false) {
		if (ddAttr.Exists) {
			if (ddAttr.Unknown) throw new UnauthorizedAccessException($"Access denied: '{destDir}'.");
			if (!ddAttr.Directory) throw new AuException("Destination exists as file.");
			//type2 is Directory or DirectoryLink. It's OK to copy into the link target directory.
			
			switch (more.comparePaths(sourceDir, destDir, useLink, useLink)) {
			case CPResult.Same or CPResult.AContainsB or CPResult.BContainsA: throw new ArgumentException("The source and destination paths overlap.");
			case CPResult.Failed: throw new AuException(0); //unlikely
			}
		} else {
			if (!useLink && more.getFinalPath(sourceDir, out var target)) sourceDir = target;
			if (sourceDir.PathStarts_(destDir, orEquals: true) || destDir.PathStarts_(sourceDir)) throw new ArgumentException("The source and destination paths overlap.");
		}
	}
}
