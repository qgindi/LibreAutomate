using System.Text.RegularExpressions; //for XML doc links

namespace Au.Types;

/// <summary>
/// Regular expression match info as a struct (no heap memory allocation).
/// Used with some <see cref="regexp"/> class functions and <see cref="String"/> extension methods.
/// </summary>
/// <remarks>
/// To get match info of a group, use the indexer. It returns a <see cref="RXVGroup"/>. Examples: <c>m[1].Value</c>, <c>m["group"].Start</c>. Group 0 is whole match. Group 1 is the first group.
/// </remarks>
public unsafe readonly ref struct RXValueMatch {
	const int c_inlineCount = 20; //struct size ~200. Slightly slower if > 30-50 elements.
	
	[InlineArray(c_inlineCount)]
	struct _InlineArray { StartEnd _0; }
	
	readonly RStr _subject;
	readonly regexp _rx;
	readonly string _mark;
	readonly int _startNoK;
	readonly ushort _ngroups;
	readonly bool _isPartial;
	readonly StartEnd[] _am;
#pragma warning disable CS0649 //Field is never assigned to, and will always have its default value
	readonly _InlineArray _ai;
#pragma warning restore CS0649
	
	internal RXValueMatch(regexp rx, RStr subject, int rc, in Cpp.RegexMatch m) {
		if (m.mark != null) _mark = new(m.mark, 0, m.mark[-1]);
		if (rc < 0) return;
		_isPartial = rc == 0;
		_startNoK = m.startNoK;
		_rx = rx;
		_subject = subject;
		_ngroups = (ushort)m.vecCount;
		
		NativeMemory.Copy(m.vec, Unsafe.AsPointer(ref _ai), (nuint)(Math.Min(m.vecCount, c_inlineCount) * sizeof(StartEnd))); //note: span copy much slower here
		if (_ngroups > c_inlineCount) {
			_am = new StartEnd[m.vecCount - c_inlineCount];
			fixed (StartEnd* p = _am) NativeMemory.Copy(m.vec + c_inlineCount, p, (nuint)(_am.Length * sizeof(StartEnd)));
		}
	}
	
	internal RXValueMatch(RXMatch m) {
		_mark = m.Mark;
		_startNoK = m.StartNoK;
		_rx = m._rx;
		_subject = m.Subject;
		_ngroups = (ushort)m.GroupCountPlusOne;
		
		if (_ngroups > c_inlineCount) {
			_am = new StartEnd[_ngroups];
			for (int i = 0; i < _ngroups; i++) _am[i] = new(m[i].Start, m[i].End);
		} else {
			for (int i = 0; i < _ngroups; i++) _ai[i] = new(m[i].Start, m[i].End);
		}
	}
	
	/// <summary>
	/// Gets the subject string in which this match was found.
	/// </summary>
	public RStr Subject => _subject;
	
	/// <summary>
	/// Gets the number of groups in the regular expression, + 1 for the whole match.
	/// </summary>
	public int GroupCountPlusOne => _ngroups;
	
	/// <summary>
	/// Gets start offset of the match in the subject string.
	/// </summary>
	public int Start => _ai[0].start;
	
	/// <summary>
	/// Gets end offset of the match in the subject string.
	/// </summary>
	public int End => _ai[0].end;
	
	/// <summary>
	/// Gets length of the match in the subject string.
	/// </summary>
	public int Length => _ai[0].Length;
	
	/// <summary>
	/// Gets span of the subject string from <see cref="Start"/> to <see cref="End"/>.
	/// </summary>
	public RStr Chars => _subject.Slice(_ai[0].start, _ai[0].Length);
	
	/// <summary>
	/// Gets substring of the subject string from <see cref="Start"/> to <see cref="End"/>.
	/// </summary>
	/// <remarks>
	/// Note: creates new string each time.
	/// </remarks>
	public string Value => Chars.ToString();
	
	/// <summary>
	/// Returns <see cref="Value"/>.
	/// </summary>
	public override string ToString() => Value;
	
	/// <summary>
	/// Gets start offset of whole match regardless of <c>\K</c>.
	/// When the regular expression contains <c>\K</c>, this is less than <see cref="Start"/>.
	/// </summary>
	public int StartNoK => _startNoK;
	
	/// <inheritdoc cref="RXMatch.Mark"/>
	public string Mark => _mark;
	
	/// <summary>
	/// Returns <c>true</c> if this variable contains match info.
	/// Else only <see cref="Mark"/> can be possibly set; other properties cannot be used.
	/// </summary>
	public bool Exists => _rx != null;
	
	/// <inheritdoc cref="RXMatch.IsPartial"/>
	public bool IsPartial => _isPartial;
	
	StartEnd _Range(int group) {
		if ((uint)group >= _ngroups) throw new IndexOutOfRangeException();
		if (group < c_inlineCount) return _ai[group];
		return _am[group - c_inlineCount];
	}
	
	/// <summary>
	/// Gets group match info.
	/// </summary>
	/// <param name="group">1-based group index, or 0 for whole match.</param>
	/// <exception cref="IndexOutOfRangeException">Invalid <i>group</i>. Max valid value is <see cref="GroupCountPlusOne"/> minus one.</exception>
	public RXVGroup this[int group] => new(_subject, _Range(group));
	
	/// <summary>
	/// Gets group match info of a named group.
	/// </summary>
	/// <param name="group">The name of a named group. See <see cref="GroupNumberFromName(string)"/>.</param>
	/// <exception cref="ArgumentException">Group name not found.</exception>
	public RXVGroup this[string group] {
		get {
			int i = GroupNumberFromName(group);
			if (i < 0) throw new ArgumentException("Group name not found.");
			return this[i];
		}
	}
	
	/// <inheritdoc cref="RXMatch.GroupNumberFromName(string, out bool)"/>
	public int GroupNumberFromName(string group) => GroupNumberFromName(group, out _);
	
	/// <inheritdoc cref="RXMatch.GroupNumberFromName(string, out bool)"/>
	public int GroupNumberFromName(string group, out bool notUnique) {
		Not_.Null(group);
		return _rx.GroupNumberFromName_(group, false, null, this, out notUnique);
	}
	
	/// <inheritdoc cref="RXValueMatch.ExpandReplacement(string, StringBuilder)"/>
	public string ExpandReplacement(string repl) {
		if (repl.NE()) return repl;
		using (new StringBuilder_(out var b)) {
			ExpandReplacement_(repl, b);
			return b.ToString();
		}
	}
	
	/// <summary>
	/// Expands a replacement pattern.
	/// </summary>
	/// <param name="repl">
	/// Replacement pattern.
	/// Supports .NET regular expression substitution syntax. See <see cref="Regex.Replace(string, string, int)"/>.
	/// Also:
	/// <br/>• <c>$*</c> - the name of the last encountered mark.
	/// <br/>• <c>${+func}</c> etc - a function registered with <see cref="regexp.addReplaceFunc"/>.
	/// </param>
	/// <param name="b">Appends the expanded replacement here.</param>
	/// <exception cref="ArgumentException">
	/// - Invalid <c>$replacement</c>.
	/// - Used a <c>PARTIAL_</c> flag.
	/// - The regular expression contains <c>(?=...\K)</c>.
	/// </exception>
	/// <seealso cref="regexp.Replace(string, string, int, Range?, RXMatchFlags)"/>.
	public void ExpandReplacement(string repl, StringBuilder b) {
		if (repl.NE()) return;
		ExpandReplacement_(repl, b);
	}
	
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	internal void ExpandReplacement_(string repl, StringBuilder b) {
		fixed (char* s0fixed = repl) {
			char* s0 = s0fixed, s = s0, eos = s + repl.Length, e = s; //e is the end of s part added to b
			while (s < eos) {
				if (*s == '$') {
					if (s > e) { b.Append(e, (int)(s - e)); e = s; }
					
					char ch = *++s;
					
					if (ch == '$') { //escaped $
						e = s++;
						continue;
					}
					
					char* s1e = s; //for errors only
					int group = -1;
					if (ch == '{') { //${name} or ${number}
						char* t = ++s; while (t < eos && *t != '}') t++;
						if (t == eos) break;
						ch = *s;
						if (ch == '+') { //${+userFunc} or ${+userFunc(group)} or ${+userFunc(group, param)}
							s++;
							RStr funcName = default, funcParam = default;
							int groupNumber = 0;
							if (t[-1] == ')') {
								t--;
								var sArgs = s; while (sArgs < t && *sArgs != '(') sArgs++;
								if (sArgs < t) {
									funcName = new(s, (int)(sArgs - s));
									var sParam = ++sArgs; while (sParam < t && *sParam != ',') sParam++;
									groupNumber = _GetGroup(sArgs, sParam, this);
									if (groupNumber >= _ngroups) funcName = default;
									else if (sParam < t) {
										if (*++sParam == ' ') sParam++;
										funcParam = new(sParam, (int)(t - sParam));
									}
								}
								t++;
							} else {
								funcName = new(s, (int)(t - s));
							}
							
							if (funcName.IsEmpty || !regexp.GetReplaceFunc_(funcName, out var replFunc)) group = int.MaxValue;
							else replFunc(in this, groupNumber, funcParam, b);
						} else {
							group = _GetGroup(s, t, this);
						}
						
						int _GetGroup(char* start, char* end, in RXValueMatch vm) {
							if (Char.IsAsciiDigit(*start)) { //${number}. info: group name cannot start with a digit, then PCRE returns error.
								if (repl.ToIntSimple_(out int i, (int)(start - s0), out int numEnd) && s0 + numEnd == end) return i;
							} else { //${name}
								int i = vm._rx.GroupNumberFromName_(new(start, (int)(end - start)), true, null, vm, out _);
								if (i >= 0) return i;
							}
							return int.MaxValue;
						}
						
						s = t + 1;
					} else if (Char.IsAsciiDigit(ch)) { //$number
						if (repl.ToIntSimple_(out group, (int)(s - s0), out int numEnd)) s = s0 + numEnd;
						else group = int.MaxValue;
					} else {
						s++;
						if (ch == '`') { //part before match
							b.Append(_subject[..Start]);
						} else if (ch == '\'') { //part after match
							b.Append(_subject[End..]);
						} else if (ch == '&') { //whole match
							group = 0;
						} else if (ch == '+') { //last group
							group = _ngroups - 1;
						} else if (ch == '_') { //subject
							b.Append(_subject);
						} else if (ch == '*') { //last mark
							b.Append(Mark);
						} else group = int.MaxValue;
					}
					
					if (group >= 0) {
						//if $invalid, throw exception. Would be harmful to ignore when replacing in multiple files.
						if (group >= _ngroups) throw new ArgumentException($"Invalid regex replacement: {new string(--s1e, 0, (int)(s - s1e))}");
						
						var g = _Range(group);
						b.Append(_subject.Slice(g.start, g.Length));
					}
					
					e = s;
				} else s++;
			}
			
			int tail = (int)(eos - e);
			if (tail > 0) b.Append(e, tail);
		}
	}
}

