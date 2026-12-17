using System.Text.RegularExpressions; //for XML doc links

namespace Au.Types;

/// <summary>
/// Regular expression match info.
/// Used with <see cref="regexp"/> class functions and <see cref="String"/> extension methods like <see cref="ExtString.RxMatch"/>.
/// </summary>
/// <remarks>
/// Contains info about a regular expression match found in the subject string: index, length, substring, etc.
/// Also contains an array of group matches, as <see cref="RXGroup"/>. Groups are regular expression parts enclosed in <c>()</c>, except <c>(?...)</c>.
/// Group matches can be accessed like array elements. Group 0 is whole match. Group 1 is the first group. See examples.
/// </remarks>
/// <example>
/// <code><![CDATA[
/// var s = "ab cd-45-ef gh";
/// if(s.RxMatch(@"\b([a-z]+)-(\d+)\b", out RXMatch m))
/// 	print.it(
/// 		m.GroupCountPlusOne, //3 (whole match and 2 groups)
/// 		m.Start, //3, same as m[0].Index
/// 		m.Value, //"cd-45-ef", same as m[0].Value
/// 		m[1].Start, //3
/// 		m[1].Value, //"cd"
/// 		m[2].Start, //6
/// 		m[2].Value //"45"
/// 		);
/// ]]></code>
/// A group in the subject string may not exist even if whole match found. Then its <see cref="Exists"/> property is <c>false</c>, <see cref="Start"/> -1, <see cref="Length"/> 0, <see cref="Value"/> <c>null</c>.
/// <code><![CDATA[
/// var s = "ab cd--ef gh";
/// if(s.RxMatch(@"\b([a-z]+)-(\d+)?-([a-z]+)\b", out RXMatch m))
/// 	print.it(
/// 		m.GroupCountPlusOne, //4 (whole match and 3 groups)
/// 		m[2].Exists, //false
/// 		m[2].Start, //-1
/// 		m[2].Length, //0
/// 		m[2].Value //null
/// 		);
/// ]]></code>
/// </example>
public unsafe class RXMatch {
	internal readonly regexp _rx;
	internal readonly RXGroup[] _groups;
	
	internal RXMatch(regexp rx, string subject, int rc, in Cpp.RegexMatch m) {
		if (m.mark != null) Mark = new(m.mark, 0, m.mark[-1]);
		if (rc < 0) return;
		IsPartial = rc == 0;
		StartNoK = m.startNoK;
		_rx = rx;
		
		var g = _groups = new RXGroup[m.vecCount];
		var v = m.vec;
		for (int i = 0; i < g.Length; i++) {
			g[i] = new RXGroup(subject, v[i]);
		}
	}
	
	/// <summary>
	/// Gets the subject string in which this match was found.
	/// </summary>
	public string Subject => _groups[0].Subject_;
	
	/// <summary>
	/// Gets the number of groups in the regular expression, + 1 for the whole match.
	/// </summary>
	public int GroupCountPlusOne => _groups.Length;
	
	/// <summary>
	/// Gets start offset of the match in the subject string.
	/// </summary>
	public int Start => _groups[0].Start;
	
	/// <summary>
	/// Gets end offset of the match in the subject string.
	/// </summary>
	public int End => _groups[0].End;
	
	/// <summary>
	/// Gets length of the match in the subject string.
	/// </summary>
	public int Length => _groups[0].Length;
	
	/// <summary>
	/// Gets span of the subject string from <see cref="Start"/> to <see cref="End"/>.
	/// </summary>
	public RStr Chars => _groups[0].Chars;
	
	/// <summary>
	/// Gets substring of the subject string from <see cref="Start"/> to <see cref="End"/>.
	/// </summary>
	/// <remarks>
	/// Note: creates new string each time.
	/// </remarks>
	public string Value => _groups[0].Value;
	
	/// <summary>
	/// Returns <see cref="Value"/>.
	/// </summary>
	public override string ToString() => Value;
	
	/// <summary>
	/// Gets start offset of whole match regardless of <c>\K</c>.
	/// When the regular expression contains <c>\K</c>, this is less than <see cref="Start"/>.
	/// </summary>
	public int StartNoK { get; }
	
