namespace Au.Types;

/// <summary>
/// The callback type used by <c>regexp</c> replacement methods.
/// The function is called for each regular expression match. It appends replacements.
/// </summary>
/// <param name="m">Match info.</param>
/// <param name="b">The resulting text. Contains the text up to the current match. Append the replacement here.</param>
public delegate void RXReplacer(in RXValueMatch m, StringBuilder b);

/// <summary>
/// The callback type used to implement custom functions in regular expression replacement syntax.
/// See <see cref="regexp.addReplaceFunc(string, RXReplaceFunc)"/>.
/// </summary>
/// <param name="m">Match info.</param>
/// <param name="group">Group number <i>g</i>, if the replacement expression is <c>${+name(g)}</c> or <c>${+name(g, v)}</c>; otherwise 0.</param>
/// <param name="param">String <i>v</i>, if replacement expression is like <c>${+name(g, v)}</c>; otherwise <c>default</c>.</param>
/// <param name="b">The resulting text. Contains the text before the current match and the expanded replacement text up to this function. Append the function result here.</param>
public delegate void RXReplaceFunc(in RXValueMatch m, int group, RStr param, StringBuilder b);

/// <summary>
/// The type of the <i>count</i> parameter of regular expression "replace" methods.
/// Can specify minimal or/and maximal count.
/// Implicit conversion form <c>int</c> (max count).
/// </summary>
public readonly struct RXCount {
	readonly int _min, _max;
	
	/// <summary>
	/// Sets minimal and/or maximal count.
	/// </summary>
	/// <param name="min">If not 0, the replace method throws <see cref="NotFoundException"/> if found zero or less than <i>min</i> matches.</param>
	/// <param name="max">If not negative, the replace method replaces maximum the first <i>max</i> matches.</param>
	public RXCount(int min = 0, int max = -1) {
		if (min < 0 || (max < min && max >= 0)) throw new ArgumentOutOfRangeException("min");
		_min = min;
		_max = max + 1;
	}
	
	RXCount(int max) {
		_max = max + 1;
	}
	
	/// <summary>
	/// This implicit conversion from int operator returns a <c>RXCount</c> that specifies maximal count of replacements.
	/// </summary>
	/// <param name="max"></param>
	public static implicit operator RXCount(int max) => new(max);
	
	///
	public int Min => _min;
	
	///
	public int Max => _max - 1; //0 -> -1 if default(RXCount)
}

#region callout

/// <summary>
/// Managed version of PCRE API struct <c>pcre2_callout_block</c>.
/// When you set <see cref="regexp.Callout"/>, your callout function's parameter is of this type.
/// </summary>
/// <remarks>
/// More info in PCRE help topic <see href="https://www.pcre.org/current/doc/html/pcre2callout.html">pcre2callout</see>.
/// Most properties are <c>pcre2_callout_block</c> fields as documented in PCRE help. Other properties and methods are easier/safer versions of unsafe fields like <c>offset_vector</c>.
/// </remarks>
public unsafe struct RXCalloutData {
#pragma warning disable 649 //field never assigned
	struct pcre2_callout_block {
		public int version;
		public readonly int callout_number, capture_top, capture_last;
		public readonly nint* vec;
		public readonly char* mark, subject;
		public readonly nint subject_length;
		public readonly nint start_match;
		public readonly nint current_position;
		public readonly nint pattern_position;
		public readonly nint next_item_length;
		public readonly nint callout_string_offset;
		public readonly nint callout_string_length;
		public readonly char* callout_string;
		public readonly int callout_flags;
	}
#pragma warning restore 649
	
	//We use pointer instead of adding pcre2_callout_block fields to this struct. Other ways are not good:
	//	Passing whole block to the final callback by value is slow (104 bytes, tested speed). Also then cannot have Result like now.
	//	With 'in' fast, but then users have to declare lambda parameters like 'in RXCalloutData d'. Now just 'd'.
	pcre2_callout_block* _p;
	