/// <summary>
/// Regular expression group match info as a struct (no heap memory allocation).
/// Used with <see cref="RXValueMatch"/>, <see cref="regexp"/> and some <see cref="String"/> extension methods.
/// </summary>
/// <remarks>
/// Groups are regular expression parts enclosed in <c>()</c>. Except non-capturing parts, like <c>(?:...)</c> and <c>(?options)</c>. A <c>RXVGroup</c> variable contains info about a group found in the subject string: index, length, span.
/// 
/// Some groups specified in regular expression may not exist in the subject string even if it matches the regular expression. For example, regular expression <c>"A(\d+)?B"</c> matches string <c>"AB"</c>, but group <c>(\d+)</c> does not exist. Then <see cref="Exists"/> is <c>false</c>, <see cref="Start"/> -1, <see cref="Length"/> 0, <see cref="Value"/> <c>null</c>.
/// 
/// When a group matches multiple times, the <c>RXVGroup</c> variable contains only the last instance. For example, if subject is <c>"begin 12 345 67 end"</c> and regular expression is <c>(\d+ )+</c>, value of group 1 is <c>"67"</c>. If you need all instances (<c>"12"</c>, <c>"345"</c>, <c>"67"</c>), instead use .NET <see cref="Regex"/> and <see cref="Group.Captures"/>. Also you can get all instances with <see cref="regexp.Callout"/>.
/// </remarks>
public readonly ref struct RXVGroup {
	readonly RStr _subject;
	readonly int _index; //offset in _subject, or -1 if this group does not exist
	readonly int _len; //length, or 0 if this group match does not exist
	
	internal RXVGroup(RStr subject, StartEnd r) {
		_subject = subject;
		_index = r.start;
		_len = r.Length; //note: can be <0 if (?=...\K). It's OK.
	}
	
	internal RStr Subject_ => _subject;
	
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
	/// More info: <see cref="RXVGroup"/>.
	/// </summary>
	/// <remarks>
	/// Other way to detect it: if a group does not exist, its <see cref="Start"/> is -1.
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
	public RStr Chars => _len > 0 ? _subject.Slice(_index, _len) : (_index < 0 ? default : ""); //_len can be < 0
	
	/// <summary>
	/// Gets substring of the subject string from <see cref="Start"/> to <see cref="End"/>.
	/// </summary>
	/// <returns><c>null</c> if the group does not exist in the subject string (see <see cref="Exists"/>).</returns>
	/// <remarks>
	/// Creates new string each time. See also <see cref="Chars"/>.
	/// </remarks>
	public string Value => _len > 0 ? _subject.Slice(_index, _len).ToString() : (_index < 0 ? null : ""); //_len can be < 0
	
	/// <summary>
	/// Returns <see cref="Value"/>.
	/// </summary>
	public override string ToString() => Value;
}
