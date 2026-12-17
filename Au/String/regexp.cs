
using System.Text.RegularExpressions; //for XML doc links

namespace Au;

/// <summary>
/// PCRE regular expression.
/// </summary>
/// <remarks>
/// PCRE is a regular expression library: <see href="https://www.pcre.org/"/>.
/// PCRE regular expression syntax: <see href="https://www.pcre.org/current/doc/html/pcre2pattern.html">full</see>, <see href="https://www.pcre.org/current/doc/html/pcre2syntax.html">short</see>.
/// Some websites with tutorials and info: <see href="https://www.rexegg.com/">rexegg</see>, <see href="https://www.regular-expressions.info/">regular-expressions.info</see>.
/// 
/// This class is an alternative to the .NET <see cref="Regex"/> class. The regular expression syntax is similar. PCRE has some features unavailable in .NET, and vice versa. In most cases PCRE is faster. You can use any of these classes. Functions of <see cref="elm"/> class support only PCRE.
/// 
/// Terms used in this documentation and in names of functions and types:
/// - <i>regular expression</i> - regular expression string. Also known as <i>pattern</i>.
/// - <i>subject string</i> - the string in which to search for the regular expression. Also known as <i>input string</i>.
/// - <i>match</i> - the part (substring) of the subject string that matches the regular expression.
/// - <i>groups</i> - regular expression parts enclosed in <c>()</c>. Except non-capturing parts, like <c>(?:...)</c> and <c>(?options)</c>. Also known as <i>capturing group</i>, <i>capturing subpattern</i>. Often term <i>group</i> also is used for group matches.
/// - <i>group match</i> - the part (substring) of the subject string that matches the group. Also known as <i>captured substring</i>.
/// 
/// This library uses an unmanaged code dll <c>AuCpp.dll</c> that contains PCRE code. This class is a managed wrapper for it. The main PCRE API functions used by this class are <see href="https://www.pcre.org/current/doc/html/pcre2api.html">pcre2_compile and pcre2_match</see>. The <c>regexp</c> constructor calls <c>pcre2_compile</c> and stores the compiled code in the variable. Other <c>regexp</c> functions call <c>pcre2_match</c>. Compiling to native code (JIT) is not supported.
/// 
/// A <c>regexp</c> variable can be used by multiple threads simultaneously.
/// 
/// Also there are several <see cref="String"/> extension methods that use this class. The string variable is the subject string. These methods create and use cached <c>regexp</c> instances for speed. The <c>regexp</c> constructor does not use caching.
/// </remarks>
/// <example>
/// <code><![CDATA[
/// var s = "one two22, three333,four"; //subject string
/// var x = new regexp(@"\b(\w+?)(\d+)\b"); //regular expression
///  
///  print.it("//IsMatch:");
/// print.it(x.IsMatch(s));
///  
///  print.it("//Match:");
/// if(x.Match(s, out var m)) print.it(m.Value, m[1].Value, m[2].Value);
///  
///  print.it("//FindAll with foreach:");
/// foreach(var v in x.FindAll(s)) print.it(v.Value, v[1].Value, v[2].Value);
///  print.it("//FindAll, get only strings of group 2:");
/// print.it(x.FindAll(s, 2));
///  
///  print.it("//Replace:");
/// print.it(x.Replace(s, "'$2$1'"));
///  print.it("//Replace with callback:");
/// print.it(x.Replace(s, (in m, b) => b.Append(m.Value.Upper())));
///  print.it("//Replace with callback and ExpandReplacement:");
/// print.it(x.Replace(s, (in m, b) => {
/// 	if(m.Length > 5) m.ExpandReplacement("'$2$1'", b);
/// 	else b.Append(m[1].Chars);
/// }));
///  
///  print.it("//Split:");
/// print.it(new regexp(@" *, *").Split(s));
/// ]]></code>
///  Examples with <see cref="String"/> extension methods. 
/// <code><![CDATA[
/// var s = "one two22, three333,four"; //subject string
/// var rx = @"\b(\w+?)(\d+)\b"; //regular expression
///  
///  print.it("//RxIsMatch:");
/// print.it(s.RxIsMatch(rx));
///  
///  print.it("//RxMatch:");
/// if(s.RxMatch(rx, out var m)) print.it(m.Value, m[1].Value, m[2].Value);
///  
///  print.it("//RxMatch, get only string:");
/// if(s.RxMatch(rx, 0, out string s0)) print.it(s0);
///  print.it("//RxMatch, get only string of group 1:");
/// if(s.RxMatch(rx, 1, out string s1)) print.it(s1);
///  
///  print.it("//RxFindAll with foreach:");
/// foreach(var v in s.RxFindAll(rx)) print.it(v.Value, v[1].Value, v[2].Value);
///  
///  print.it("//RxFindAll with foreach, get only strings:");
/// foreach(var v in s.RxFindAll(rx, 0)) print.it(v);
///  print.it("//RxFindAll with foreach, get only strings of group 2:");
/// foreach(var v in s.RxFindAll(rx, 2)) print.it(v);
///  
///  print.it("//RxFindAll, get array:");
/// if(s.RxFindAll(rx, out var am)) foreach(var k in am) print.it(k.Value, k[1].Value, k[2].Value);
///  
///  print.it("//RxFindAll, get array of strings:");
/// if(s.RxFindAll(rx, 0, out var av)) print.it(av);
///  print.it("//RxFindAll, get array of group 2 strings:");
/// if(s.RxFindAll(rx, 2, out var ag)) print.it(ag);
///  
///  print.it("//RxReplace:");
/// print.it(s.RxReplace(rx, "'$2$1'"));
///  
///  print.it("//RxReplace with callback:");
/// print.it(s.RxReplace(rx, (in m, b) => b.Append(m.Value.Upper())));
///  print.it("//RxReplace with callback and ExpandReplacement:");
/// print.it(s.RxReplace(rx, (in m, b) => {
/// 	if(m.Length > 5) m.ExpandReplacement("'$2$1'", b);
/// 	else b.Append(m[1].Chars);
/// }));
///  
///  print.it("//RxReplace, get the number of replacements:");
/// if(0 != s.RxReplace(rx, "'$2$1'", out var s2)) print.it(s2);
///  
///  print.it("//RxSplit:");
/// print.it(s.RxSplit(@" *, *"));
/// ]]></code></example>
public unsafe class regexp {
	readonly IntPtr _codeUnsafe; //pcre2_code_16*. Don't pass to PCRE API directly, because then GC can collect this object
	Cpp.PcreCalloutT _pcreCallout; //our callout that calls the user's callout. This field protects the delegates from GC.
	readonly byte _matchFlags; //RXMatchFlags specified in hi byte of ctor flags
	
	internal HandleRef CodeHR_ => new HandleRef(this, _codeUnsafe); //pass this to PCRE API
	