	/// <summary>
	/// Sets the return value of the callout function, as documented in PCRE help topic <see href="https://www.pcre.org/current/doc/html/pcre2callout.html">pcre2callout</see>.
	/// </summary>
	/// <remarks>
	/// Default 0.
	/// If 1, matching fails at the current point, but the testing of other matching possibilities goes ahead, just as if a lookahead assertion had failed.
	/// If -1 (<c>PCRE2_ERROR_NOMATCH</c>), the match function returns <c>false</c> (no match). Values less tan -2 are PCRE error codes and cause exception.
	/// </remarks>
	public int Result { set => _p->version = value; internal get => _p->version; }
	
	internal RXCalloutData(void* calloutBlock) {
		_p = (pcre2_callout_block*)calloutBlock;
		Result = 0;
	}
	
	/// <summary>
	/// Callout number, eg 5 for <c>"(?C5)"</c>.
	/// More info in PCRE help topic <see href="https://www.pcre.org/current/doc/html/pcre2callout.html">pcre2callout</see>.
	/// </summary>
	public int callout_number => _p->callout_number;
	
	/// <summary>
	/// One more than the number of the highest numbered captured group so far.
	/// More info in PCRE help topic <see href="https://www.pcre.org/current/doc/html/pcre2callout.html">pcre2callout</see>.
	/// </summary>
	public int capture_top => _p->capture_top;
	
	/// <summary>
	/// The number of the most recently captured group.
	/// More info in PCRE help topic <see href="https://www.pcre.org/current/doc/html/pcre2callout.html">pcre2callout</see>.
	/// </summary>
	public int capture_last => _p->capture_last;
	
	/// <summary>
	/// Flags.
	/// 1 <c>PCRE2_CALLOUT_STARTMATCH</c>, 2 <c>PCRE2_CALLOUT_BACKTRACK</c>.
	/// More info in PCRE help topic <see href="https://www.pcre.org/current/doc/html/pcre2callout.html">pcre2callout</see>.
	/// </summary>
	public int callout_flags => _p->callout_flags;
	
	/// <summary>
	/// The offset within the subject string at which the current match attempt started. But depends on <c>\K</c> etc.
	/// More info in PCRE help topic <see href="https://www.pcre.org/current/doc/html/pcre2callout.html">pcre2callout</see>.
	/// </summary>
	public int start_match => (int)_p->start_match;
	
	/// <summary>
	/// The current offset within the subject string.
	/// </summary>
	public int current_position => (int)_p->current_position;
	
	/// <summary>
	/// The offset in the regular expression to the next item to be matched.
	/// </summary>
	public int pattern_position => (int)_p->pattern_position;
	
	/// <summary>
	/// The length of the next item to be processed in the regular expression.
	/// More info in PCRE help topic <see href="https://www.pcre.org/current/doc/html/pcre2callout.html">pcre2callout</see>.
	/// </summary>
	public int next_item_length => (int)_p->next_item_length;
	
	/// <summary>
	/// The callout string offset in the regular expression. Used with callouts like <c>"(?C'calloutString')"</c>.
	/// More info in PCRE help topic <see href="https://www.pcre.org/current/doc/html/pcre2callout.html">pcre2callout</see>.
	/// </summary>
	public int callout_string_offset => (int)_p->callout_string_offset;
	
	/// <summary>
	/// The callout string, eg <c>"xyz"</c> for <c>"(?C'xyz')"</c>.
	/// More info in PCRE help topic <see href="https://www.pcre.org/current/doc/html/pcre2callout.html">pcre2callout</see>.
	/// </summary>
	public string callout_string => _p->callout_string == null ? null : new string(_p->callout_string, 0, (int)_p->callout_string_length);
	
	/// <summary>
	/// The most recently passed <c>(*MARK)</c>, <c>(*PRUNE)</c>, or <c>(*THEN)</c> item in the match, or <c>null</c> if no such items have been passed.
	/// More info in PCRE help topic <see href="https://www.pcre.org/current/doc/html/pcre2callout.html">pcre2callout</see>.
	/// </summary>
	public string mark => _p->mark == null ? null : new string(_p->mark);
	
