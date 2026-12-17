using Au.Controls;

namespace ToolLand;

class RegexWindow : InfoWindow { //KPopup
	public RegexWindow() : base(250) {
		Size = (800, 220);
		WindowName = "Regex";
		Name = "Ci.Regex"; //prevent hiding when activated
		CloseHides = true;
	}
	
	protected override void OnHandleCreated() {
		for (int i = 0; i < 2; i++) {
			var c = i == 0 ? this.Control1 : this.Control2;
			c.AaTags.AddStyleTag(".r", new() { textColor = 0xf08080 }); //red regex
			c.AaTags.AddLinkTag("+p", o => CurrentTopic = o); //link to a local info topic
			c.Call(Sci.SCI_SETWRAPSTARTINDENT, 4);
		}
		this.Control2.AaTags.AddStyleTag(".h", new() { backColor = 0xC0E0C0, bold = true, eolFilled = true }); //topic header
		this.Control2.AaTags.AddLinkTag("+a", o => TUtil.InsertTextIn(InsertInControl, o), new() { textColor = 0x0060E0, monospace = true }); //link that inserts a regex token
		this.Control1.AaTags.DefaultLinkStyle = new() { textColor = 0x0080FF, underline = false }; //remove underline from links
		
		_SetTocText();
		CurrentTopic = @"help";
		
		base.OnHandleCreated();
	}
	
	void _SetTocText() {
		this.Text = c_contentText.Remove(c_contentText.Find("\r\n\r\n-- "));
	}
	
	/// <summary>
	/// Opens an info topic or gets current topic name.
	/// </summary>
	public string CurrentTopic {
		get => _topic;
		set {
			if (value == _topic) return;
			_topic = value;
			string s;
			if (value.Starts("Note:")) {
				s = value;
			} else {
				s = c_contentText;
				if (!s.RxMatch($@"(?ms)^-- {_topic} --\R\R(.+?)\R-- ", 1, out s)) s = "";
				else s = s.Replace("{App.Settings.internetSearchUrl}", LA.App.Settings.internetSearchUrl);
			}
			this.Text2 = s;
		}
	}
	string _topic;
	
	public void Refresh() {
		_SetTocText();
		var s = _topic;
		_topic = null;
		CurrentTopic = s;
	}
	