	/// <summary>
	/// Compiles regular expression string.
	/// </summary>
	/// <param name="rx">Regular expression. Cannot be <c>null</c>.</param>
	/// <param name="flags">
	/// Options.
	/// Default 0. Flag UTF is implicitly added if <i>rx</i> contains non-ASCII characters and not used flag <c>NEVER_UTF</c>.
	/// </param>
	/// <exception cref="ArgumentNullException"></exception>
	/// <exception cref="ArgumentException">Invalid regular expression. Or failed to compile it for some other reason (unlikely).</exception>
	/// <remarks>
	/// Calls PCRE API function <see href="https://www.pcre.org/current/doc/html/pcre2api.html">pcre2_compile</see>.
	/// 
	/// PCRE regular expression syntax: <see href="https://www.pcre.org/current/doc/html/pcre2pattern.html">full</see>, <see href="https://www.pcre.org/current/doc/html/pcre2syntax.html">short</see>.
	/// 
	/// Examples in class help: <see cref="regexp"/>.
	/// </remarks>
	public regexp([ParamString(PSFormat.Regexp)] string rx, RXFlags flags = 0) {
		Not_.Null(rx);
		_matchFlags = (byte)((ulong)flags >> 56); flags = (RXFlags)((ulong)flags & 0xffffff_ffffffff);
		_codeUnsafe = Cpp.Cpp_RegexCompile(rx, rx.Length, flags, out int codeSize, out BSTR errStr);
		if (_codeUnsafe == default) throw new ArgumentException(errStr.ToStringAndDispose());
		GC.AddMemoryPressure(codeSize);
	}
	
	///
	~regexp() {
		//print.it("dtor");
		if (_codeUnsafe == default) return;
		int codeSize = Cpp.Cpp_RegexDtor(_codeUnsafe);
		GC.RemoveMemoryPressure(codeSize);
	}
	
	/// <summary>
	/// Sets callout callback function.
	/// </summary>
	/// <value>Callback function or <c>null</c>.</value>
	/// <remarks>
	/// Callouts can be used to:
	/// <br/>• Track the matching progress.
	/// <br/>• Get all instances of a group that can match multiple times.
	/// <br/>• Evaluate and reject some matches or match parts.
	/// <br/>• Etc.
	/// The callback function is called by <see cref="IsMatch"/>, <see cref="Match"/>, <see cref="FindAll"/>, <see cref="Replace"/>, <see cref="Split"/> and similar functions, when they reach callout points in regular expression. To insert callout points use <c>(?C)</c>, <c>(?C1)</c>, <c>(?C2)</c>, <c>(?C'name')</c> etc or pass flag <c>AUTO_CALLOUT</c> to the constructor.
	/// More info in PCRE help topic <see href="https://www.pcre.org/current/doc/html/pcre2callout.html">pcre2callout</see>.
	/// See also: <see href="https://www.rexegg.com/pcre-callouts.html"/>
	/// </remarks>
	/// <example>
	/// Track the matching progress.
	/// <code><![CDATA[
	/// var s = "text <a href='url'>link</a> text";
	/// var rx = @"(?C1)<a (?C2)href='.+?'>(?C3)[^<]*(?C4)</a>";
	/// var x = new regexp(rx);
	/// x.Callout = o => { print.it(o.callout_number, o.start_match, o.current_position, s[o.start_match..o.current_position], rx.Substring(o.pattern_position, o.next_item_length)); };
	/// print.it(x.IsMatch(s));
	/// ]]></code>
	/// Track the matching progress with flag <c>AUTO_CALLOUT</c>.
	/// <code><![CDATA[
	/// var s = "one 'two' three";
	/// var rx = @"'(.+?)'";
	/// var x = new regexp(rx, RXFlags.AUTO_CALLOUT);
	/// x.Callout = o => print.it(o.current_position, o.pattern_position, rx.Substring(o.pattern_position, o.next_item_length));
	/// print.it(x.IsMatch(s));
	/// ]]></code>
	/// Get all instances of a group that can match multiple times.
	/// <code><![CDATA[
	/// var s = "BEGIN 111 2222 333 END";
	/// var x = new regexp(@"^(\w+) (?:(\d+) (?C1))+(\w+)$");
	/// var a = new List<string>();
	/// x.Callout = o => a.Add(o.LastGroupValue);
	/// if(!x.Match(s, out var m)) { print.it("no match"); return; }
	/// print.it(m[1]);
	/// print.it(a); //all numbers. m[2] contains only the last number.
	/// print.it(m[3]);
	/// ]]></code>
	/// Evaluate and reject some matches or match parts. This code rejects matches longer than 5.
	/// <code><![CDATA[
	/// var s = "one 123-5 two 12-456 three 1-34 four";
	/// var x = new regexp(@"\b\d+-\d+\b(?C1)");
	/// x.Callout = o => { int len = o.current_position - o.start_match; /*print.it(len);*/ if(len > 5) o.Result = 1; };
	/// print.it(x.FindAll(s, 0));
	/// ]]></code>
	/// </example>
	public Action<RXCalloutData> Callout {
		set {
			lock (this) {
				if (value == null) {
					_pcreCallout = null;
				} else {
					_pcreCallout = (void* calloutBlock, void* param) => {
						var b = new RXCalloutData(calloutBlock);
						value(b);
						return b.Result;
					};
				}
			}
		}
	}
	
	/// <summary>
	/// Finds a named group and returns its 1-based index. Returns -1 if not found.
	/// </summary>
	/// <param name="groupName">
	/// Group name.
	/// In regular expression, to set name of group <c>(text)</c>, use <c>(?&lt;NAME&gt;text)</c>.
	/// </param>
	/// <exception cref="ArgumentNullException"></exception>
	/// <exception cref="ArgumentException">Multiple groups have this name.</exception>
	/// <seealso cref="RXMatch.GroupNumberFromName(string)"/>
	/// <seealso cref="RXMatch.GroupNumberFromName(string, out bool)"/>
	public int GetGroupNumberOf(string groupName) {
		Not_.Null(groupName);
		fixed (char* p = groupName) {
			int R = Cpp.pcre2_substring_nametable_scan(CodeHR_, p, null, null);
			if (R <= 0) {
				if (R == -50) throw new ArgumentException("Multiple groups have name " + groupName); //-50 PCRE2_ERROR_NOUNIQUESUBSTRING
				R = -1;
			}
			return R;
		}
	}
	
	/// <summary>
	/// Returns the highest capture group number in the regular expression. If <c>(?|</c> not used, this is also the total count of capture groups.
	/// </summary>
	public int GetMaxGroupNumber() {
		int R = 0;
		Cpp.pcre2_pattern_info(CodeHR_, Cpp.PCRE2_INFO_.CAPTURECOUNT, &R);
		return R;
	}
	