	/// <summary>
	/// Gets the start index and length of the specified group in the subject string.
	/// </summary>
	/// <param name="group">Group number (1-based index).</param>
	/// <exception cref="ArgumentOutOfRangeException"><i>group</i> must be > 0 and &lt; <see cref="capture_top"/>.</exception>
	public (int index, int length) Group(int group) {
		if (group <= 0 || group >= _p->capture_top) throw new ArgumentOutOfRangeException(nameof(group), "Must be > 0 and < capture_top.");
		var v = _p->vec;
		int i = (int)v[group *= 2];
		return (i, (int)v[group + 1] - i);
	}
	
	/// <summary>
	/// Gets the value (substring) of the specified group.
	/// </summary>
	/// <param name="group">Group number (1-based index).</param>
	/// <exception cref="ArgumentOutOfRangeException"><i>group</i> must be > 0 and &lt; <see cref="capture_top"/>.</exception>
	public string GroupValue(int group) {
		var (i, len) = Group(group);
		if (i < 0) return null;
		if (len == 0) return "";
		return new string(_p->subject, i, len);
	}
	
	/// <summary>
	/// Gets the start index and length of the most recently captured group in the subject string.
	/// </summary>
	public (int index, int length) LastGroup => Group(_p->capture_last);
	
	/// <summary>
	/// Gets the value (substring) of the most recently captured group.
	/// </summary>
	public string LastGroupValue => GroupValue(_p->capture_last);
}

#endregion

#pragma warning disable 1591 //no XML doc
/// <summary>
/// Flags for <see cref="regexp"/> constructor.
/// Documented in PCRE help topic <see href="https://www.pcre.org/current/doc/html/pcre2api.html">pcre2api</see>.
/// </summary>
/// <remarks>
/// Many options also can be specified in regular expression (RE):
/// - These can be anywhere in RE: <c>(?i)</c> <c>CASELESS</c>, <c>(?m)</c> <c>MULTILINE</c>, <c>(?s)</c> <c>DOTALL</c>, <c>(?n)</c> <c>NO_AUTO_CAPTURE</c>, <c>(?x)</c> <c>EXTENDED</c>, <c>(?xx)</c> <c>EXTENDED_MORE</c>, <c>(?J)</c> <c>DUPNAMES</c>, <c>(?U)</c> <c>UNGREEDY</c>. Can be multiple, like <c>(?ms)</c>. Can be unset, like <c>(?-i)</c>. RE <c>"\Qtext\E"</c> is like RE <c>"text"</c> with flag <c>LITERAL</c>.
/// - Instead of <c>ANCHORED</c> can be used <c>\G</c> at the start of RE. Or <c>^</c>, except in multiline mode.
/// - Instead of <c>ENDANCHORED</c> can be used <c>\z</c> at the end of RE. Or <c>$</c>, except in multiline mode.
/// - Flag UTF is implicitly added if RE contains non-ASCII characters and there is no flag <c>NEVER_UTF</c>.
/// - These must be at the very start and are named like flags: <c>(*UTF)</c>, <c>(*UCP)</c>, <c>(*NOTEMPTY)</c>, <c>(*NOTEMPTY_ATSTART)</c>, <c>(*NO_AUTO_POSSESS)</c>, <c>(*NO_DOTSTAR_ANCHOR)</c>, <c>(*NO_START_OPT)</c>.
/// - More info in <see href="https://www.pcre.org/current/doc/html/pcre2pattern.html">PCRE syntax reference</see>.
/// 
/// Some of <c>RXFlags</c> flags also exist in <see cref="RXMatchFlags"/>. You can set them either when calling <see cref="regexp"/> constructor or when calling <see cref="regexp"/> functions that have parameter <i>more</i>. You can use different flags for each function call with the same <see cref="regexp"/> variable.
/// </remarks>
[Flags]
public enum RXFlags : ulong {
	/// <summary>Match only at the first position</summary>
	ANCHORED = 0x80000000,
	
	/// <summary>Pattern can match only at end of subject</summary>
	ENDANCHORED = 0x20000000,
	
	/// <summary>Do not check the pattern for UTF validity</summary>
	NO_UTF_CHECK = 0x40000000,
	
