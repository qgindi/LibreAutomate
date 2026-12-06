using Microsoft.Win32;
using System.Windows.Controls;
using System.Windows;

namespace LA;

/// <summary>
/// Can be used to return bool and error text. Has implicit conversions from/to bool.
/// </summary>
record struct BoolError(bool ok, string error) {
	public static implicit operator bool(BoolError x) => x.ok;
	public static implicit operator BoolError(bool ok) => new(ok, ok ? null : "Failed.");
}

#if DEBUG

static class EdDebug {
}

#endif

static class EdWpf {
	public static TextBlock TextAndHelp(string text, string helpTopic) {
		var img = ImageUtil.LoadWpfImageElement("*Entypo.HelpWithCircle #008EEE @14");
		var s1 = text.NE() ? "" : "  ";
		return wpfBuilder.formattedText($"{text}{s1}<a {() => HelpUtil.AuHelp(helpTopic)}>{img}</a>");
	}
	
	public static TextBlock TextAndHelp<T>(string text) => TextAndHelp(text, typeof(T).ToString());
	
	public static TextBlock TextAndHelp(string text, Func<string> helpTopic) {
		var img = ImageUtil.LoadWpfImageElement("*Entypo.HelpWithCircle #008EEE @14");
		var s1 = text.NE() ? "" : "  ";
		return wpfBuilder.formattedText($"{text}{s1}<a {() => HelpUtil.AuHelp(helpTopic())}>{img}</a>");
	}
}

/// <summary>
/// Opens databases ref.db, doc.db or winapi.db.
/// </summary>
static class EdDatabases {
	public static sqlite OpenRef() => _Open("ref.db");
	
	public static sqlite OpenDoc() => _Open("doc.db");
	
	public static sqlite OpenWinapi() => _Open("winapi.db");
	
	static sqlite _Open(string name) {
		var path = folders.Editor + name;
		return new sqlite(path, SLFlags.SQLITE_OPEN_READONLY);
	}
	
	public static string WinapiFile => folders.ThisAppBS + "winapi.db";
}

/// <summary>
/// Temporarily disables window redrawing.
/// Ctor sends WM_SETREDRAW(0) if visible.
/// If was visible, Dispose sends WM_SETREDRAW(1) and calls RedrawWindow.
/// </summary>
struct WndSetRedraw : IDisposable {
	wnd _w;
	
	public WndSetRedraw(wnd w) {
		_w = w;
		if (_w.IsVisible) _w.Send(Api.WM_SETREDRAW, 0); else _w = default;
	}
	
	public unsafe void Dispose() {
		if (_w.Is0) return;
		_w.Send(Api.WM_SETREDRAW, 1);
		Api.RedrawWindow(_w, flags: Api.RDW_ERASE | Api.RDW_FRAME | Api.RDW_INVALIDATE | Api.RDW_ALLCHILDREN);
		_w = default;
	}
}

record struct StartEndText(int start, int end, string text) {
	public int Length => end - start;
	public Range Range => start..end;
	
	/// <inheritdoc cref="ReplaceAll(string, List{StartEndText}, ref StringBuilder)"/>
	public static string ReplaceAll(string s, List<StartEndText> a) {
		StringBuilder b = null;
		ReplaceAll(s, a, ref b);
		return b.ToString();
	}
	
	/// <summary>
	/// Replaces all text ranges specified in <i>a</i> with strings specified in <i>a</i>.
	/// </summary>
	/// <param name="a">Text ranges and replacement texts. Must be sorted by range. Ranges must not overlap.</param>
	/// <param name="b">Receives new text. If null, the function creates new, else at first calls <c>b.Clear()</c>.</param>
	/// <exception cref="ArgumentException">Ranges are overlapped or not sorted. Only #if DEBUG.</exception>
	public static void ReplaceAll(string s, List<StartEndText> a, ref StringBuilder b) {
		ThrowIfNotSorted(a);
		int cap = s.Length - a.Sum(o => o.Length) + a.Sum(o => o.text.Length);
		if (b == null) b = new(cap);
		else {
			b.Clear();
			b.EnsureCapacity(cap);
		}
		
		int i = 0;
		foreach (var v in a) {
			b.Append(s, i, v.start - i).Append(v.text);
			i = v.end;
		}
		b.Append(s, i, s.Length - i);
	}
	