	/// <summary>
	/// Returns <c>null</c> or the name of the last encountered <c>(*MARK)</c>, <c>(*PRUNE)</c> or <c>(*THEN)</c>.
	/// </summary>
	/// <remarks>
	/// Marks can be inserted in regular expression pattern like <c>(*MARK:name)</c> or <c>(*:name)</c>.
	/// 
	/// After a full successful match, it is the last mark encountered on the matching path through the pattern. After a "no match" or a partial match, it is the last encountered mark. For example, consider this pattern: <c>"^(*MARK:A)((*MARK:B)a|b)c"</c>. When it matches <c>"bc"</c>, the mark is <c>A</c>. The <c>B</c> mark is "seen" in the first branch of the group, but it is not on the matching path. On the other hand, when this pattern fails to match <c>"bx"</c>, the mark is <c>B</c>.
	/// </remarks>
	public string Mark { get; }
	
	/// <summary>
	/// Returns <c>true</c> if this variable contains match info.
	/// Else only <see cref="Mark"/> can be possibly set; other properties cannot be used.
	/// </summary>
	public bool Exists => _rx != null;
	
	/// <summary>
	/// Returns <c>true</c> if this match is <see href="https://www.pcre.org/current/doc/html/pcre2partial.html">partial</see>.
	/// Partial match is possible if used a <c>PARTIAL_</c> flag.
	/// </summary>
	public bool IsPartial { get; }
	
	/// <summary>
	/// Gets group match info.
	/// </summary>
	/// <param name="group">1-based group index, or 0 for whole match.</param>
	/// <exception cref="IndexOutOfRangeException">Invalid <i>group</i>. Max valid value is <see cref="GroupCountPlusOne"/> minus one.</exception>
	public ref RXGroup this[int group] => ref _groups[group];
	
	/// <summary>
	/// Gets group match info of a named group.
	/// </summary>
	/// <param name="groupName">
	/// Group name.
	/// In regular expression, to set name of group <c>(text)</c>, use <c>(?&lt;NAME&gt;text)</c>.
	/// </param>
	/// <exception cref="ArgumentException">Unknown group name.</exception>
	/// <remarks>
	/// If multiple groups have this name, prefers the first group that matched.
	/// </remarks>
	public ref RXGroup this[string groupName] {
		get {
			int i = GroupNumberFromName(groupName);
			if (i < 0) throw new ArgumentException("Group name not found.");
			return ref _groups[i];
		}
	}
	
	/// <inheritdoc cref="GroupNumberFromName(string, out bool)"/>
	public int GroupNumberFromName(string groupName) => GroupNumberFromName(groupName, out _);
	
	/// <summary>
	/// Finds a named group and returns its 1-based index. Returns -1 if not found.
	/// </summary>
	/// <param name="groupName">
	/// Group name.
	/// In regular expression, to set name of group <c>(text)</c>, use <c>(?&lt;NAME&gt;text)</c>.
	/// </param>
	/// <param name="notUnique">Receives <c>true</c> if multiple groups have this name.</param>
	/// <exception cref="ArgumentNullException"></exception>
	/// <remarks>
	/// If multiple groups have this name, prefers the first group that matched.
	/// </remarks>
	/// <seealso cref="regexp.GetGroupNumberOf"/>
	public int GroupNumberFromName(string groupName, out bool notUnique) {
		Not_.Null(groupName);
		return _rx.GroupNumberFromName_(groupName, false, _groups, Unsafe.NullRef<RXValueMatch>(), out notUnique);
	}
	
	/// <inheritdoc cref="RXValueMatch.ExpandReplacement(string, StringBuilder)"/>
	public string ExpandReplacement(string repl) {
		if (repl.NE()) return repl;
		RXValueMatch v = new(this);
		return v.ExpandReplacement(repl);
	}
	
	///
	[EditorBrowsable(EditorBrowsableState.Never), ObsoleteInDebug] //renamed to Chars
	public RStr Span => _groups[0].Chars;
}