	/// <summary>Allow empty classes</summary>
	ALLOW_EMPTY_CLASS = 0x00000001,
	
	/// <summary>Alternative handling of <c>\u</c>, <c>\U</c>, and <c>\x</c></summary>
	ALT_BSUX = 0x00000002,
	
	/// <summary>Compile automatic callouts</summary>
	AUTO_CALLOUT = 0x00000004,
	
	/// <summary>Do caseless matching</summary>
	CASELESS = 0x00000008,
	
	/// <summary><c>$</c> not to match newline at end</summary>
	DOLLAR_ENDONLY = 0x00000010,
	
	/// <summary><c>.</c> matches anything including newlines</summary>
	DOTALL = 0x00000020,
	
	/// <summary>Allow duplicate names for subpatterns</summary>
	DUPNAMES = 0x00000040,
	
	/// <summary>Ignore white space and <c>#</c> comments</summary>
	EXTENDED = 0x00000080,
	
	/// <summary>Force matching to be before newline</summary>
	FIRSTLINE = 0x00000100,
	
	/// <summary>Match unset backreferences</summary>
	MATCH_UNSET_BACKREF = 0x00000200,
	
	/// <summary><c>^</c> and <c>$</c> match newlines within data</summary>
	MULTILINE = 0x00000400,
	
	/// <summary>Lock out <c>UCP</c>, e.g. via <c>(*UCP)</c></summary>
	NEVER_UCP = 0x00000800,
	
	/// <summary>Lock out <c>UTF</c>, e.g. via <c>(*UTF)</c></summary>
	NEVER_UTF = 0x00001000,
	
	/// <summary>Disable numbered capturing paren-theses (named ones available)</summary>
	NO_AUTO_CAPTURE = 0x00002000,
	
	/// <summary>Disable auto-possessification</summary>
	NO_AUTO_POSSESS = 0x00004000,
	
	/// <summary>Disable automatic anchoring for <c>.*</c></summary>
	NO_DOTSTAR_ANCHOR = 0x00008000,
	
	/// <summary>Disable match-time start optimizations</summary>
	NO_START_OPTIMIZE = 0x00010000,
	
	/// <summary>Use Unicode properties for <c>\d</c>, <c>\w</c>, etc</summary>
	UCP = 0x00020000,
	
	/// <summary>Invert greediness of quantifiers</summary>
	UNGREEDY = 0x00040000,
	
	/// <summary>
	/// Fully support Unicode text (case-insensitivity etc). More info in PCRE documentation topic <see href="https://www.pcre.org/current/doc/html/pcre2unicode.html">pcre2unicode</see>.
	/// This flag is implicitly added if regular expression contains non-ASCII characters and there is no flag <c>NEVER_UTF</c>.
	/// </summary>
	UTF = 0x00080000,
	
	/// <summary>Lock out the use of <c>\C</c> in patterns</summary>
	NEVER_BACKSLASH_C = 0x00100000,
	
	/// <summary>Alternative handling of <c>^</c> in multiline mode</summary>
	ALT_CIRCUMFLEX = 0x00200000,
	
	/// <summary>Process backslashes in verb names</summary>
	ALT_VERBNAMES = 0x00400000,
	
	//USE_OFFSET_LIMIT = 0x00800000, //used with pcre2_set_offset_limit(), but currently we don't support it
	
	/// <summary></summary>
	EXTENDED_MORE = 0x01000000,
	
	/// <summary>Pattern characters are all literal</summary>
	LITERAL = 0x02000000,
	
	/// <summary>Enable support for matching invalid UTF</summary>
	MATCH_INVALID_UTF = 0x04000000,
	
	/// <summary>Alternative extended character class syntax</summary>
	ALT_EXTENDED_CLASS = 0x08000000,
	
	//PCRE2_EXTRA_ flags.
	
	//EXTRA_ALLOW_SURROGATE_ESCAPES = 0x1L << 32, //not used with UTF-16
	//EXTRA_BAD_ESCAPE_IS_LITERAL = 0x2L << 32, //dangerous
	