	/// <exception cref="ArgumentException">Ranges are overlapped or not sorted. [Conditional("DEBUG")].</exception>
	[Conditional("DEBUG")]
	internal static void ThrowIfNotSorted(List<StartEndText> a) {
		for (int i = 1; i < a.Count; i++) if (a[i].start < a[i - 1].end) throw new ArgumentException("ranges must be sorted and not overlapped");
	}
}

/// <summary>
/// Gets relative path from full path when recursively enumerating a directory. Optionally with a prefix. Almost no garbage.
/// </summary>
class RelativePath {
	char[] _a;
	int _fullPathBaseLen;
	string _prefix;
	
	public RelativePath(string prefix) {
		_prefix = prefix ?? "";
		_a = new char[_prefix.Length + 300];
		prefix.CopyTo(_a);
	}
	
	public RStr GetRelativePath(string fullPath) {
		if (_fullPathBaseLen == 0) _fullPathBaseLen = fullPath.LastIndexOf('\\');
		int len1 = fullPath.Length - _fullPathBaseLen, len2 = len1 + _prefix.Length;
		if (_a.Length < len2) Array.Resize(ref _a, len2 + 300);
		fullPath.CopyTo(_fullPathBaseLen, _a, _prefix.Length, len1);
		return _a.AsSpan(0, len2);
	}
}

/// <summary>
/// Wildcard-compares paths with a list of strings.
/// </summary>
class WildcardList {
	readonly string[] _a;
	
	/// <summary>
	/// Creates a list of strings from a multiline string.
	/// </summary>
	/// <param name="list">Multiline string. Use <c>//</c> to comment out a line.</param>
	/// <param name="replaceSlash">Replace <c>'/'</c> with <c>'\\'</c> (to match file paths).</param>
	/// <param name="matchWithoutBackslashAt0">Let `\folder` match `folder`; and let `*\folder` match both `folder` and `ancestors\folder`.</param>
	public WildcardList(string list, bool replaceSlash = true, bool matchWithoutBackslashAt0 = false) {
		if (list.NE()) {
			_a = [];
		} else {
			List<string> a = [];
			foreach (var s_ in list.Lines(noEmpty: true)) {
				string s = s_;
				if (s.Starts("//")) continue;
				if (replaceSlash) s = s.Replace('/', '\\');
				if (s.FindNot(replaceSlash ? @"*\" : "*") < 0) continue; //wildcard like "*" or "\*" or "\" etc makes no sense. Either matches always or never. Prevent accidentally excluding all files etc.
				if (matchWithoutBackslashAt0 && (s[0] == '\\' || s.Starts(@"*\"))) {
					if (s[0] == '\\') { //`\folder`: match `folder`
						a.Add(s[1..]);
					} else { //`*\folder`: match both `folder` and `ancestors\folder`
						a.Add(s[2..]);
						a.Add(s);
					}
				} else {
					a.Add(s);
				}
			}
			_a = a.ToArray();
		}
	}
	
	/// <summary>
	/// Sets <c>ListOfStrings = list</c>.
	/// </summary>
	public WildcardList(string[] list) {
		_a = list;
	}
	
	/// <summary>
	/// Wildcard-compares <i>s</i> with the list of wildcard strings.
	/// </summary>
	/// <returns>true if a <i>s</i> matches a wildcard string.</returns>
	public bool IsMatch(RStr s, bool ignoreCase) {
		foreach (var v in _a) if (s.Like(v, ignoreCase)) return true;
		return false;
	}
	
	public string[] ListOfStrings => _a;
}

/// <summary>
/// Disables/reenables a <b>Window</b>. Supports nested disabling (uses reference counting).
/// Example:
/// <c>WindowDisabler _disabler;
/// ...
/// _disabler = new(this);
/// ...
/// using var _ = _disabler.Disable();</c>
/// </summary>
class WindowDisabler {
	readonly Window _window;
	int _count;
	
	public WindowDisabler(Window window) => _window = window;
	
	public IDisposable Disable() {
		if (_count++ == 0) _window.IsEnabled = false;
		return new ReenableDisposable(this);
	}
	
	class ReenableDisposable : IDisposable {
		readonly WindowDisabler _d;
		bool _disposed;
		
		public ReenableDisposable(WindowDisabler d) => _d = d;
		
		public void Dispose() {
			if (_disposed) return;
			_disposed = true;
			if (--_d._count == 0)
				_d._window.IsEnabled = true;
		}
	}
}