	//Calls Cpp_RegexMatch and returns its results.
	//Throws if it returns less than -1.
	//m.vec array is thread_local. Next call reallocates/overwrites it, except when called by a callout of the same call.
	//m.mark is set even if no match, if available.
	//s - subject. If null, returns -1.
	//rawFlags - pass flags as is. If false, calls _GetMatchFlags. If true, flags must be result of _GetMatchFlags.
	//group - 0 or group number. Used only to throw if invalid.
	int _PcreMatch(RStr s, int start, RXMatchFlags flags, bool rawFlags, out Cpp.RegexMatch m, bool needM, int group = 0) {
		if (s.IsNull()) { m = default; return -1; } //null
		fixed (char* p = s) {
			if (!rawFlags) flags = _GetMatchFlags(flags);
			int rc = Cpp.Cpp_RegexMatch(CodeHR_, p != null ? p : (char*)&p, s.Length, start, flags, _pcreCallout, out m, needM, out BSTR errStr);
			if (rc < -1) throw new AuException(errStr.ToStringAndDispose());
			if (group != 0 && rc >= 0 && (uint)group >= m.vecCount) throw new ArgumentOutOfRangeException(nameof(group));
			return rc;
			//print.it(rc);
			//info: 0 is partial match, -1 is no match, <-1 is error
		}
	}
	
	//Gets span and returns start.
	//If range is null, sets span = s and returns 0.
	//Else if range is invalid, throws ArgumentOutOfRangeException.
	//Else sets span.Length = range and returns 0. In any case span.Start is 0.
	static int _GetSpan(string s, Range? range, out RStr span) {
		span = s;
		if (!range.HasValue) return 0;
		var (i, end) = range.GetStartEnd(span.Length);
		if (end != span.Length) span = span[..end];
		return i;
	}
	
	static int _GetSpan(ref RStr span, Range? range) {
		if (!range.HasValue) return 0;
		var (i, end) = range.GetStartEnd(span.Length);
		if (end != span.Length) span = span[..end];
		return i;
	}
	
	RXMatchFlags _GetMatchFlags(RXMatchFlags matchFlags, bool throwIfPartial = false) {
		var f = (RXMatchFlags)_matchFlags | matchFlags;
		if (throwIfPartial) {
			if (0 != (f & (RXMatchFlags.PARTIAL_SOFT | RXMatchFlags.PARTIAL_HARD)))
				throw new ArgumentException("This function does not support PARTIAL_ flags.", nameof(matchFlags));
		}
		return f;
	}
	
	/// <summary>
	/// Returns <c>true</c> if string <i>s</i> matches this regular expression.
	/// </summary>
	/// <returns><c>true</c> if full or partial match. Partial match is possible if used a <c>PARTIAL_</c> flag.</returns>
	/// <param name="s">
	/// Subject string.
	/// If <c>null</c>, returns <c>false</c>, even if the regular expression matches empty string.
	/// </param>
	/// <param name="range">
	/// Start and end offsets in the subject string. If <c>null</c> (default), uses whole string.
	/// Examples: <c>i..j</c> (from <c>i</c> to <c>j</c>), <c>i..</c> (from <c>i </c>to the end), <c>..j</c> (from 0 to <c>j</c>).
	/// The subject part before the start index is not ignored if regular expression starts with a lookbehind assertion or anchor, eg <c>^</c> or <c>\b</c> or <c>(?&lt;=...)</c>. Instead of <c>^</c> you can use <c>\G</c> or flag <c>RXFlags.ANCHORED</c>. More info in PCRE documentation topic <see href="https://www.pcre.org/current/doc/html/pcre2api.html">pcre2api</see>, chapter "The string to be matched by pcre2_match()".
	/// The subject part after the end index is always ignored.
	/// </param>
	/// <param name="matchFlags">Options.
	/// The same options also can be set in <see cref="regexp"/> constructor's <i>flags</i>. Constructor's flags and <i>matchFlags</i> are added, which means that <i>matchFlags</i> cannot unset flags set by constructor.
	/// </param>
	/// <exception cref="ArgumentOutOfRangeException">Invalid <i>range</i>.</exception>
	/// <exception cref="AuException">The PCRE API function <c>pcre2_match</c> failed. Unlikely.</exception>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one two22 three333 four";
	/// var x = new regexp(@"\b(\w+?)(\d+)\b");
	/// print.it(x.IsMatch(s));
	/// ]]></code>
	/// </example>
	public bool IsMatch(RStr s, Range? range = null, RXMatchFlags matchFlags = 0) {
		int start = _GetSpan(ref s, range);
		return _PcreMatch(s, start, matchFlags, rawFlags: false, out _, needM: false) >= 0;
	}
	
	/// <summary>
	/// Returns <c>true</c> if string <i>s</i> matches this regular expression.
	/// Gets match info as <see cref="RXMatch"/>.
	/// </summary>
	/// <returns>
	/// <br/>• If full match, returns <c>true</c>, and <i>result</i> contains the match and all groups that exist in the regular expressions.
	/// <br/>• If partial match, returns <c>true</c>, and <i>result</i> contains the match without groups. Partial match is possible if used a <c>PARTIAL_</c> flag.
	/// <br/>• If no match, returns <c>false</c>, and <i>result</i> normally is <c>null</c>. But if a mark is available, <i>result</i> is an object with two valid properties - <see cref="RXMatch.Exists"/> (<c>false</c>) and <see cref="RXMatch.Mark"/>; other properties have undefined values or throw exception.
	/// </returns>
	/// <param name="result">Receives match info.</param>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one two22 three333 four";
	/// var x = new regexp(@"\b(\w+?)(\d+)\b");
	/// if(x.Match(s, out var m)) print.it(m.Value, m[1].Value, m[2].Value);
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="IsMatch"/>
	public bool Match(string s, out RXMatch result, Range? range = null, RXMatchFlags matchFlags = 0) {
		result = null;
		int start = _GetSpan(s, range, out var span);
		int rc = _PcreMatch(span, start, matchFlags, rawFlags: false, out var m, needM: true);
		if (rc >= 0 || m.mark != null) {
			result = new(this, s, rc, in m);
		}
		return rc >= 0;
	}
	
	/// <summary>
	/// Returns <c>true</c> if string <i>s</i> matches this regular expression.
	/// Gets whole match or some group, as <see cref="RXGroup"/> (start, end, value).
	/// </summary>
	/// <returns>
	/// <br/>• If full match, returns <c>true</c>, and <i>result</i> contains the match or the specified group.
	/// <br/>• If partial match, returns <c>true</c>. Partial match is possible if used a <c>PARTIAL_</c> flag. Then cannot get groups, therefore <i>group</i> should be 0.
	/// <br/>• If no match, returns <c>false</c>, and <i>result</i> is empty.
	/// </returns>
	/// <param name="s">
	/// Subject string.
	/// If <c>null</c>, returns <c>false</c>, even if the regular expression matches empty string.
	/// </param>
	/// <param name="group">
	/// Group number (1-based index) of result. If 0 - whole match.
	/// See also <see cref="GetGroupNumberOf"/>.
	/// </param>
	/// <exception cref="ArgumentOutOfRangeException">Invalid <i>group</i> or <i>range</i>.</exception>
	/// <exception cref="AuException">The PCRE API function <c>pcre2_match</c> failed. Unlikely.</exception>
	/// <remarks>
	/// This function is a simplified version of <see cref="Match(string, out RXMatch, Range?, RXMatchFlags)"/>.
	/// </remarks>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one two22 three333 four";
	/// var x = new regexp(@"\b(\w+?)(\d+)\b");
	/// if(x.Match(s, 0, out RXGroup g)) print.it(g.Value, g.Start);
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="Match(string, out RXMatch, Range?, RXMatchFlags)"/>
	public bool Match(string s, int group, out RXGroup result, Range? range = null, RXMatchFlags matchFlags = 0) {
		int start = _GetSpan(s, range, out var span);
		int rc = _PcreMatch(span, start, matchFlags, rawFlags: false, out var m, needM: true, group);
		if (rc < 0) {
			result = default;
			return false;
		}
		result = new RXGroup(s, m.vec[group]);
		return true;
	}
	