	[EditorBrowsable(EditorBrowsableState.Never)] //bad name
	MATCH_WORD = 0x4L << 32,
	[EditorBrowsable(EditorBrowsableState.Never)] //bad name
	MATCH_LINE = 0x8L << 32,
	
	/// <summary>Pattern matches "words"</summary>
	EXTRA_MATCH_WORD = 0x4L << 32,
	
	/// <summary>Pattern matches whole lines</summary>
	EXTRA_MATCH_LINE = 0x8L << 32,
	
	//EXTRA_ALT_BSUX //noise
	//EXTRA_ALLOW_LOOKAROUND_BSK //fbc
	
	/// <summary>Disable mixed ASCII/non-ASCII case folding</summary>
	EXTRA_CASELESS_RESTRICT = 0x80L << 32,
	
	/// <summary><c>\d</c> remains ASCII in UCP mode</summary>
	EXTRA_ASCII_BSD = 0x100L << 32,
	
	/// <summary><c>\s</c> remains ASCII in UCP mode</summary>
	EXTRA_ASCII_BSS = 0x200L << 32,
	
	/// <summary><c>\w</c> remains ASCII in UCP mode</summary>
	EXTRA_ASCII_BSW = 0x400L << 32,
	
	/// <summary>POSIX classes remain ASCII in UCP mode</summary>
	EXTRA_ASCII_POSIX = 0x800L << 32,
	
	/// <summary><c>[:digit:]</c> and <c>[:xdigit:]</c> POSIX classes remain ASCII in UCP mode</summary>
	EXTRA_ASCII_DIGIT = 0x1000L << 32,
	
	/// <summary>Disallow callouts in pattern</summary>
	EXTRA_NEVER_CALLOUT = 0x8000L << 32,
	
	/// <summary>Use Turkish I case folding</summary>
	EXTRA_TURKISH_CASING = 0x10000L << 32,
	
	//EXTRA_PYTHON_OCTAL
	//EXTRA_NO_BS0 //rare
	
	//Match API flags. regexp ctor moves them to a field that later is combined with RXMatchFlags when calling the match API.
	
	/// <summary>Subject string is not the beginning of a line</summary>
	NOTBOL = 0x00000001L << 56, //hi byte of long
	
	/// <summary>Subject string is not the end of a line</summary>
	NOTEOL = 0x00000002L << 56,
	
	/// <summary>An empty string is not a valid match</summary>
	NOTEMPTY = 0x00000004L << 56,
	
	/// <summary>An empty string at the start of the subject is not a valid match</summary>
	NOTEMPTY_ATSTART = 0x00000008L << 56,
	
	/// <summary>Allow partial soft match. See <see cref="RXMatch.IsPartial"/>.</summary>
	PARTIAL_SOFT = 0x00000010L << 56,
	
	/// <summary>Allow partial hard match. See <see cref="RXMatch.IsPartial"/>.</summary>
	PARTIAL_HARD = 0x00000020L << 56,
}

/// <summary>
/// Flags for <see cref="regexp"/> class functions.
/// Documented in PCRE help topic <see href="https://www.pcre.org/current/doc/html/pcre2api.html">pcre2api</see>.
/// </summary>
/// <remarks>
/// These flags also exist in <see cref="RXFlags"/> (<see cref="regexp"/> constructor flags). You can set them either when calling constructor or when calling other functions.
/// </remarks>
[Flags]
public enum RXMatchFlags : uint {
	//These are the same as in RXFlags, and can be used either when compiling or when matching.
	
	/// <summary>Match only at the first position</summary>
	ANCHORED = 0x80000000,
	
	/// <summary>Pattern can match only at end of subject</summary>
	ENDANCHORED = 0x20000000,
	
	/// <summary>Do not check the subject for UTF validity</summary>
	NO_UTF_CHECK = 0x40000000,
	
	//These are only for matching. Also added to the hi int of RXFlags.
	
	/// <summary>Subject string is not the beginning of a line</summary>
	NOTBOL = 0x00000001,
	