/// <summary>
/// Regular expression group match info.
/// Used with <see cref="RXMatch"/>, <see cref="regexp"/> and some <see cref="String"/> extension methods.
/// </summary>
/// <remarks>
/// Groups are regular expression parts enclosed in <c>()</c>. Except non-capturing parts, like <c>(?:...)</c> and <c>(?options)</c>. A <c>RXGroup</c> variable contains info about a group found in the subject string: index, length, substring.
/// 
/// Some groups specified in regular expression may not exist in the subject string even if it matches the regular expression. For example, regular expression <c>"A(\d+)?B"</c> matches string <c>"AB"</c>, but group <c>(\d+)</c> does not exist. Then <see cref="Exists"/> is <c>false</c>, <see cref="Start"/> -1, <see cref="Length"/> 0, <see cref="Value"/> <c>null</c>.
/// 
/// When a group matches multiple times, the <c>RXGroup</c> variable contains only the last instance. For example, if subject is <c>"begin 12 345 67 end"</c> and regular expression is <c>(\d+ )+</c>, value of group 1 is <c>"67"</c>. If you need all instances (<c>"12"</c>, <c>"345"</c>, <c>"67"</c>), instead use .NET <see cref="Regex"/> and <see cref="Group.Captures"/>. Also you can get all instances with <see cref="regexp.Callout"/>.
/// 
/// Examples and more info: <see cref="RXMatch"/>, <see cref="regexp"/>.
/// </remarks>
public readonly struct RXGroup {
	readonly string _subject;
	readonly int _index; //offset in _subject, or -1 if this group does not exist
	readonly int _len; //length, or 0 if this group match does not exist
	
	internal RXGroup(string subject, int start, int end) {
		_subject = subject;
		_index = start;
		_len = end - start; //note: can be <0 if (?=...\K). It's OK.
	}
	
	internal RXGroup(string subject, StartEnd r) {
		_subject = subject;
		_index = r.start;
		_len = r.Length; //note: can be <0 if (?=...\K). It's OK.
	}
	
	internal string Subject_ => _subject;
	
	/// <summary>
	/// Gets start offset of the group match in the subject string.
	/// </summary>
	public int Start => _index;
	
	/// <summary>
	/// Gets length of the group match in the subject string.
	/// </summary>
	public int Length => _len;
	
	/// <summary>
	/// Gets end offset of the group match in the subject string (<see cref="Start"/> + <see cref="Length"/>).
	/// </summary>
	public int End => _index + _len;
	
	/// <summary>
	/// Returns <c>true</c> if the group exists in the subject string, <c>false</c> if does not exist.
	/// More info in <see cref="RXGroup"/> topic. Example in <see cref="RXMatch"/> topic.
	/// </summary>
	/// <remarks>
	/// Other ways to detect it: if a group does not exist, its <see cref="Start"/> is -1 and <see cref="Value"/> is <c>null</c>.
	/// </remarks>
	public bool Exists => _index >= 0;
	
	/// <summary>
	/// Returns <see cref="Start"/> and <see cref="End"/> as <see cref="StartEnd"/>.
	/// </summary>
	public StartEnd Range => new(_index, End);
	
	/// <summary>
	/// Gets span of the subject string from <see cref="Start"/> to <see cref="End"/>.
	/// </summary>
	/// <returns><c>default</c> if the group does not exist in the subject string (see <see cref="Exists"/>).</returns>
	public RStr Chars => _len > 0 ? _subject.AsSpan(_index, _len) : (_index < 0 ? default : ""); //_len can be < 0
	
	/// <summary>
	/// Gets substring of the subject string from <see cref="Start"/> to <see cref="End"/>.
	/// </summary>
	/// <returns><c>null</c> if the group does not exist in the subject string (see <see cref="Exists"/>).</returns>
	/// <remarks>
	/// Creates new string each time. See also <see cref="Chars"/>.
	/// </remarks>
	public string Value => _len > 0 ? _subject[_index..End] : (_index < 0 ? null : ""); //_len can be < 0
	
	/// <summary>
	/// Returns <see cref="Value"/>.
	/// </summary>
	public override string ToString() => Value;
	
	///
	[EditorBrowsable(EditorBrowsableState.Never), ObsoleteInDebug] //renamed to Chars
	public RStr Span => Chars;
}