	/// <summary>
	/// Returns <c>true</c> if string <i>s</i> matches this regular expression.
	/// Gets whole match or some group, as string.
	/// </summary>
	/// <returns>
	/// <br/>• If full match, returns <c>true</c>, and <i>result</i> contains the value of the match or of the specifed group.
	/// <br/>• If partial match, returns <c>true</c>. Partial match is possible if used a <c>PARTIAL_</c> flag. Then cannot get groups, therefore <i>group</i> should be 0.
	/// <br/>• If no match, returns <c>false</c>, and <i>result</i> is <c>null</c>.
	/// </returns>
	/// <param name="s">
	/// Subject string.
	/// If <c>null</c>, returns <c>false</c>, even if the regular expression matches empty string.
	/// </param>
	/// <param name="result">Receives the match value.</param>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one two22 three333 four";
	/// var x = new regexp(@"\b(\w+?)(\d+)\b");
	/// if(x.Match(s, 0, out string v)) print.it(v);
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="Match(string, int, out RXGroup, Range?, RXMatchFlags)"/>
	public bool Match(string s, int group, out string result, Range? range = null, RXMatchFlags matchFlags = 0) {
		result = null;
		if (!Match(s, group, out RXGroup g, range, matchFlags)) return false;
		result = g.Value;
		return true;
	}
	
	/// <summary>
	/// Returns <c>true</c> if string span <i>s</i> matches this regular expression.
	/// Gets whole match or some group, as <see cref="StartEnd"/>.
	/// </summary>
	/// <inheritdoc cref="Match(string, int, out RXGroup, Range?, RXMatchFlags)"/>
	[EditorBrowsable(EditorBrowsableState.Never), ObsoleteInDebug] //use MatchV
	public bool Match(RStr s, int group, out StartEnd result, Range? range = null, RXMatchFlags matchFlags = 0) {
		int start = _GetSpan(ref s, range);
		int rc = _PcreMatch(s, start, matchFlags, rawFlags: false, out var m, needM: true, group);
		if (rc < 0) {
			result = default;
			return false;
		}
		result = m.vec[group];
		return true;
	}
	
	/// <summary>
	/// Returns <c>true</c> if string span <i>s</i> matches this regular expression.
	/// Writes match info to caller-allocated memory (array, stackalloc array, etc).
	/// </summary>
	/// <param name="result">Receives match info: main match in <c>result[0]</c> and group matches in other elements. <c>result.Length</c> must be equal to the number of groups + 1. If a group does not exists, the element's <c>start</c> and <c>end</c> are <c>-1</c>.</param>
	/// <exception cref="ArgumentOutOfRangeException">Invalid <i>range</i>.</exception>
	/// <exception cref="AuException">The PCRE API function <c>pcre2_match</c> failed. Unlikely.</exception>
	/// <exception cref="ArgumentException"><i>result</i> array too short.</exception>
	/// <inheritdoc cref="Match(string, out RXMatch, Range?, RXMatchFlags)" path="/param"/>
	[EditorBrowsable(EditorBrowsableState.Never), ObsoleteInDebug] //use MatchV
	public bool Match(RStr s, Span<StartEnd> result, Range? range = null, RXMatchFlags matchFlags = 0) {
		int start = _GetSpan(ref s, range);
		int rc = _PcreMatch(s, start, matchFlags, rawFlags: false, out var m, needM: true);
		if (rc >= 0 || m.mark != null) {
			if (result.Length < m.vecCount) throw new ArgumentException("result array too short");
			new Span<StartEnd>(m.vec, m.vecCount).CopyTo(result);
		}
		return rc >= 0;
	}
	
	/// <summary>
	/// Returns <c>true</c> if string <i>s</i> matches this regular expression.
	/// Gets match info as <see cref="RXValueMatch"/>.
	/// </summary>
	/// <returns>
	/// <br/>• If full match, returns <c>true</c>, and <i>result</i> contains the match and all groups that exist in the regular expressions.
	/// <br/>• If partial match, returns <c>true</c>, and <i>result</i> contains the match without groups. Partial match is possible if used a <c>PARTIAL_</c> flag.
	/// <br/>• If no match, returns <c>false</c>, and <i>result</i> is <c>default</c> or has only <see cref="RXValueMatch.Mark"/> set.
	/// </returns>
	/// <param name="result">Receives match info.</param>
	/// <remarks>
	/// This method differs from <see cref="Match(string, out RXMatch, Range?, RXMatchFlags)"/> only by the input and output types. It allocates no heap memory for results.
	/// </remarks>
	/// <inheritdoc cref="IsMatch"/>
	public bool MatchV(RStr s, out RXValueMatch result, Range? range = null, RXMatchFlags matchFlags = 0) {
		int start = _GetSpan(ref s, range);
		int rc = _PcreMatch(s, start, matchFlags, rawFlags: false, out var m, needM: true);
#pragma warning disable CS9091 //This returns local by reference but it is not a ref local
		result = (rc >= 0 || m.mark != null) ? new(this, s, rc, in m) : default;
#pragma warning restore CS9091 //This returns local by reference but it is not a ref local
		return rc >= 0;
	}
	
	#region FindAll
	
	//Used by FindAllX and ReplaceAllX to easily find matches in loop.
	struct _MatchEnum {
		readonly regexp _rx;
		readonly string _subject;
		Cpp.RegexMatch _m;
		RXMatchFlags _matchFlags;
		int _group, _from, _to, _maxCount, _rc;
		public int foundCount;
		
		//Throws if s is null or if invalid start/end or used 'partial' flags.
		public _MatchEnum(regexp rx, string s, int group, Range? range, RXMatchFlags matchFlags, int maxCount = -1) {
			Not_.Null(s);
			(_from, _to) = range.GetStartEnd(s.Length);
			_rx = rx;
			_subject = s;
			_group = group;
			_matchFlags = rx._GetMatchFlags(matchFlags, throwIfPartial: true);
			_maxCount = maxCount;
			foundCount = _rc = 0;
			_m = default;
		}
		
