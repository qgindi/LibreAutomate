namespace Au.More;

/// <summary>
/// Represents a channel in the LibreAutomate's <b>Output</b> panel.
/// </summary>
/// <remarks>
/// Methods that start with a lowercase character are equivalent to those in the <see cref="print"/> class. They just use another channel.
/// 
/// A variable of this type does not implement a channel in LA. It just sends the name to LA together with text etc when its methods are called. Creating a variable of this type does not create a channel in LA. LA creates the channel (if does not exist) when called a method that writes text or shows the channel.
/// </remarks>
/// <example>
/// <code><![CDATA[
/// PrintChannel print = new("Name", false, "*FeatherIcons.DownloadCloud #3586FF"); //or print.defaultChannel = new...
/// print.clear();
/// print.it("text");
/// ]]></code>
/// </example>
public readonly struct PrintChannel {
	readonly string _name;
	readonly bool _quiet;
	
	/// <summary>
	/// Creates a new <see cref="PrintChannel"/> variable.
	/// </summary>
	/// <param name="name">Channel name. If a channel with this name does not exist in LibreAutomate, it will be created when writing text (<see cref="it"/> etc) or making visible (<see cref="ShowChannel"/>). If <c>null</c> or empty, will use the default channel (like <c>print.it</c> etc).</param>
	/// <param name="quiet">Don't make the channel visible when writing text to it via this <c>PrintChannel</c> variable.</param>
	/// <param name="icon">If specified, calls <see cref="SetChannelIcon"/>.</param>
	public PrintChannel(string name, bool quiet = false, string icon = null) {
		_name = name.NullIfEmpty_();
		_quiet = quiet;
		if (icon != null) SetChannelIcon(icon);
	}
	
	/// <summary>
	/// The channel name.
	/// </summary>
	public string Name => _name;
	
	/// <summary>
	/// Whether does not make the channel visible when writing text to it via this <c>PrintChannel</c> variable.
	/// </summary>
	public bool Quiet => _quiet;
	
	/// <summary>
	/// Clears text.
	/// </summary>
	public void clear() {
		print.ServerAction_(this, PrintServerMessageType.Clear);
	}
	
	/// <summary>
	/// Scrolls text to the top.
	/// </summary>
	public void scrollToTop() {
		print.ServerAction_(this, PrintServerMessageType.ScrollToTop);
	}
	
	/// <inheritdoc cref="print.scrollTo"/>
	public void scrollTo(string mark) {
		print.ServerAction_(this, PrintServerMessageType.ScrollTo, mark: mark);
	}
	
	/// <inheritdoc cref="print.replace"/>
	public void replace(string mark, string newText) {
		print.ServerAction_(this, PrintServerMessageType.Replace, newText ?? "", mark: mark);
	}
	
	/// <summary>
	/// Writes string.
	/// </summary>
	/// <remarks>
	/// Can display links, colors, images, etc. More info: [](xref:output_tags).
	/// </remarks>
	public void it(string value) {
		print.ServerWrite_(this, value);
	}
	
	/// <inheritdoc cref="print.it(object)"/>
	public void it(object value) {
		it(print.util.toString(value));
	}
	
	/// <inheritdoc cref="print.it(print.InterpolatedString)"/>
	public void it(print.InterpolatedString value) {
		it(value.GetFormattedText());
	}
	
	/// <inheritdoc cref="print.it{T}(IEnumerable{T})"/>
	public void it<T>(IEnumerable<T> value) {
		it(value is char[] or byte[]? print.util.toString(value) : print.util.toList("\r\n", value));
	}
	
	/// <inheritdoc cref="print.list{T}(string, IEnumerable{T})"/>
	public void list<T>(string separator, IEnumerable<T> value) {
		it(print.util.toList(separator, value));
	}
	
	/// <inheritdoc cref="print.it(object, object, object[])"/>
	public void it(object value1, object value2, params object[] more) {
		it(print.util.toList(", ", value1, value2, more));
	}
	
	/// <inheritdoc cref="print.list(string, object, object, object[])"/>
	public void list(string separator, object value1, object value2, params object[] more) {
		it(print.util.toList(separator, value1, value2, more));
	}
	
	/// <inheritdoc cref="print.it(ReadOnlySpan{byte}, int)"/>
	public void it(RByte value, int columns) {
		it(print.util.toString(value, columns));
	}
	
	/// <summary>
	/// Writes a <c>char</c> span.
	/// </summary>
	public void it(RStr value) {
		it(value.ToString());
	}
	
	/// <summary>
	/// Writes a warning text.
	/// By default appends the stack trace.
	/// </summary>
	/// <param name="text">Warning text.</param>
	/// <param name="showStackFromThisFrame">If >= 0, appends the stack trace, skipping this number of frames. Default 0. Does not append if <i>text</i> looks like a stack trace.</param>
	/// <param name="prefix">Text before <i>text</i>. Default <c>"&lt;&gt;Warning: "</c>.</param>
	/// <remarks>
	/// Does not show more than 1 same warning/second, unless <c>opt.warnings.Verbose == true</c> (see <see cref="OWarnings.Verbose"/>).
	/// To disable some warnings, use code <c>opt.warnings.Disable("warning text wildcard");</c> (see <see cref="OWarnings.Disable"/>).
	/// </remarks>
	/// <seealso cref="OWarnings"/>
	[MethodImpl(MethodImplOptions.NoInlining)]
	public void warning(string text, int showStackFromThisFrame = 0, string prefix = "<>Warning: ") {
		if (opt.warnings.IsDisabled(text)) return;
		
		if (!opt.warnings.Verbose) {
			var t = Environment.TickCount64;
			if (t - s_warningTime < 1000 && text == s_warningText) return;
			s_warningTime = t;
			s_warningText = text;
		}
		
		string s = text ?? "";
		if (showStackFromThisFrame >= 0 && !(s.Contains("\n   at ") && s.RxIsMatch(@"Exception: .*\R   at "))) { //include stack unless text contains stack
			var x = new StackTrace(showStackFromThisFrame + 1, true);
			var st = x.ToString(); var rn = st.Ends('\n') ? "" : "\r\n";
			s = $"{prefix}{s} <fold><\a>\r\n{st}{rn}</\a></fold>";
		} else s = prefix + s;
		
		it(s);
	}
	static long s_warningTime;
	static string s_warningText;
	
	/// <summary>
	/// Writes an exception warning.
	/// </summary>
	/// <inheritdoc cref="warning(string, int, string)"/>
	public void warning(Exception e, string prefix = "<>Warning: ") {
		warning(e.ToString(), -1, prefix);
	}
	
	/// <summary>
	/// Make this channel visible. Also shows the <b>Output</b> panel.
	/// </summary>
	public void ShowChannel() {
		print.ServerAction_(this, PrintServerMessageType.ChannelShow);
	}
	
	/// <summary>
	/// Set channel icon.
	/// </summary>
	/// <param name="icon">XAML icon name etc. See <see cref="ImageUtil.LoadWpfImageElement"/>. You can select and copy it in the <b>Icons</b> tool.</param>
	public void SetChannelIcon(string icon) {
		print.ServerAction_(this, PrintServerMessageType.ChannelIcon, icon);
	}
	
	//rejected. Probably not useful.
	///// <summary>
	///// This callback function is called before writing text (when called <see cref="it(string)"/> etc).
	///// Receives the text. Return possibly modified text.
	///// </summary>
	//public Func<string, string> WriteCallback { get; set; }
}