	/// <summary>Subject string is not the end of a line</summary>
	NOTEOL = 0x00000002,
	
	/// <summary>An empty string is not a valid match</summary>
	NOTEMPTY = 0x00000004,
	
	/// <summary>An empty string at the start of the subject is not a valid match</summary>
	NOTEMPTY_ATSTART = 0x00000008,
	
	/// <summary>Allow partial soft match. See <see cref="RXMatch.IsPartial"/>.</summary>
	PARTIAL_SOFT = 0x00000010,
	
	/// <summary>Allow partial hard match. See <see cref="RXMatch.IsPartial"/>.</summary>
	PARTIAL_HARD = 0x00000020,
	
	//COPY_MATCHED_SUBJECT //this library does not use the PCRE API for wchich would need this
	//DISABLE_RECURSELOOP_CHECK //for PCRE testing
	//NO_JIT
}
#pragma warning restore 1591

internal static unsafe partial class Cpp {
	/// <summary>This and related API are documented in the C++ dll project.</summary>
	[DllImport("AuCpp.dll", CallingConvention = CallingConvention.Cdecl)]
	internal static extern nint Cpp_RegexCompile(string rx, nint len, RXFlags flags, out int codeSize, out BSTR errStr);
	
	[DllImport("AuCpp.dll", CallingConvention = CallingConvention.Cdecl)]
	internal static extern int Cpp_RegexDtor(IntPtr code);
	
	/// <summary>This and related API are documented in the C++ dll project.</summary>
	internal struct RegexMatch {
		public StartEnd* vec;
		public int vecCount;
		public int startNoK;
		public char* mark;
	}
	
	internal unsafe delegate int PcreCalloutT(void* calloutBlock, void* param);
	
	/// <summary>This and related API are documented in the C++ dll project.</summary>
	[DllImport("AuCpp.dll", CallingConvention = CallingConvention.Cdecl)]
	internal static extern int Cpp_RegexMatch(HandleRef code, char* s, nint len, nint start, RXMatchFlags flags,
		PcreCalloutT callout, out RegexMatch m, bool needM, out BSTR errStr);
	//note: don't use [MarshalAs(UnmanagedType.BStr)] out string errStr, it makes much slower.
	
	#region PCRE API
	
	//internal enum PCRE2_ERROR_
	//{
	//	PARTIAL = 0, //note: the PCRE API value is -2, but our C++ dll API then returns 0
	//	NOMATCH = -1,
	//	CALLOUT = -37,
	//	NOMEMORY = -48,
	//	NOUNIQUESUBSTRING = -50,
	//	//others not useful
	//}
	
	[DllImport("AuCpp.dll", CallingConvention = CallingConvention.Cdecl)]
	internal static extern int pcre2_pattern_info(HandleRef code, PCRE2_INFO_ what, void* where);
	
	[DllImport("AuCpp.dll", CallingConvention = CallingConvention.Cdecl)]
	internal static extern int pcre2_substring_nametable_scan(HandleRef code, char* name, ushort** first, ushort** last);
	
	internal enum PCRE2_INFO_ {
		ALLOPTIONS = 0,
		//ARGOPTIONS = 1,
		//BACKREFMAX = 2,
		//BSR = 3,
		CAPTURECOUNT = 4,
		//FIRSTCODEUNIT = 5,
		//FIRSTCODETYPE = 6,
		//FIRSTBITMAP = 7,
		//HASCRORLF = 8,
		//JCHANGED = 9,
		//JITSIZE = 10,
		//LASTCODEUNIT = 11,
		//LASTCODETYPE = 12,
		//MATCHEMPTY = 13,
		//MATCHLIMIT = 14,
		//MAXLOOKBEHIND = 15,
		//MINLENGTH = 16,
		//NAMECOUNT = 17,
		//NAMEENTRYSIZE = 18,
		//NAMETABLE = 19,
		//NEWLINE = 20,
		//DEPTHLIMIT = 21,
		//SIZE = 22,
		//HASBACKSLASHC = 23,
		//FRAMESIZE = 24,
		//HEAPLIMIT = 25,
	}
	
	#endregion
}