		//Calls Cpp_RegexMatch, remembers its results, increments foundCount if found.
		//Returns false if it returns -1. Throws if it returns < -1. Throws if invalid group.
		//To get results, use properties Match or GroupX. Don't call Next or any other match function before it.
		public bool Next() {
			if (foundCount >= (uint)_maxCount) return false;
			_rc = _rx._PcreMatch(_subject.AsSpan(0, _to), _from, _matchFlags, rawFlags: true, out _m, needM: true, _group);
			if (_rc < 0) return false;
			_SetNextFrom();
			_matchFlags |= RXMatchFlags.NO_UTF_CHECK;
			foundCount++;
			return true;
		}
		
		void _SetNextFrom() {
			var p = _m.vec[0]; //x=start, y=end
			_from = p.end;
			//empty match?
			if (_from <= p.start) {
				if (_from < p.start) throw new ArgumentException(@"This function does not support (?=...\K).");
				if (++_from < _to) {
					var c = _subject[_from];
					if (c == '\n') { //skip \n if inside \r\n
						if (_subject[_from - 1] == '\r') _from++;
					} else if ((c & 0xfc00) == 0xdc00) { //skip the second part of surrogate pair
						if (0 != (_rx._InfoAllOptions & RXFlags.UTF)) _from++;
					}
				}
				if (_from > _to) _maxCount = 0;
			}
		}
		
		public RXMatch Match => new(_rx, _subject, _rc, in _m);
		
		public StartEnd GroupR => _m.vec[_group];
		
		public RXGroup GroupG => new(_subject, GroupR);
		
		public string GroupS { get { var r = GroupR; return r.start < 0 ? null : _subject[r.start..r.end]; } }
		
#pragma warning disable CS9084 //Struct member returns 'this' or other instance members by reference
		public RXValueMatch MatchV => new(_rx, _subject, _rc, in _m);
#pragma warning restore CS9084 //Struct member returns 'this' or other instance members by reference
	}
	
	///
	public ref struct MatchEnumerator {
		readonly regexp _rx;
		readonly RStr _subject;
		Cpp.RegexMatch _m;
		RXMatchFlags _matchFlags;
		int _from, _rc;
		
		//Throws if s is null or if invalid start/end or used 'partial' flags.
		internal MatchEnumerator(regexp rx, RStr s, Range? range, RXMatchFlags matchFlags) {
			Not_.Null(s);
			(_from, int to) = range.GetStartEnd(s.Length);
			_subject = s[..to];
			_rx = rx;
			_matchFlags = rx._GetMatchFlags(matchFlags, throwIfPartial: true);
		}
		
		//Calls Cpp_RegexMatch, remembers its results.
		//Returns false if it returns -1. Throws if it returns < -1. Throws if invalid group.
		///
		public bool MoveNext() {
			_rc = _rx._PcreMatch(_subject, _from, _matchFlags, rawFlags: true, out _m, needM: true);
			if (_rc < 0) return false;
			_SetNextFrom();
			_matchFlags |= RXMatchFlags.NO_UTF_CHECK;
			return true;
		}
		
		void _SetNextFrom() {
			var p = _m.vec[0]; //x=start, y=end
			_from = p.end;
			//empty match?
			if (_from <= p.start) {
				if (_from < p.start) throw new ArgumentException(@"This function does not support (?=...\K).");
				if (++_from < _subject.Length) {
					var c = _subject[_from];
					if (c == '\n') { //skip \n if inside \r\n
						if (_subject[_from - 1] == '\r') _from++;
					} else if ((c & 0xfc00) == 0xdc00) { //skip the second part of surrogate pair
						if (0 != (_rx._InfoAllOptions & RXFlags.UTF)) _from++;
					}
				}
			}
		}
		
#pragma warning disable CS9084 //Struct member returns 'this' or other instance members by reference
		///
		public RXValueMatch Current => new(_rx, _subject, _rc, in _m);
#pragma warning restore CS9084 //Struct member returns 'this' or other instance members by reference
		
		///
		public MatchEnumerator GetEnumerator() => this;
	}
	
	/// <remarks>
	/// This method differs from <see cref="FindAll(string, Range?, RXMatchFlags)"/> only by the input and output types.
	/// Allocates no heap memory for results.
	/// </remarks>
	/// <inheritdoc cref="FindAll(string, Range?, RXMatchFlags)"/>
	public MatchEnumerator FindAllV(RStr s, Range? range = null, RXMatchFlags matchFlags = 0) {
		return new MatchEnumerator(this, s, range, matchFlags);
	}
	
	/// <summary>
	/// Finds all match instances of the regular expression.
	/// </summary>
	/// <returns>A lazy enumerable that can be used with <c>foreach</c>.</returns>
	/// <param name="s">Subject string. Cannot be <c>null</c>.</param>
	/// <exception cref="ArgumentNullException"><i>s</i> is <c>null</c>.</exception>
	/// <exception cref="ArgumentOutOfRangeException">Invalid <i>range</i>.</exception>
	/// <exception cref="ArgumentException">
	/// <br/>• Used a <c>PARTIAL_</c> flag.
	/// <br/>• The regular expression contains <c>(?=...\K)</c>.
	/// </exception>
	/// <exception cref="AuException">The PCRE API function <c>pcre2_match</c> failed. Unlikely.</exception>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one two22 three333 four";
	/// var x = new regexp(@"\b(\w+?)(\d+)\b");
	/// foreach(var m in x.FindAll(s)) print.it(m.Value, m[1].Value, m[2].Value);
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="IsMatch" path="/param"/>
	public IEnumerable<RXMatch> FindAll(string s, Range? range = null, RXMatchFlags matchFlags = 0) {
		var e = new _MatchEnum(this, s, 0, range, matchFlags);
		while (e.Next()) yield return e.Match;
	}
	
	/// <returns>A lazy <c>IEnumerable&lt;string&gt;</c> that can be used with <c>foreach</c>.</returns>
	/// <param name="group">
	/// Group number (1-based index) of results. If 0 - whole match.
	/// See also <see cref="GetGroupNumberOf"/>.
	/// </param>
	/// <exception cref="ArgumentNullException"><i>s</i> is <c>null</c>.</exception>
	/// <exception cref="ArgumentOutOfRangeException">Invalid <i>group</i> or <i>range</i>.</exception>
	/// <exception cref="ArgumentException">
	/// <br/>• Used a <c>PARTIAL_</c> flag.
	/// <br/>• The regular expression contains <c>(?=...\K)</c>.
	/// </exception>
	/// <exception cref="AuException">The PCRE API function <c>pcre2_match</c> failed. Unlikely.</exception>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one two three";
	/// var x = new regexp(@"\b\w+\b");
	/// foreach(var v in x.FindAll(s, 0)) print.it(v);
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="FindAll(string, Range?, RXMatchFlags)"/>
	public IEnumerable<string> FindAll(string s, int group, Range? range = null, RXMatchFlags matchFlags = 0) {
		var e = new _MatchEnum(this, s, group, range, matchFlags);
		while (e.Next()) yield return e.GroupS;
	}
	