	const string c_contentText = """
<+p help>Help<>
<+p options>Options<> <.r>(?imsnxUJ)<> and <.r>(*...)<>
<+p meta>Metacharacters<> <.r>^ $ . [ | ( ) * + ? { \<>
<+p escape>Escaped chars<> <.r>\^ \n<> etc and text <.r>\Q...\E<>
<+p charTypes>Character types, any char<> <.r>\d \w \s \R .<>
<+p charClasses>Character classes<> <.r>[abc]<> and <.r>(?[ext])<>
<+p repetition>Repetition quantifiers<> <.r>* + ? {n} {n,m}<>
<+p startEnd>Start/end of string/line/word<> <.r>^ $ \b<> etc
<+p or>OR operator<> <.r>A|B|C<>
<+p groups>Groups<> <.r>(...)<> and backreferences <.r>\1<>
<+p assertions>Follows/precedes<> <.r>(?=...)<> etc and <.r>\K<>

<b>Advanced and rarely used<>
<+p extended>Extended syntax<> <.r>(?x)<> and <.r>#comments<>
<+p conditional>Conditional groups<> <.r>(?(if)yes|no)<>
<+p subroutines>Subroutines, recursion<> <.r>(?&name) (?1) (?R)<>
<+p callouts>Callouts<> <.r>(?C) (?C0) (?C'text')<> etc
<+p backtracking>Backtracking control<> <.r>(*...)<>
<+p charProp>Unicode character properties<> <.r>\p{Xx}<>
<+p scripts>Unicode scripts<> <.r>\p{name}<> and <.r>(*sr:...)<>

<b>Replacement<>
<+p replace>Replacement<> <.r>$1 ${2} ${name} $$<> etc

-- help --

<.h>Help<>

<link https://www.pcre.org/current/doc/html/pcre2pattern.html>PCRE regex syntax<>
<link https://www.pcre.org/current/doc/html/pcre2syntax.html>PCRE regex syntax summary<>
<link https://www.pcre.org/current/doc/html/pcre2api.html#SEC20>PCRE2_ flags<>
<link https://www.pcre.org/current/doc/html/index.html>PCRE regex library reference<>
<link>http://www.rexegg.com/<>
<link>https://www.regular-expressions.info/<>
<link {App.Settings.internetSearchUrl}regular+expression+tester,+PCRE>Find regex test tools<>

-- options --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC15>Options<><>

<+a>(?i)<>  -  case-insensitive. In the Find panel this is default when 'Case' unchecked.
<+a>(?m)<>  -  <.r>^<> and <.r>$<> are start/end of a line. Default in the Find panel. Known as "multiline".
<+a>(?s)<>  -  <.r>.<> matches newlines (<.r>\r<>, <.r>\n<>) too. Known as "single-line" or "dotall".
<+a>(?n)<>  -  unnamed <.r>(...)<> groups are non-capturing, like <.r>(?:...)<>. Named still capturing: <.r>(?'name'...)<>.
<+a>(?x)<>  -  extended. Support <.r>#comments<> and ignore spaces/newlines, except in <.r>[...]<> and after <.r>\<>.
<+a>(?xx)<>  -  extended more. Like <.r>(?x)<> but also ignore spaces in <.r>[...]<> (but not newlines).
<+a>(?U)<>  -  ungreedy (lazy) quantifiers <.r>+ * ? {n}<> etc. For example makes <.r>.+<> the same as <.r>.+?<>.
<+a>(?J)<>  -  allow duplicate group names.

<b>How to remove options, set multiple, etc<>
<+a (?`|`)>(?msi)<>  -  set multiple options.
<+a (?-`|`)>(?-im)<>  -  remove options.
<+a (?`|`-)>(?si-m)<>  -  set and remove options.
<+a>(?^)<>  -  remove options <.r>imsnx<>.
<+a (?^`|`)>(?^im)<>  -  remove <.r>imsnx<> and add <.r>im<>.
<+a (?`|`:)>(?i:...)<>  -  another way to set options in non-capturing groups. The same as <.r>(?:(?i)...)<>.

These options can be set anywhere in regular expression and are applied until its end or until the end of the <.r>(...)<> group/assertion/etc or until unset.

Example regex: <.r>(?mi)^ab((?s).+?)cd(?-i)ef<>. Here option <.r>m<> is set for whole regex, option <.r>i<> until <.r>(?-i)<>, and option <.r>s<> added only in group <.r>(.+?)<>.

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC3>Start-of-regex options<><>
<+a>(*BSR_UNICODE)<>  -  <.r>\R<> matches any Unicode newline characters, not only <.r>\n<>, <.r>\r<> and <.r>\r\n<>.
<+a>(*ANY)<>  -  newline includes any Unicode newline characters, not only <.r>\n<>, <.r>\r<> and <.r>\r\n<>.
<+a>(*LF)<>  -  newline is only <.r>\n<>.
<+a>(*CR)<>  -  newline is only <.r>\r<>.
<+a>(*CRLF)<>  -  newline is only <.r>\r\n<>.
<+a>(*NOTEMPTY)<>  -  set this flag. See the links below.
<+a>(*NOTEMPTY_ATSTART)<>  -  set this flag.
<+a>(*NO_AUTO_POSSESS)<>  -  set this flag.
<+a>(*NO_DOTSTAR_ANCHOR)<>  -  set this flag.
<+a>(*NO_START_OPT)<>  -  set this flag.
<+a>(*UTF)<>  -  set this flag.
<+a>(*UCP)<>  -  set this flag.
<+a>(*EC)<>  -  enable UTS#18 extended character classes

These options can be set only at the start of regular expression. Example: <.r>(*ANY)(*UCP)regex<>.

With regular expression functions you can also use flags <help>Au.Types.RXFlags<> and <help>Au.Types.RXMatchFlags<>. There are flags for most <.r>(?...)<> and <.r>(*...)<> options and more. Options <.r>(?...)<> set in regular expression override function's flags.

<b>Links<>
<link https://www.pcre.org/current/doc/html/pcre2api.html#SEC20>API flags<>
<link https://www.pcre.org/current/doc/html/pcre2unicode.html>Unicode, (*UTF), (*UCP)<>

-- meta --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC4>Metacharacters<><>

<.r>^<>  -  start of string (or line, in multiline mode).
<.r>$<>  -  end of string (or line, in multiline mode).
<.r>.<>  -  match any character except newline (by default).
<.r>[<>  -  start character class definition.
<.r>|<>  -  start of alternative branch.
<.r>(<>  -  start group or control verb.
<.r>)<>  -  end group or control verb.
<.r>*<>  -  0 or more quantifier.
<.r>+<>  -  1 or more quantifier; also "possessive quantifier".
<.r>?<>  -  0 or 1 quantifier; also quantifier minimizer.
<.r>{<>  -  start min/max quantifier.
<.r>\<>  -  general escape character with several uses.

In extended mode also:
<.r>#<>  -  starts a line comment.

In a character class <.r>[...]<> the only metacharacters are:
<.r>^<>  -  negate the class, but only if the first character.
<.r>-<>  -  indicates character range.
<.r>]<>  -  terminates the character class.
<.r>[:class:]<>  -  POSIX character class.
<.r>\<>  -  general escape character.

-- escape --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC5>Escape sequences and literal text<><>

<.r>\<> makes the next metacharacter a literal character. It is an <i>escape sequence<>.

<+a>\^<>, <+a>\$<>, <+a>\.<>, <+a>\[<>, <+a>\|<>, <+a>\(<>, <+a>\)<>, <+a>\*<>, <+a>\+<>, <+a>\?<>, <+a>\{<>, <+a>\\<>  -  escape sequences for metacharacters.
<+a>\#<>, <+a>\ <> (space)  -  in extended mode also need these.
<+a>\^<>, <+a>\-<>, <+a>\]<>, <+a>\[<>, <+a>\\<>  -  in character classes <.r>[...]<> need only these.

<.r>\<> before any other ASCII non-alphanumeric character is ignored (removed).

Escape sequences for non-printing characters:

<+a>\n<>  -  linefeed (character code 10).
<+a>\r<>  -  carriage return (character code 13).
<+a>\r\n<>  -  Windows newline sequence. See also "any newline" <+p charTypes>\R<>.
<+a>\t<>  -  tab (character code 9).
<+a \x`|`>\xhh<>  -  character with hex character code hh.
<+a \x{`|`}>\x{hhhh}<>  -  character with hex character code hhhh.
<+a \N{U+`|`}>\N{U+hhhh}<>  -  character with Unicode hex code point hhhh.

<+a \Q`|`\E>\Q...\E<>  -  literal text.

Metacharacter <.r>\<> also has other uses. With regex functions use <c green>@"verbatim string"<> to avoid C# escape sequences for every <.r>\<>.

-- charTypes --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC7>Any character<>, <link https://www.pcre.org/current/doc/html/pcre2pattern.html#newlineseq>newlines<> and <link https://www.pcre.org/current/doc/html/pcre2pattern.html#genericchartypes>character types<><>

<+a>.<>  -  any character except newlines (<.r>\r<>, <.r>\n<>). Any character if option <.r>(?s)<>.
<+a>\N<>  -  any character except newlines, regardless of option <.r>(?s)<>.
<+a>\R<>  -  newline sequence <.r>\r\n<> or <.r>\n<> or <.r>\r<>. Not allowed in <.r>[...]<>.
<+a>\d<>  -  digit (ASCII 0-9).
<+a>\D<>  -  non-digit.
<+a>\w<>  -  word character (ASCII 0-9, A-Z, a-z, _).
<+a>\W<>  -  non-word character.
<+a>\s<>  -  white space character (space, tab, newlines \r \n, vertical tab, form feed).
<+a>\S<>  -  character that is not a white space character.
<+a>\h<>  -  horizontal white space character (space, tab).
<+a>\H<>  -  character that is not a horizontal white space character.
<+a>\v<>  -  vertical white space character (newlines).
<+a>\V<>  -  character that is not a vertical white space character.
<+a \p{`|`}>\p{Xx}<>  -  character with the Xx <+p charProp>property<> or in <+p scripts>script<>.
<+a \P{`|`}>\P{Xx}<>  -  character without the Xx <+p charProp>property<> or not in <+p scripts>script<>.
<+a>\X<>  -  Unicode extended grapheme cluster.

<b>Options<>  (must be at the start of regular expression)
<+a>(*UCP)<>  -  <.r>\d<>, <.r>\w<> and <.r>\s<> match not only ASCII characters. Flag <help Au.Types.RXFlags>RXFlags.UCP<>.
<+a>(*BSR_UNICODE)<>  -  <.r>\R<> matches any Unicode newline characters, not only <.r>\n<>, <.r>\r<> and <.r>\r\n<>.
<+a>(*ANY)<>, <+a>(*LF)<>, <+a>(*CR)<>, <+a>(*CRLF)<>  -  <+p>options<> for <.r>.<> and <.r>\N<>.

-- charClasses --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC9>Character classes<><>

<+a [`|`]>[abc]<>  -  character a, b or c.
<+a [^`|`]>[^abc]<>  -  any character except a, b, c.
<+a [^\r\n`|`]>[^abc\r\n]<>  -  any character except a, b, c and newlines.
<+a [`|`-]>[a-z]<>  -  one of characters in range a to z.
<+a [^`|`-]>[^a-z]<>  -  any character not in range a to z.

Can include several ranges, characters plus ranges, character types like <.r>\d<> (digit), escaped characters like <.r>\n<>, POSIX character classes like <.r>[:alpha:]<>. For literal <.r>^ - ] \<> use <.r>\^ \- \] \\<>.

<b>Examples<>
<+a>[_\d]<>  -  character _ and digits 0-9.
<+a>[^"\r\n\-]<>  -  any character except ", newlines and -.
<+a>[0-9A-Fa-f]<> or <+a>[[:xdigit:]]<>  -  a hexadecimal digit.
<+a>[A-Za-z_]\w+<> or <+a>[[:alpha:]_]\w+<>  -  a C# identifier.

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC12>POSIX character classes<> in <.r>[...]<><>
<+a>[:alnum:]<>  -  letters and digits.
<+a>[:alpha:]<>  -  letters.
<+a>[:ascii:]<>  -  character codes 0 - 127.
<+a>[:blank:]<>  -  space, tab.
<+a>[:cntrl:]<>  -  control characters.
<+a>[:digit:]<>  -  decimal digits (same as <.r>\d<>).
<+a>[:graph:]<>  -  printing characters, excluding space.
<+a>[:lower:]<>  -  lower case letters.
<+a>[:print:]<>  -  printing characters, including space.
<+a>[:punct:]<>  -  printing characters, except letters and digits and space.
<+a>[:space:]<>  -  white space (same as <.r>\s<>).
<+a>[:upper:]<>  -  upper case letters.
<+a>[:word:]<>  -  word characters (same as <.r>\w<>).
<+a>[:xdigit:]<>  -  hexadecimal digits.

See also: <+p charProp>Unicode character properties<> and <+p scripts>scripts<>.

<b>Options<>  (must be at the start of regular expression)
<+a>(*UCP)<>  -  include non-ASCII characters in POSIX classes and <.r>\w<> etc. Flag <help Au.Types.RXFlags>RXFlags.UCP<>. Also there are options and flags to exclude some.

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC10>Extended character classes<><>
<+a (?[`|`])>(?[...])<>  -  extended character class. Can contain multiple simple classes like <.r>\d<> or <.r>[...]<>, operators like <.r>-<>, and <.r>()<> for grouping.

<b>Examples<>
<+a>(?[\w -[xy]])<>  -  word characters except x and y.
<+a>(?[\w -[:upper:]])<>  -  word characters except uppercase letters.

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC11>UTS#18 extended character classes<><>
<+a>(*EC)<>  -  enable UTS#18 extended character classes. This must be at the start of regular expression.

<b>Examples<>
<+a>[\w--[xy]]<>  -  word characters except x and y.
<+a>[.\-\w--[:upper:]]<>  -  dot, hyphen and word characters except uppercase letters.

-- repetition --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC19>Repetition quantifiers<><>

<+a>?<>  -  0 or 1. Lazy <+a>??<>, possessive <+a>?+<>.
<+a>*<>  -  0 or more. Lazy <+a>*?<>, possessive <+a>*+<>.
<+a>+<>  -  1 or more. Lazy <+a>+?<>, possessive <+a>++<>.
<+a {`|`}>{n}<>  -  exactly n.
<+a {`|`,}>{n,m}<>  -  at least n, no more than m. Lazy <+a {`|`,}?>{n,m}?<>, possessive <+a {`|`,}+>{n,m}+<>.
<+a {`|`,}>{n,}<>  -  n or more. Lazy <+a {`|`,}?>{n,}?<>, possessive <+a {`|`,}+>{n,}+<>.

A quantifier after a character/group/etc specifies how many times it must match.
Examples: <.r><.r>.*<><> - 0 or more characters; <.r><.r>(\d{3}-)+<><> - 1 or more groups of 3 digits and -.

Quantifiers can be placed after:
  a character, such as <.r>c<> or <.r>\t<> (tab);
  <.r>.<> (any character except newline, or any character if option <.r>(?s)<>);
  a character type such as <.r>\d<> (digit) or <.r>\pL<> that matches a single character;
  <.r>\R<> (any newline sequence), <.r>\C<>, <.r>\X<>;
  a character class <.r>[...]<>;
  a group like <.r>(...)<> or <.r>(?:...)<> or assertion like <.r>(?=...)<> etc;
  a backreference, like <.r>\1<>;
  a subroutine call, like <.r>(?1)<> or <.r>(?R)<> or <.r>(?&name)<>.

Quantifiers can be greedy (default), lazy (with <.r>?<> or option <.r>(?U)<>) or possessive (with <.r>+<>).
• Greedy - as many as possible. For example regex <.r><.+><> matches <c green><ab> cd <ef><> in string <c green><ab> cd <ef> gh<>.
• Lazy - as few as possible. For example regex <.r><.+?><> matches <c green><ab><> in the above string.
• <link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC20>Possessive<> - once the regex part matched, it cannot be backtracked (retried smaller parts of it) when next regex part does not match; it can make faster. Greedy, ignores <.r>(?U)<>. The same as <+p groups>atomic groups<>, just simpler syntax.

-- startEnd --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#smallassertions>Start/end of string/line/word<><>

<+a>\b<>  -  word boundary.
<+a>\B<>  -  not a word boundary.
<+a>^<>  -  start of string; also start of a line in multiline mode (<+p options>option<> <.r>(?m)<>; default in Find panel).
<+a>$<>  -  end of string; also before newline at end of string; also end of a line in multiline mode.
<+a>\A<>  -  start of string. This and others below don't depend on multiline mode.
<+a>\Z<>  -  end of string; also before newline at end of string.
<+a>\z<>  -  end of string.
<+a>\G<>  -  when using a non-zero start index in string - at the start index; else same as <.r>\A<>. With 'find all' and 'replace all' functions it also is previous match's end.

A word boundary is between two characters that match <.r>\w<> (letters, digits and _) and <.r>\W<> (other characters), or between <.r>\w<> and start/end. By default only ASCII characters are considered word characters, therefore for example <.r>\b<> matches between an ASCII letter and non-ASCII letter. If used option <.r>(*UCP)<> or flag <help Au.Types.RXFlags>RXFlags.UCP<>, <.r>\w<> etc match not only ASCII characters.

Default newlines are any of <.r>\r\n<>, <.r>\n<> and <.r>\r<>. There are <+p>options<> to change it, and thus change the behaviour of <.r>^<>, <.r>$<> and <.r>\Z<>.

-- or --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC14>OR operator<><>

<.r>red|green|blue<>  -  red or green or blue.
<.r>red|green|<>  -  red or green or empty.

Often used in a group like <.r>(one|two)<> or in a "followed/preceded by" assertion like <.r>(?=one|two)<> etc.

-- groups --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC16>Groups<> and backreferences<>

<+a (`|`)>(...)<>  -  capturing group.
<+a (?'`|`')>(?'name'...)<>  -  named capturing group. Or <+a "(?<`|`>)">(?<name>...)<>, <+a "(?P<`|`>)">(?P<name>...)<>.
<+a (?:`|`)>(?:...)<>  -  non-capturing group.
<+a (?|`|`)>(?|...)<>  -  nested groups like A and B in <.r>(?|(A)s|(B))<> have the same number. Non-capturing.
<+a "(?>`|`)">(?>...)<> or <+a (*atomic:`|`)>(*atomic:...)<>  -  <link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC20>atomic non-capturing group<>.

Groups are used:
1. To localize/isolate several <+p or>alternatives<> like <.r>(one|two)<> or <+p>options<> like <.r>((?i)...)<>.
2. To get the matched substring with a regex function such as <help>regexp.Match<>.
3. To use the matched substring as a backreference, like <.r>\g{1}<>.
4. To use the matched substring in the <+p replace>replacement<>, like <.r>$1<> or <.r>${name}<>.
5. To reuse the group in regex as a <+p subroutines>subroutine<> or recursive pattern.
6. To match a group n times, like <.r>(...)+<> (1 or more) or <.r>(...)?<> (0 or 1).
7. And more.

Capturing groups have numbers starting from 1. Non-capturing groups don't have numbers and cannot be used to get substring, for backreferences, replacements, subroutines.

Groups can be nested, like <.r>(group1(group2))<>.

<link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC20>Atomic groups<> can be used to avoid unnecessary backtracking and thus improve performance. Once the group matched, it cannot be backtracked (retried to find alternative matches) when next regex part does not match. For simple cases can instead be used <+p repetition>possessive quantifiers<>, which is the same just simpler syntax.

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC21>Backreferences<><>
<+a \g`|`>\gn<>  -  reference to group n (1, 2, ...). Or <+a \`|`>\n<>, but can be ambiguous.
<+a \g{`|`}>\g{n}<>  -  reference to group n. Use when followed by a digit.
<+a \g-`|`>\g-n<> or <+a \g{-`|`}>\g{-n}<>  -  relative reference to a group started at the left.
<+a \g+`|`>\g+n<> or <+a \g{+`|`}>\g{+n}<>  -  relative reference to a group at the right.
<+a \k'`|`'>\k'name'<>  -  reference by name. Or <+a "\k<`|`>">\k<name><>, <+a \g{`|`}>\g{name}<>, <+a \k{`|`}>\k{name}<>, <+a (?P=`|`)>(?P=name)<>.

A backreference matches the same substring as the referenced group matched most recently.

-- assertions --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC22>Follows/precedes assertions<> and <link https://www.pcre.org/current/doc/html/pcre2pattern.html#resetmatchstart>setting the start of match<><>

<+a (?=`|`)>(?=...)<>  -  positive lookahead assertion. It means "followed by ...".
<+a (*pla:`|`)>(*pla:...)<> or <+a (*positive_lookahead:`|`)>(*positive_lookahead:...)<>  -  the same.
<+a (?!`|`)>(?!...)<>  -  negative lookahead assertion. It means "not followed by ...".
<+a (*nla:`|`)>(*nla:...)<> or <+a (*negative_lookahead:`|`)>(*negative_lookahead:...)<>  -  the same.
<+a (?<=`|`)>(?<=...)<>  -  positive lookbehind assertion. It means "preceded by ...".
<+a (*plb:`|`)>(*plb:...)<> or <+a (*positive_lookbehind:`|`)>(*positive_lookbehind:...)<>  -  the same.
<+a (?<!`|`)>(?<!...)<>  -  negative lookbehind assertion. It means "not preceded by ...".
<+a (*nlb:`|`)>(*nlb:...)<> or <+a (*negative_lookbehind:`|`)>(*negative_lookbehind:...)<>  -  the same.
<+a (*scs:(1)`|`)>(*scs:(group)...)<> or <+a (*scan_substring:(1)`|`)>(*scan_substring:(group)...)<>  -  (<link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC24>docs<>) the matched substring of group must also match .... Group: group number or +-relative or <.r>'name'<> or list. The ... regex must match at the start of the substring; use <.r>\z<> to also match at its end.

An assertion is a test on the string part following or preceding the current matching point that does not consume any characters. For example, regex <.r>ab(?=cd)<> matches ab followed by cd, but does not include cd in the reported match.

An assertion can contain several local "or" parts like <.r>(?=ab|cd)<>, local options like <.r>(?=(?i)...)<>, nested assertions. Several assertions (of any sort) may occur in succession. For example, <.r>(?<=\d{3})(?<!999)foo<> matches foo preceded by three digits that are not 999.

Lookbehind assertions ("preceded by") must be of a known length (max 255), for example <.r>(?<=abc)<> or <.r>(?<=abc|defgh)<> or <.r>(?<=\d{1,9})<>, but not <.r>(?<=.*)<> because <.r>.*<> can match a substring of any length.

Often instead of a lookbehind assertion can be used <.r>\K<>. It sets the reported start of match; the string part matched before <.r>\K<> is not included in the reported match. For example, instead of invalid regex <.r>(?<=\w*)\d<> use <.r>\w*\K\d<>.

-- extended --

<.h>Extended syntax and comments<>

If option <.r>(?x)<> is set, most white space characters (spaces, newlines, etc) in the regular expression are ignored, except when escaped (preceded by <.r>\<>) or inside a character class <.r>[...]<>. Option <.r>(?xx)<> allows spaces in <.r>[...]<> too. The <.r>#<> character starts a line comment. It makes easier to write and read big regular expressions: you can split it into multiple lines.

Example in normal mode:
<.r>one #two(?#comment)three<>

The same in extended mode can be written in multiple lines:
<.r>(?x)
one
\ \#two

#comment
three<>

<b>Comments<>
<+a #`|`>#comment<>  -  comment in extended mode.
<+a (?#`|`)>(?#comment)<>  -  comment in any mode.

<b>Links<>
<link https://www.pcre.org/current/doc/html/pcre2api.html#SEC20>Extended syntax (flag PCRE2_EXTENDED)<>

-- conditional --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC26>Conditional groups<><>

<+a (?(`|`))>(?(condition)yes-pattern)<>  -  "if condition is true then use yes-pattern".
<+a (?(`|`)|)>(?(condition)yes-pattern|no-pattern)<>  -  "if condition is true then use yes-pattern, else no-pattern".

Conditions:
<.r>n<>  -  reference to group n (1, 2, ...). True if the group has already been matched.
<+a -`|`>-n<>  -  relative reference to a group started at the left.
<+a +`|`>+n<>  -  relative reference to a group at the right.
<+a "'`|`'">'name'<>  -  reference to a named group. Or <+a "<`|`>"><name><>.
<+a>R<>  -  overall recursion.
<+a R`|`>Rn<>  -  specific numbered group recursion.
<+a R&`|`>R&name<>  -  specific named group recursion.
<+a ?`|`>assertion<>  -  <+p assertions>assertion<>. Example: <.r>(?(?=\d)yes|no)<>.
<+a VERSION=`|`.>VERSION=n.m<>  -  test PCRE2 version.
<+a "VERSION>=`|`.">VERSION>=n.m<>  -  test PCRE2 version.

-- subroutines --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC28>Subroutines and recursion<><>

<+a "(?`|`)">(?n)<>  -  call subroutine by group number n (1, 2, ...). Or <+a "\g'`|`'">\g'n'<>, <+a "\g<`|`>"><_>\g<n></_><>.
<+a "(?-`|`)">(?-n)<>  -  call subroutine by relative number. Or <+a "\g'-`|`'">\g'-n'<>, <+a "\g<-`|`>"><_>\g<-n></_><>.
<+a "(?+`|`)">(?+n)<>  -  call subroutine by relative number. Or <+a "\g'+`|`'">\g'+n'<>, <+a "\g<+`|`>"><_>\g<+n></_><>.
<+a "(?&`|`)">(?&name)<>  -  call subroutine by group name. Or <+a "\g'`|`'">\g'name'<>, <+a "\g<`|`>"><_>\g<name></_><>, <+a "(?P>`|`)">(?P>name)<>.
<+a>(?R)<>  -  recurse whole pattern.
<+a (?(DEFINE)(`|`))>(?(DEFINE)(subroutine))<>  -  define a subroutine; don't evaluate it now.

Recursive regex examples:
<+a>\(([^()]++|(?R))*\)<>  -  match a string enclosed in ( ) that may contain any number of enclosed substrings, like <c green>(...)<> or <c green>(..(..)+(..))<> or <c green>(..((..)..)..)<>.
<+a>(\(([^()]++|(?-2))*\))<>  -  the same as above when it is part of a larger regular expression.

A capturing group <.r>(...)<> can be reused in other parts of regular expression. It is like a subroutine that can be called like a function by its number or name. It also can be called recursively (from itself). Unlike a backreference (the substring captured by the referenced group), a subroutine call is like a copy of the group in the regular expression. For example, regex <.r>(\w+)-(?1)<> is the same as <.r>(\w+)-(?:\w+)<>; as well as <.r>(?(DEFINE)(\w+))(?1)-(?1)<> and <.r>(?(DEFINE)(?'word'\w+))(?&word)-(?&word)<>.

-- callouts --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC29>Callouts<><>

<+a>(?C)<>  -  callout (assumed number 0).
<+a (?C`|`)>(?Cn)<>  -  callout with numerical data n.
<+a (?C'`|`')>(?C'text')<>  -  callout with string data.

<b>Links<>
<help>regexp.Callout<>

-- backtracking --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC30>Backtracking control<><>

All backtracking control verbs may be in the form <.r>(*VERB:NAME)<>. For <.r>(*MARK)<> the name is mandatory, for the others it is optional. <.r>(*SKIP)<> changes its behaviour if <.r>:NAME<> is present. The others just set a name for passing back to the caller, but this is not a name that <.r>(*SKIP)<> can see. The following act immediately they are reached:

<+a>(*ACCEPT)<>  -  force successful match.
<+a>(*FAIL)<>  -  force backtrack; synonym <+a>(*F)<>.
<+a (*MARK:`|`)>(*MARK:NAME)<>  -  set name to be passed back; synonym <+a (*:`|`)>(*:NAME)<>.

The following act only when a subsequent match failure causes a backtrack to reach them. They all force a match failure, but they differ in what happens afterwards. Those that advance the start-of-match point do so only if the pattern is not anchored.

<+a>(*COMMIT)<>  -  overall failure, no advance of starting point.
<+a>(*PRUNE)<>  -  advance to next starting character.
<+a>(*SKIP)<>  -  advance to current matching position.
<+a (*SKIP:`|`)>(*SKIP:NAME)<>  -  advance to position corresponding to an earlier <.r>(*MARK:NAME)<>; if not found, the <.r>(*SKIP)<> is ignored.
<+a>(*THEN)<>  -  local failure, backtrack to next alternation.

The effect of one of these verbs in a group called as a subroutine is confined to the subroutine call.

-- charProp --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#uniextseq>Unicode character properties<><>

<+a>\pC<>  -  Other.
<+a>\p{Cc}<>  -  Control.
<+a>\p{Cf}<>  -  Format.
<+a>\p{Cn}<>  -  Unassigned.
<+a>\p{Co}<>  -  Private use.
<+a>\p{Cs}<>  -  Surrogate.

<+a>\pL<>  -  Letter.
<+a>\p{Ll}<>  -  Lower case letter.
<+a>\p{Lm}<>  -  Modifier letter.
<+a>\p{Lo}<>  -  Other letter.
<+a>\p{Lt}<>  -  Title case letter.
<+a>\p{Lu}<>  -  Upper case letter.
<+a>\p{L&}<>  -  Ll, Lu, or Lt.

<+a>\pM<>  -  Mark.
<+a>\p{Mc}<>  -  Spacing mark.
<+a>\p{Me}<>  -  Enclosing mark.
<+a>\p{Mn}<>  -  Non-spacing mark.

<+a>\pN<>  -  Number.
<+a>\p{Nd}<>  -  Decimal number.
<+a>\p{Nl}<>  -  Letter number.
<+a>\p{No}<>  -  Other number.

<+a>\pP<>  -  Punctuation.
<+a>\p{Pc}<>  -  Connector punctuation.
<+a>\p{Pd}<>  -  Dash punctuation.
<+a>\p{Pe}<>  -  Close punctuation.
<+a>\p{Pf}<>  -  Final punctuation.
<+a>\p{Pi}<>  -  Initial punctuation.
<+a>\p{Po}<>  -  Other punctuation.
<+a>\p{Ps}<>  -  Open punctuation.

<+a>\pS<>  -  Symbol.
<+a>\p{Sc}<>  -  Currency symbol.
<+a>\p{Sk}<>  -  Modifier symbol.
<+a>\p{Sm}<>  -  Mathematical symbol.
<+a>\p{So}<>  -  Other symbol.

<+a>\pZ<>  -  Separator.
<+a>\p{Zl}<>  -  Line separator.
<+a>\p{Zp}<>  -  Paragraph separator.
<+a>\p{Zs}<>  -  Space separator.

<+a>\p{Xan}<>  -  Alphanumeric: union of properties L and N.
<+a>\p{Xps}<>  -  POSIX space: property Z or tab, NL, VT, FF, CR.
<+a>\p{Xsp}<>  -  Perl space: property Z or tab, NL, VT, FF, CR.
<+a>\p{Xuc}<>  -  Univerally-named character.
<+a>\p{Xwd}<>  -  Perl word: property Xan or underscore.

-- scripts --

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#uniextseq>Unicode scripts<><>

Some characters belong to certain scripts, like Greek, Arabic or Han.

<+a \p{`|`}>\p{Xxx}<>  -  a character in script Xxx.
<+a \P{`|`}>\P{Xxx}<>  -  a character not in script Xxx.

<b>Script names<>

Adlam, Ahom, Anatolian_Hieroglyphs, Arabic, Armenian, Avestan, Balinese, Bamum, Bassa_Vah, Batak, Bengali, Bhaiksuki, Bopomofo, Brahmi, Braille, Buginese, Buhid, Canadian_Aboriginal, Carian, Caucasian_Albanian, Chakma, Cham, Cherokee, Common, Coptic, Cuneiform, Cypriot, Cyrillic, Deseret, Devanagari, Dogra, Duployan, Egyptian_Hieroglyphs, Elbasan, Ethiopic, Georgian, Glagolitic, Gothic, Grantha, Greek, Gujarati, Gunjala_Gondi, Gurmukhi, Han, Hangul, Hanifi_Rohingya, Hanunoo, Hatran, Hebrew, Hiragana, Imperial_Aramaic, Inherited, Inscriptional_Pahlavi, Inscriptional_Parthian, Javanese, Kaithi, Kannada, Katakana, Kayah_Li, Kharoshthi, Khmer, Khojki, Khudawadi, Lao, Latin, Lepcha, Limbu, Linear_A, Linear_B, Lisu, Lycian, Lydian, Mahajani, Makasar, Malayalam, Mandaic, Manichaean, Marchen, Masaram_Gondi, Medefaidrin, Meetei_Mayek, Mende_Kikakui, Meroitic_Cursive, Meroitic_Hieroglyphs, Miao, Modi, Mongolian, Mro, Multani, Myanmar, Nabataean, New_Tai_Lue, Newa, Nko, Nushu, Ogham, Ol_Chiki, Old_Hungarian, Old_Italic, Old_North_Arabian, Old_Permic, Old_Persian, Old_Sogdian, Old_South_Arabian, Old_Turkic, Oriya, Osage, Osmanya, Pahawh_Hmong, Palmyrene, Pau_Cin_Hau, Phags_Pa, Phoenician, Psalter_Pahlavi, Rejang, Runic, Samaritan, Saurashtra, Sharada, Shavian, Siddham, SignWriting, Sinhala, Sogdian, Sora_Sompeng, Soyombo, Sundanese, Syloti_Nagri, Syriac, Tagalog, Tagbanwa, Tai_Le, Tai_Tham, Tai_Viet, Takri, Tamil, Tangut, Telugu, Thaana, Thai, Tibetan, Tifinagh, Tirhuta, Ugaritic, Unknown, Vai, Warang_Citi, Yi, Zanabazar_Square.

<.h><link https://www.pcre.org/current/doc/html/pcre2pattern.html#SEC25>Script runs<><>

A script run is a sequence of characters that are all from the same script.

<+a (*sr:`|`)>(*sr:...)<> - script run. Matches only if <.r>...<> belongs to a single script.
<+a (*asr:`|`)>(*asr:...)<> - atomic script run (backtracking is not allowed into the <.r>...<>).

-- replace --

<.h>Replacement<>

<+a>$0<>  -  whole match.
<+a>$1<>  <+a>$2<>  <+a>$3<>  <+a>$4<>  <+a>$5<>  <+a>$6<>  <+a>$7<>  <+a>$8<>  <+a>$9<>  <+a>$10<>  -  string part that matches a capturing group <.r>(...)<>.
<+a ${`|`}>${n}<>  -  the same as above. Here n is a group number. Example: <.r>${10}<>.
<+a ${`|`}>${name}<>  -  string part that matches a named group like <.r>(?'name'...)<>.
<+a>$+<>  -  string part that matches the last group.
<+a>$`<>  -  string part before match.
<+a>$'<>  -  string part after match.
<+a>$_<>  -  whole string.
<+a>$*<>  -  the name of the last reached mark or other named <+p backtracking>verb<> like <.r>(*MARK:NAME)<>.
<+a ${+`|`}>${+func}<>  -  call a function added with <help>regexp.addReplaceFunc<>.
<+a ${+`|`}>${+func(group)}<>  -  call function with group number or name.
<+a ${+`|`}>${+func(group, string)}<>  -  call function with some string.
<+a>$$<>  -  $ character.

These are used in the replacement text, not in the regular expression.

<b>Example<>
String: <c green>10/08/2020<>
Regex: <.r>^(\d+)/(\d+)/(\d+)$<>
Replacement: <.r>$3-$1-$2<>
Result: <c green>2020-10-08<>

<b>Links<>
<help>regexp.Replace<>

-- end --
""";
}