	/// <returns>A lazy <c>IEnumerable&lt;RXGroup&gt;</c> that can be used with <c>foreach</c>.</returns>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one two three";
	/// var x = new regexp(@"\b\w+\b");
	/// foreach(var g in x.FindAllG(s, 0)) print.it(g.Start, g.Value);
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="FindAll(string, int, Range?, RXMatchFlags)"/>
	public IEnumerable<RXGroup> FindAllG(string s, int group, Range? range = null, RXMatchFlags matchFlags = 0) {
		var e = new _MatchEnum(this, s, group, range, matchFlags);
		while (e.Next()) yield return e.GroupG;
	}
	
	/// <summary>
	/// Finds all match instances of the regular expression. Gets array of <see cref="RXMatch"/>.
	/// </summary>
	/// <returns><c>true</c> if found 1 or more matches.</returns>
	/// <param name="result">Receives all found matches.</param>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one two22 three333 four";
	/// var x = new regexp(@"\b(\w+?)(\d+)\b");
	/// if(!x.FindAll(s, out var a)) { print.it("not found"); return; }
	/// foreach(var m in a) print.it(m.Value, m[1].Value, m[2].Value);
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="FindAll(string, Range?, RXMatchFlags)"/>
	public bool FindAll(string s, out RXMatch[] result, Range? range = null, RXMatchFlags matchFlags = 0) {
		result = FindAll(s, range, matchFlags).ToArray();
		return result.Length != 0;
	}
	
	/// <summary>
	/// Finds all match instances of the regular expression. Gets array of strings.
	/// </summary>
	/// <returns><c>true</c> if found 1 or more matches.</returns>
	/// <param name="result">Receives all found matches.</param>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one two three";
	/// var x = new regexp(@"\b\w+\b");
	/// if(!x.FindAll(s, 0, out var a)) { print.it("not found"); return; }
	/// foreach(var v in a) print.it(v);
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="FindAll(string, int, Range?, RXMatchFlags)"/>
	public bool FindAll(string s, int group, out string[] result, Range? range = null, RXMatchFlags matchFlags = 0) {
		result = FindAll(s, group, range, matchFlags).ToArray();
		return result.Length != 0;
	}
	
	/// <summary>
	/// Finds all match instances of the regular expression. Gets array of <see cref="RXGroup"/> (start, end, value).
	/// </summary>
	/// <returns><c>true</c> if found 1 or more matches.</returns>
	/// <param name="result">Receives all found matches.</param>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one two three";
	/// var x = new regexp(@"\b\w+\b");
	/// if(!x.FindAllG(s, 0, out var a)) { print.it("not found"); return; }
	/// foreach(var g in a) print.it(g.Start, g.Value);
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="FindAll(string, int, Range?, RXMatchFlags)"/>
	public bool FindAllG(string s, int group, out RXGroup[] result, Range? range = null, RXMatchFlags matchFlags = 0) {
		result = FindAllG(s, group, range, matchFlags).ToArray();
		return result.Length != 0;
	}
	
	#endregion
	
	#region Replace
	
	#region obsolete Replace overloads
	
	//Why these old overloads are obsolete/hidden:
	//- Changed the type and name of the count parameter. Could remove the first 2 overloads, but the changed parameter name would break caller code that uses the old parameter name.
	//- The old overloads with callback can produce too much garbage.
	
	/// <example></example>
	/// <inheritdoc cref="Replace(string, string, RXCount, Range?, RXMatchFlags)"/>
	[ObsoleteInDebug, EditorBrowsable(EditorBrowsableState.Never)]
	[OverloadResolutionPriority(-1)]
	public string Replace(string s, string repl = null, int maxCount = -1, Range? range = null, RXMatchFlags matchFlags = 0) {
		_Replace(s, out var R, repl, null, null, maxCount, range, matchFlags);
		return R;
	}
	
	/// <example></example>
	/// <inheritdoc cref="Replace(string, string, out string, RXCount, Range?, RXMatchFlags)"/>
	[ObsoleteInDebug, EditorBrowsable(EditorBrowsableState.Never)]
	[OverloadResolutionPriority(-1)]
	public int Replace(string s, string repl, out string result, int maxCount = -1, Range? range = null, RXMatchFlags matchFlags = 0) {
		return _Replace(s, out result, repl, null, null, maxCount, range, matchFlags);
	}
	
	/// <param name="replFunc">
	/// Callback function, eg lambda. Called for each found match. Returns the replacement.
	/// </param>
	/// <remarks>
	/// Note: allocates much memory for all <c>RXMatch</c> instances, and it makes slower too. Consider using <see cref="Replace(string, RXReplacer, RXCount, Range?, RXMatchFlags)"/> instead.
	/// </remarks>
	/// <example></example>
	/// <inheritdoc cref="Replace(string, RXReplacer, RXCount, Range?, RXMatchFlags)"/>
	//[ObsoleteInDebug] //no. Commonly used. Easier to use than the new overload with RXReplacer. In most cases users don't care about performance. My scripts use it a lot, but in new scripts prefer the new overload.
	public string Replace(string s, Func<RXMatch, string> replFunc, int maxCount = -1, Range? range = null, RXMatchFlags matchFlags = 0) {
		_Replace(s, out var R, null, replFunc, null, maxCount, range, matchFlags);
		return R;
	}
	
	/// <returns>The number of replacements made.</returns>
	/// <param name="result">The result string. Can be the same variable as the subject string.</param>
	/// <inheritdoc cref="Replace(string, Func{RXMatch, string}, int, Range?, RXMatchFlags)"/>
	[ObsoleteInDebug, EditorBrowsable(EditorBrowsableState.Never)] //rarely used
	public int Replace(string s, Func<RXMatch, string> replFunc, out string result, int maxCount = -1, Range? range = null, RXMatchFlags matchFlags = 0) {
		return _Replace(s, out result, null, replFunc, null, maxCount, range, matchFlags);
	}
	
	#endregion
	
	/// <summary>
	/// Finds and replaces all match instances of the regular expression.
	/// </summary>
	/// <returns>The result string.</returns>
	/// <param name="s">Subject string. Cannot be <c>null</c>.</param>
	/// <param name="repl">
	/// Replacement text, or pattern with substitutions like <c>$1</c>, or <c>""</c>.
	/// Supports .NET regular expression substitution syntax. See <see cref="Regex.Replace(string, string, int)"/>.
	/// Also:
	/// <br/>• <c>$*</c> - the name of the last encountered mark.
	/// <br/>• <c>${+func}</c> etc - a function registered with <see cref="regexp.addReplaceFunc"/>.
	/// </param>
	/// <param name="count">
	/// Can be:
	/// <br/>• <c>default</c> - replace all.
	/// <br/>• an <c>int</c> number - maximal count of replacements to make. If -1, replaces all.
	/// <br/>• a <see cref="RXCount"/> - minimal and/or maximal count of replacements to make. A single variable can be used multiple times and in multiple places; it's thread-safe.
	/// </param>
	/// <exception cref="ArgumentNullException"></exception>
	/// <exception cref="ArgumentOutOfRangeException">Invalid <i>range</i>.</exception>
	/// <exception cref="ArgumentException">
	/// - Invalid <c>$replacement</c>.
	/// - Used a <c>PARTIAL_</c> flag.
	/// - The regular expression contains <c>(?=...\K)</c>.
	/// </exception>
	/// <exception cref="NotFoundException">The <i>count</i> parameter is a <see cref="RXCount"/> with a non-zero minimal count, and found less than that.</exception>
	/// <exception cref="AuException">The PCRE API function <c>pcre2_match</c> failed. Unlikely.</exception>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one two22 three333 four";
	/// var x = new regexp(@"\b(\w+?)(\d+)\b");
	/// s = x.Replace(s, "'$2$1'");
	/// print.it(s);
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="IsMatch" path="/param"/>
	public string Replace(string s,
		[ParamString(PSFormat.RegexpReplacement)] string repl,
		RXCount count = default, Range? range = null, RXMatchFlags matchFlags = 0) {
		_Replace(s, out var R, repl, null, null, count, range, matchFlags);
		return R;
	}
	
	/// <returns>The number of replacements made.</returns>
	/// <param name="result">The result string. Can be the same variable as the subject string.</param>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one two22 three333 four";
	/// var x = new regexp(@"\b(\w+?)(\d+)\b");
	/// if (0 == x.Replace(s, "'$2$1'", out s)) print.it("not found");
	/// else print.it(s);
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="Replace(string, string, RXCount, Range?, RXMatchFlags)"/>
	public int Replace(string s,
		[ParamString(PSFormat.RegexpReplacement)] string repl,
		out string result, RXCount count = default, Range? range = null, RXMatchFlags matchFlags = 0) {
		return _Replace(s, out result, repl, null, null, count, range, matchFlags);
	}
	
	/// <summary>
	/// Finds and replaces all match instances of the regular expression. Uses a callback function.
	/// </summary>
	/// <param name="replFunc">
	/// Callback function, eg lambda. Called for each found match. Appends the replacement.
	/// In the callback function you can use <see cref="RXValueMatch.ExpandReplacement"/>.
	/// </param>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one two22 three333 four";
	/// var x = new regexp(@"\b(\w+?)(\d+)\b");
	/// s = x.Replace(s, (in m, b) => b.Append(m.Value(0).Upper()));
	/// print.it(s);
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="Replace(string, string, RXCount, Range?, RXMatchFlags)"/>
	public string Replace(string s, RXReplacer replFunc, RXCount count = default, Range? range = null, RXMatchFlags matchFlags = 0) {
		_Replace(s, out var R, null, null, replFunc, count, range, matchFlags);
		return R;
	}
	
	int _Replace(string s, out string result, string repl, Func<RXMatch, string> replFunc, RXReplacer replFuncV, RXCount count, Range? range, RXMatchFlags matchFlags) {
		StringBuilder b = null;
		StringBuilder_ bCache = default;
		int prevEnd = 0;
		int replType = 1; //0 empty, 1 simple, 2 with $, 3 callback, 4 callbackV
		
		var e = new _MatchEnum(this, s, 0, range, matchFlags, count.Max);
		while (e.Next()) {
			//init variables
			if (b == null) {
				bCache = new StringBuilder_(out b, s.Length + s.Length / 16 + 100);
				if (replFunc != null) replType = 3;
				else if (replFuncV != null) replType = 4;
				else if (repl.NE()) replType = 0;
				else if (repl.Contains('$')) replType = 2;
			}
			//append s part before this match
			var p = e.GroupR; //x=start, y=end
			int nBefore = p.start - prevEnd;
			if (nBefore != 0) b.Append(s, prevEnd, nBefore);
			prevEnd = p.end;
			//append replacement
			switch (replType) {
			case 1: b.Append(repl); break;
			case 2: e.MatchV.ExpandReplacement_(repl, b); break;
			case 3: b.Append(replFunc(e.Match)); break;
			case 4: replFuncV(e.MatchV, b); break;
			}
		}
		
		//append s part after last match
		if (e.foundCount != 0) {
			int nAfter = s.Length - prevEnd;
			if (nAfter > 0) b.Append(s, prevEnd, nAfter);
			result = b.ToString();
			bCache.Dispose();
		} else result = s;
		
		if (e.foundCount < count.Min) throw new NotFoundException(e.foundCount == 0 ? "0 matches." : $"Less than {count.Min} matches.");
		
		return e.foundCount;
	}
	
	/// <summary>
	/// Adds or replaces a function that is called when a regular expression replacement string contains <c>${+name}</c> or <c>${+name(g)}</c> or <c>${+name(g, v)}</c>, where <i>g</i> is group number or name and <i>v</i> is any string.
	/// </summary>
	/// <param name="name">A string used to identify the function. Can contain any characters except <c>'}'</c>, <c>'('</c> and <c>')'</c>.</param>
	/// <param name="replFunc">Callback function. Called for each found match. Appends the replacement.</param>
	/// <remarks>
	/// Useful when there is no way to use <see cref="Replace"/> overloads with a <i>replFunc</i> parameter. For example in Find/Replace UI.
	/// </remarks>
	/// <example>
	/// Create new script in editor and add this code. In <b>Properties</b> set role <c>editorExtension</c>. Run.
	/// Then in the <b>Find</b> panel in the replacement field you can use <c>${+Upper}</c>, <c>${+Upper(1)}</c>, <c>${+Upper(2)}</c> etc.
	/// <code><![CDATA[
	/// regexp.addReplaceFunc("Upper", (in m, g, v, b) => b.Append(m[g].Value.Upper())); //make uppercase
	/// ]]></code>
	/// Another example. Replacement pattern could be like <c>${+mul(0, 10)}</c>.
	/// <code><![CDATA[
	/// regexp.addReplaceFunc("mul", (in m, g, v, b) => b.Append((long.Parse(m[g].Chars) * long.Parse(v)).ToString())); //multiply by v
	/// ]]></code>
	/// </example>
	public static void addReplaceFunc(string name, RXReplaceFunc replFunc) {
		if (name.AsSpan().ContainsAny('(', ')', '}')) throw new ArgumentException("Contains ( ) or }");
		s_userReplFuncs[name] = replFunc;
	}
	
	static ConcurrentDictionary<string, RXReplaceFunc> s_userReplFuncs = new();
	static ConcurrentDictionary<string, RXReplaceFunc>.AlternateLookup<RStr> s_userReplFuncsLookup = s_userReplFuncs.GetAlternateLookup<RStr>();
	
	internal static bool GetReplaceFunc_(RStr name, out RXReplaceFunc f) => s_userReplFuncsLookup.TryGetValue(name, out f);
	
	//rejected: use pcre2_substitute. Not useful because: we cannot implement RXMatch.ExpandReplacement with it; we have addReplaceFunc.
	
	#endregion
	
	/// <summary>
	/// Returns an array of substrings that in the subject string are delimited by regular expression matches.
	/// </summary>
	/// <param name="s">Subject string. Cannot be <c>null</c>.</param>
	/// <param name="maxCount">Maximal count of substrings to get. The last substring contains the unsplit remainder of the subject string. If 0 (default) or negative, gets all.</param>
	/// <exception cref="ArgumentNullException"><i>s</i> is <c>null</c>.</exception>
	/// <exception cref="ArgumentOutOfRangeException">Invalid <i>range</i>.</exception>
	/// <exception cref="ArgumentException">
	/// <br/>• Used a <c>PARTIAL_</c> flag.
	/// <br/>• The regular expression contains <c>(?=...\K)</c>.
	/// </exception>
	/// <exception cref="AuException">The PCRE API function <c>pcre2_match</c> failed. Unlikely.</exception>
	/// <remarks>
	/// Element 0 of the returned array is <i>s</i> substring until the first match of the regular expression, element 1 is substring between the first and second match, and so on. If no matches, the array contains single element and it is <i>s</i>.
	/// </remarks>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one, two,three , four";
	/// var x = new regexp(@" *, *");
	/// var a = x.Split(s);
	/// for(int i = 0; i < a.Length; i++) print.it(i, a[i]);
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="IsMatch" path="/param"/>
	public string[] Split(string s, int maxCount = 0, Range? range = null, RXMatchFlags matchFlags = 0) {
		if (maxCount < 0) maxCount = 0;
		if (maxCount != 1) {
			var a = new List<string>();
			int prevEnd = 0;
			var e = new _MatchEnum(this, s, 0, range, matchFlags, maxCount - 1);
			while (e.Next()) {
				var p = e.GroupR;
				a.Add(s[prevEnd..p.start]);
				prevEnd = p.end;
			}
			if (e.foundCount > 0) {
				a.Add(s[prevEnd..]);
				return a.ToArray();
			}
		}
		return new string[] { s };
	}
	
	/// <summary>
	/// Returns <see cref="RXGroup"/> array of substrings delimited by regular expression matches.
	/// </summary>
	/// <example>
	/// <code><![CDATA[
	/// var s = "one, two,three , four";
	/// var x = new regexp(@" *, *");
	/// var a = x.SplitG(s);
	/// foreach(var v in a) print.it(v.Start, v.Value);
	/// ]]></code>
	/// </example>
	/// <inheritdoc cref="Split"/>
	public RXGroup[] SplitG(string s, int maxCount = 0, Range? range = null, RXMatchFlags matchFlags = 0) {
		if (maxCount < 0) maxCount = 0;
		if (maxCount != 1) {
			var a = new List<RXGroup>();
			int prevEnd = 0;
			var e = new _MatchEnum(this, s, 0, range, matchFlags, maxCount - 1);
			while (e.Next()) {
				var p = e.GroupR;
				a.Add(new RXGroup(s, prevEnd, p.start));
				prevEnd = p.end;
			}
			if (e.foundCount > 0) {
				a.Add(new RXGroup(s, prevEnd, s.Length));
				return a.ToArray();
			}
		}
		return new RXGroup[] { new RXGroup(s, 0, s.Length) };
	}
	
	//rejected: probably rarely used. Or need IEnumerable<string> too.
	//public IEnumerable<RXGroup> SplitE(string s, int maxCount = 0, Range? range = null, RXMatchFlags matchFlags = 0)
	//{
	//	if(maxCount< 0) maxCount = 0;
	//	if(maxCount != 1) {
	//		int prevEnd = 0;
	//		var e = new _MatchEnum(this, s, 0, range, matchFlags, maxCount - 1);
	//		while(e.Next()) {
	//			var p = e.GroupP;
	//			yield return new RXGroup(s, prevEnd, p.start);
	//			prevEnd = p.end;
	//		}
	//		if(e.foundCount > 0) {
	//			yield return new RXGroup(s, prevEnd, s.Length);
	//			yield break;
	//		}
	//	}
	//	yield return new RXGroup(s, 0, s.Length);
	//}
	
	/// <summary>
	/// Encloses string in <c>\Q \E</c> if it contains metacharacters <c>\^$.[|()?*+{</c> or if <i>always</i> == <c>true</c>.
	/// </summary>
	/// <param name="s">Can be <c>null</c>.</param>
	/// <param name="always">Enclose always, even if the string does not contain metacharacters. Should be <c>true</c> if the regular expression in which this string will be used has option "extended", because then whitespace is ignored and <c>#</c> is a special character too.</param>
	/// <remarks>
	/// Such enclosed substring in a regular expression is interpreted as a literal string.
	/// This function also escapes <c>\E</c>, so that it does not end the literal string.
	/// </remarks>
	public static string escapeQE(string s, bool always = false) {
		if (s == null) return s;
		if (always) goto g1;
		for (int i = 0; i < s.Length; i++) {
			char c = s[i];
			if ((c is >= '(' and <= '+') || c == '\\' || c == '.' || c == '?' || c == '{' || c == '[' || c == '|' || c == '$' || c == '^') goto g1;
			//this is slower
			//if(c < 128) {
			//	if(c < 64) {
			//		if(0 != (0b1000000000000000010011110001000000000000000000000000000000000000UL & (1UL << c))) goto g1;
			//	} else {
			//		if(0 != (0b0001100000000000000000000000000001011000000000000000000000000000UL & (1UL << (c - 64)))) goto g1;
			//	}
			//}
		}
		return s;
		g1:
		return @"\Q" + s.Replace(@"\E", @"\E\\E\Q") + @"\E";
	}
	
	/// <summary>
	/// Can be used with <c>RXMatch</c> (use <i>groups</i>) and <c>RXValueMatch</c> (use <i>vm</i>).
	/// </summary>
	internal int GroupNumberFromName_(RStr s, bool noNull, RXGroup[] groups, in RXValueMatch vm, out bool notUnique) {
		notUnique = false;
		if (s.Length is > 32 or < 1) return -1;
		int step; ushort* first, last;
		if (noNull) {
			var p = stackalloc char[33];
			s.CopyTo(new(p, 33)); p[s.Length] = '\0';
			step = Cpp.pcre2_substring_nametable_scan(CodeHR_, p, &first, &last);
		} else {
			fixed (char* p = s) step = Cpp.pcre2_substring_nametable_scan(CodeHR_, p, &first, &last);
		}
		if (step <= 0) return -1;
		int R = 0;
		notUnique = last > first;
		for (; first <= last; first += step) {
			int r = *first;
			if ((groups != null ? groups[r].Start : vm[r].Start) >= 0) return r; //return the first that is set
			if (R == 0) R = r; //if none is set, return the first
		}
		return R;
	}
	
	//Calls pcre2_pattern_info(ALLOPTIONS), which returns flags passed to the ctor and possibly modified by (*OPTION) and possibly added UTF if contains non-ASCII characters.
	//Actually RXFlags is long, where the high 32 bits is extended options. This func gets only the main options (the low 32 bits).
	RXFlags _InfoAllOptions {
		get {
			RXFlags R;
			Cpp.pcre2_pattern_info(CodeHR_, Cpp.PCRE2_INFO_.ALLOPTIONS, &R);
			return R;
		}
	}
}
